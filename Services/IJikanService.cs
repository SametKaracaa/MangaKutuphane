using MangaKutuphane.Models;

namespace MangaKutuphane.Services
{
    /// <summary>
    /// Jikan API (https://jikan.moe) entegrasyon arayüzü.
    /// </summary>
    public interface IJikanService
    {
        Task<List<JikanMangaSonucu>> AraAsync(string sorgu, int limit = 12);

        Task<JikanMangaSonucu?> GetByMalIdAsync(int malId);

        /// <summary>
        /// Jikan'ın popüler/top mangalar endpoint'inden liste döner.
        /// Sonuçlar bellekte 1 saat cache'lenir.
        /// </summary>
        Task<List<JikanMangaSonucu>> TopMangalarAsync(int limit = 24);

        Task<(byte[]? Bytes, string? MimeType)> KapakIndirAsync(string url);
    }
}
