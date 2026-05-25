using MangaKutuphane.Models;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;

namespace MangaKutuphane.Services
{
    /// <summary>
    /// Jikan API entegrasyonu. HttpClient ile JSON arama + detay + kapak indirme yapar.
    /// Top mangalar endpoint'i IMemoryCache ile 1 saat cache'lenir.
    /// </summary>
    public class JikanService : IJikanService
    {
        private const string BaseUrl = "https://api.jikan.moe/v4/";
        private static readonly TimeSpan TopCacheDuration = TimeSpan.FromHours(1);

        private readonly HttpClient _httpClient;
        private readonly IMemoryCache _cache;
        private readonly ILogger<JikanService> _logger;

        public JikanService(HttpClient httpClient, IMemoryCache cache, ILogger<JikanService> logger)
        {
            _httpClient = httpClient;
            _cache = cache;
            _logger = logger;
            if (_httpClient.BaseAddress == null)
            {
                _httpClient.BaseAddress = new Uri(BaseUrl);
            }
            _httpClient.Timeout = TimeSpan.FromSeconds(15);
        }

        public async Task<List<JikanMangaSonucu>> AraAsync(string sorgu, int limit = 12)
        {
            if (string.IsNullOrWhiteSpace(sorgu)) return new List<JikanMangaSonucu>();

            try
            {
                var url = $"manga?q={Uri.EscapeDataString(sorgu)}&limit={limit}";
                using var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Jikan arama başarısız. Sorgu={Sorgu}, Kod={Kod}", sorgu, (int)response.StatusCode);
                    return new List<JikanMangaSonucu>();
                }

                using var stream = await response.Content.ReadAsStreamAsync();
                using var doc = await JsonDocument.ParseAsync(stream);

                if (!doc.RootElement.TryGetProperty("data", out var dataArr)
                    || dataArr.ValueKind != JsonValueKind.Array)
                {
                    return new List<JikanMangaSonucu>();
                }

                var sonuclar = new List<JikanMangaSonucu>();
                foreach (var item in dataArr.EnumerateArray())
                {
                    sonuclar.Add(MapToDto(item));
                }
                return sonuclar;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Jikan arama hatası: {Sorgu}", sorgu);
                return new List<JikanMangaSonucu>();
            }
        }

        public async Task<JikanMangaSonucu?> GetByMalIdAsync(int malId)
        {
            try
            {
                using var response = await _httpClient.GetAsync($"manga/{malId}");
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Jikan detay başarısız. MalId={MalId}, Kod={Kod}", malId, (int)response.StatusCode);
                    return null;
                }

                using var stream = await response.Content.ReadAsStreamAsync();
                using var doc = await JsonDocument.ParseAsync(stream);

                if (!doc.RootElement.TryGetProperty("data", out var data)
                    || data.ValueKind != JsonValueKind.Object)
                {
                    return null;
                }

                return MapToDto(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Jikan detay hatası: {MalId}", malId);
                return null;
            }
        }

        public async Task<List<JikanMangaSonucu>> TopMangalarAsync(int limit = 24)
        {
            var cacheKey = $"jikan_top_manga_{limit}";
            if (_cache.TryGetValue<List<JikanMangaSonucu>>(cacheKey, out var cached) && cached != null)
            {
                return cached;
            }

            try
            {
                using var response = await _httpClient.GetAsync($"top/manga?limit={limit}");
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Jikan top mangalar başarısız. Kod={Kod}", (int)response.StatusCode);
                    return new List<JikanMangaSonucu>();
                }

                using var stream = await response.Content.ReadAsStreamAsync();
                using var doc = await JsonDocument.ParseAsync(stream);

                if (!doc.RootElement.TryGetProperty("data", out var dataArr)
                    || dataArr.ValueKind != JsonValueKind.Array)
                {
                    return new List<JikanMangaSonucu>();
                }

                var sonuclar = new List<JikanMangaSonucu>();
                foreach (var item in dataArr.EnumerateArray())
                {
                    sonuclar.Add(MapToDto(item));
                }

                _cache.Set(cacheKey, sonuclar, TopCacheDuration);
                return sonuclar;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Jikan top mangalar çekme hatası");
                return new List<JikanMangaSonucu>();
            }
        }

        public async Task<(byte[]? Bytes, string? MimeType)> KapakIndirAsync(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return (null, null);

            try
            {
                using var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode) return (null, null);

                var bytes = await response.Content.ReadAsByteArrayAsync();
                var mime = response.Content.Headers.ContentType?.MediaType ?? "image/jpeg";
                return (bytes, mime);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Jikan kapak indirme hatası: {Url}", url);
                return (null, null);
            }
        }

        private static JikanMangaSonucu MapToDto(JsonElement item)
        {
            var dto = new JikanMangaSonucu();

            if (item.TryGetProperty("mal_id", out var midProp) && midProp.ValueKind == JsonValueKind.Number)
                dto.MalId = midProp.GetInt32();

            if (item.TryGetProperty("title", out var titleProp) && titleProp.ValueKind == JsonValueKind.String)
                dto.Ad = titleProp.GetString() ?? string.Empty;

            if (item.TryGetProperty("synopsis", out var synProp) && synProp.ValueKind == JsonValueKind.String)
                dto.Ozet = synProp.GetString();

            if (item.TryGetProperty("chapters", out var chProp) && chProp.ValueKind == JsonValueKind.Number)
                dto.ToplamBolum = chProp.GetInt32();

            if (item.TryGetProperty("authors", out var authors) && authors.ValueKind == JsonValueKind.Array)
            {
                var names = new List<string>();
                foreach (var a in authors.EnumerateArray())
                {
                    if (a.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String)
                    {
                        var name = n.GetString();
                        if (!string.IsNullOrWhiteSpace(name)) names.Add(name);
                    }
                }
                if (names.Count > 0) dto.Yazar = string.Join(", ", names);
            }

            if (item.TryGetProperty("genres", out var genres) && genres.ValueKind == JsonValueKind.Array)
            {
                var names = new List<string>();
                foreach (var g in genres.EnumerateArray())
                {
                    if (g.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String)
                    {
                        var name = n.GetString();
                        if (!string.IsNullOrWhiteSpace(name)) names.Add(name);
                    }
                }
                if (names.Count > 0) dto.Tur = string.Join(", ", names);
            }

            if (item.TryGetProperty("published", out var pub) && pub.ValueKind == JsonValueKind.Object
                && pub.TryGetProperty("prop", out var prop) && prop.ValueKind == JsonValueKind.Object
                && prop.TryGetProperty("from", out var from) && from.ValueKind == JsonValueKind.Object
                && from.TryGetProperty("year", out var year) && year.ValueKind == JsonValueKind.Number)
            {
                dto.YayinYili = year.GetInt32();
            }

            if (item.TryGetProperty("images", out var images) && images.ValueKind == JsonValueKind.Object
                && images.TryGetProperty("jpg", out var jpg) && jpg.ValueKind == JsonValueKind.Object
                && jpg.TryGetProperty("image_url", out var imgUrl) && imgUrl.ValueKind == JsonValueKind.String)
            {
                dto.KapakUrl = imgUrl.GetString();
            }

            return dto;
        }
    }
}
