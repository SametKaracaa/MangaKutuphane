using MangaKutuphane.Services;
using Microsoft.AspNetCore.Mvc;

namespace MangaKutuphane.Controllers
{
    /// <summary>
    /// Manga kapak görsellerini stream eden controller.
    /// Kullanıcı tarafı tek sayfaya (Kütüphanem) indirildiği için diğer aksiyonlar yok;
    /// sadece Gorsel BLOB stream'i public olarak servis edilir.
    /// </summary>
    public class KatalogController : Controller
    {
        private readonly IMangaService _mangaService;

        public KatalogController(IMangaService mangaService)
        {
            _mangaService = mangaService;
        }

        public async Task<IActionResult> Gorsel(int id)
        {
            var manga = await _mangaService.GetByIdAsync(id);
            if (manga?.KapakGorseli == null || manga.KapakGorseli.Length == 0)
                return NotFound();

            return File(manga.KapakGorseli, manga.GorselMimeType ?? "image/jpeg");
        }
    }
}
