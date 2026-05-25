using MangaKutuphane.Data;
using MangaKutuphane.Models;
using MangaKutuphane.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MangaKutuphane.Controllers.Api
{
    /// <summary>
    /// "Kütüphaneye Ekle" sayfasındaki canlı arama için JSON endpoint.
    /// Lokal DB ve Jikan API'sini eşzamanlı (Task.WhenAll) sorgulayıp tek listede birleştirir.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("api/manga")]
    public class MangaApiController : ControllerBase
    {
        private readonly IMangaService _mangaService;
        private readonly IJikanService _jikanService;
        private readonly ApplicationDbContext _context;

        public MangaApiController(
            IMangaService mangaService,
            IJikanService jikanService,
            ApplicationDbContext context)
        {
            _mangaService = mangaService;
            _jikanService = jikanService;
            _context = context;
        }

        /// <summary>
        /// GET /api/manga/search?q=...
        /// </summary>
        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] string? q)
        {
            if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2)
                return Ok(Array.Empty<MangaAramaItem>());

            var query = q.Trim();
            var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Kullanıcının zaten kütüphanesindeki manga ID'lerini al — sonuçtan eleyeceğiz
            var ekliIdler = string.IsNullOrEmpty(kullaniciId)
                ? new HashSet<int>()
                : new HashSet<int>(await _context.KullaniciMangaKayitlari
                    .Where(k => k.KullaniciId == kullaniciId)
                    .Select(k => k.MangaId)
                    .ToListAsync());

            // Lokal ve Jikan'ı eşzamanlı çek
            var lokalTask = _mangaService.SearchAsync(query, limit: 8);
            var jikanTask = _jikanService.AraAsync(query, limit: 12);

            await Task.WhenAll(lokalTask, jikanTask);

            // Lokal sonuçlar (kullanıcının ekli olmadıkları)
            var lokal = lokalTask.Result
                .Where(m => !ekliIdler.Contains(m.Id))
                .Select(m => new MangaAramaItem
                {
                    IsLocal = true,
                    Id = m.Id,
                    MalId = null,
                    Ad = m.Ad,
                    Yazar = m.Yazar,
                    Tur = m.Tur,
                    YayinYili = m.YayinYili,
                    ToplamBolum = m.ToplamBolum,
                    KapakUrl = m.KapakVarMi ? Url.Action("Gorsel", "Katalog", new { id = m.Id }) : null
                })
                .ToList();

            // Lokal'de aynı isim varsa Jikan'dan dışla (duplicate önleme)
            var lokalAdlar = lokal
                .Select(l => l.Ad.Trim().ToLowerInvariant())
                .ToHashSet();

            var jikan = jikanTask.Result
                .Where(j => !string.IsNullOrWhiteSpace(j.Ad)
                            && !lokalAdlar.Contains(j.Ad.Trim().ToLowerInvariant()))
                .Select(j => new MangaAramaItem
                {
                    IsLocal = false,
                    Id = null,
                    MalId = j.MalId,
                    Ad = j.Ad,
                    Yazar = j.Yazar,
                    Tur = j.Tur,
                    YayinYili = j.YayinYili,
                    ToplamBolum = j.ToplamBolum,
                    KapakUrl = j.KapakUrl
                })
                .ToList();

            // Tek liste: önce lokal (Sistem rozeti), sonra Jikan
            return Ok(lokal.Concat(jikan));
        }
    }
}
