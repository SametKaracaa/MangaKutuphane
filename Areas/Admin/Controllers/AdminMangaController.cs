using MangaKutuphane.Areas.Admin.ViewModels;
using MangaKutuphane.Data;
using MangaKutuphane.Models;
using MangaKutuphane.Services;
using MangaKutuphane.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace MangaKutuphane.Areas.Admin.Controllers
{
    /// <summary>
    /// Admin tarafında manga kataloğunu yöneten controller.
    /// Sistem kataloğu server-side, Jikan kataloğu client-side AJAX ile getirilir.
    /// </summary>
    [Area("Admin")]
    [Authorize(Roles = DbSeeder.AdminRoleName)]
    public class AdminMangaController : Controller
    {
        private const long MaxFileSize = 5 * 1024 * 1024;

        private static readonly string[] AllowedMimeTypes =
        {
            "image/jpeg", "image/jpg", "image/png", "image/webp", "image/gif"
        };

        private static readonly string[] AllowedExtensions =
        {
            ".jpg", ".jpeg", ".png", ".webp", ".gif"
        };

        private readonly IMangaService _mangaService;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<AdminMangaController> _logger;

        public AdminMangaController(
            IMangaService mangaService,
            IHttpClientFactory httpClientFactory,
            ILogger<AdminMangaController> logger)
        {
            _mangaService = mangaService;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<IActionResult> Index(
            string? ad,
            string? tur,
            string? yazar,
            int? yayinYili,
            int sayfa = 1,
            int sayfaBoyutu = 12)
        {
            var (liste, toplam) = await _mangaService.FilterPagedAsync(
                ad, tur, yazar, yayinYili, sayfa, sayfaBoyutu,
                sadeceAdminEklediği: true);

            var model = new MangaFilterViewModel
            {
                Ad = ad,
                Tur = tur,
                Yazar = yazar,
                YayinYili = yayinYili,
                Sayfa = sayfa,
                SayfaBoyutu = sayfaBoyutu,
                ToplamKayit = toplam,
                Mangalar = liste
            };

            var lokalTur = await _mangaService.GetDistinctTurStringsAsync();
            var lokalYazar = await _mangaService.GetDistinctYazarStringsAsync();

            ViewBag.Turler = lokalTur
                .SelectMany(s => s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(t => t, StringComparer.OrdinalIgnoreCase)
                .ToList();

            ViewBag.Yazarlar = lokalYazar
                .SelectMany(s => s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Where(y => !string.IsNullOrWhiteSpace(y))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(y => y, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return View(model);
        }

        public async Task<IActionResult> Details(int id)
        {
            var manga = await _mangaService.GetByIdAsync(id);
            if (manga == null) return NotFound();
            return View(manga);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new MangaAdminCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MangaAdminCreateViewModel model)
        {
            DosyaDogrula(model.KapakDosyasi);

            if (!ModelState.IsValid)
                return View(model);

            if (await _mangaService.ExistsByAdAsync(model.Ad))
            {
                ModelState.AddModelError(nameof(model.Ad),
                    $"'{model.Ad}' adında bir manga zaten mevcut.");
                return View(model);
            }

            var manga = new Manga
            {
                Ad = model.Ad,
                Yazar = model.Yazar,
                Tur = model.Tur,
                YayinYili = model.YayinYili,
                ToplamBolum = model.ToplamBolum,
                Ozet = model.Ozet,
                EkleyenAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            };

            if (model.KapakDosyasi != null && model.KapakDosyasi.Length > 0)
            {
                using var ms = new MemoryStream();
                await model.KapakDosyasi.CopyToAsync(ms);
                manga.KapakGorseli = ms.ToArray();
                manga.GorselMimeType = model.KapakDosyasi.ContentType;
            }

            try
            {
                await _mangaService.AddMangaAsync(manga);
                TempData["Basari"] = $"'{manga.Ad}' başarıyla kataloğa eklendi.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Manga eklenirken hata oluştu. Veri: {@Model}", model);
                ModelState.AddModelError(string.Empty, "Manga eklenirken bir hata oluştu.");
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var manga = await _mangaService.GetByIdAsync(id);
            if (manga == null) return NotFound();

            var model = new MangaAdminCreateViewModel
            {
                Id = manga.Id,
                Ad = manga.Ad,
                Yazar = manga.Yazar,
                Tur = manga.Tur,
                YayinYili = manga.YayinYili,
                ToplamBolum = manga.ToplamBolum,
                Ozet = manga.Ozet,
                MevcutGorselVar = manga.KapakGorseli != null && manga.KapakGorseli.Length > 0
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, MangaAdminCreateViewModel model)
        {
            if (id != model.Id) return NotFound();

            DosyaDogrula(model.KapakDosyasi);

            if (!ModelState.IsValid)
            {
                var mevcut = await _mangaService.GetByIdAsync(id);
                model.MevcutGorselVar = mevcut?.KapakGorseli != null && mevcut.KapakGorseli.Length > 0;
                return View(model);
            }

            if (await _mangaService.ExistsByAdAsync(model.Ad, model.Id))
            {
                ModelState.AddModelError(nameof(model.Ad),
                    $"'{model.Ad}' adında başka bir manga zaten var.");
                var mevcut = await _mangaService.GetByIdAsync(id);
                model.MevcutGorselVar = mevcut?.KapakGorseli != null && mevcut.KapakGorseli.Length > 0;
                return View(model);
            }

            var manga = await _mangaService.GetByIdAsync(id);
            if (manga == null) return NotFound();

            manga.Ad = model.Ad;
            manga.Yazar = model.Yazar;
            manga.Tur = model.Tur;
            manga.YayinYili = model.YayinYili;
            manga.ToplamBolum = model.ToplamBolum;
            manga.Ozet = model.Ozet;
            manga.EkleyenAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (model.KapakDosyasi != null && model.KapakDosyasi.Length > 0)
            {
                using var ms = new MemoryStream();
                await model.KapakDosyasi.CopyToAsync(ms);
                manga.KapakGorseli = ms.ToArray();
                manga.GorselMimeType = model.KapakDosyasi.ContentType;
            }

            try
            {
                await _mangaService.UpdateMangaAsync(manga);
                TempData["Basari"] = $"'{manga.Ad}' başarıyla güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Manga güncellenirken hata oluştu. Veri: {@Model}", model);
                ModelState.AddModelError(string.Empty, "Manga güncellenirken bir hata oluştu.");
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var manga = await _mangaService.GetByIdAsync(id);
            if (manga == null) return NotFound();
            return View(manga);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var manga = await _mangaService.GetByIdAsync(id);
            if (manga == null) return NotFound();

            await _mangaService.DeleteMangaAsync(id);
            TempData["Basari"] = $"'{manga.Ad}' katalogdan silindi.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Jikan kataloğundan seçilen bir mangayı sistem kataloğuna içe aktarır.
        /// JS tarafından "Sisteme Aktar" butonu ile çağrılır.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> JikanImport(
            string ad,
            string? yazar,
            string? tur,
            int? yayinYili,
            int? toplamBolum,
            string? ozet,
            string? gorselUrl)
        {
            if (string.IsNullOrWhiteSpace(ad))
            {
                TempData["Hata"] = "Manga adı boş olamaz.";
                return RedirectToAction(nameof(Index));
            }

            if (await _mangaService.ExistsByAdAsync(ad))
            {
                TempData["Uyari"] = $"'{ad}' zaten sistemde mevcut.";
                return RedirectToAction(nameof(Index));
            }

            var manga = new Manga
            {
                Ad = Kirp(ad, 200) ?? ad,
                Yazar = Kirp(yazar, 150),
                Tur = Kirp(tur, 100),
                YayinYili = yayinYili,
                ToplamBolum = toplamBolum,
                Ozet = Kirp(ozet, 2000),
                EkleyenAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier),
                EklenmeTarihi = DateTime.Now
            };

            if (!string.IsNullOrWhiteSpace(gorselUrl))
            {
                try
                {
                    var http = _httpClientFactory.CreateClient();
                    http.Timeout = TimeSpan.FromSeconds(15);
                    using var resp = await http.GetAsync(gorselUrl);
                    if (resp.IsSuccessStatusCode)
                    {
                        manga.KapakGorseli = await resp.Content.ReadAsByteArrayAsync();
                        manga.GorselMimeType = resp.Content.Headers.ContentType?.MediaType ?? "image/jpeg";
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Jikan görseli indirilemedi: {Url}", gorselUrl);
                }
            }

            try
            {
                await _mangaService.AddMangaAsync(manga);
                TempData["Basari"] = $"'{manga.Ad}' sisteme aktarıldı.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Jikan import hatası. Ad={Ad}", ad);
                TempData["Hata"] = "Manga sisteme aktarılırken bir hata oluştu.";
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Gorsel(int id)
        {
            var manga = await _mangaService.GetByIdAsync(id);
            if (manga?.KapakGorseli == null || manga.KapakGorseli.Length == 0)
                return NotFound();

            return File(manga.KapakGorseli, manga.GorselMimeType ?? "image/jpeg");
        }

        private void DosyaDogrula(IFormFile? dosya)
        {
            if (dosya == null || dosya.Length == 0) return;

            if (dosya.Length > MaxFileSize)
            {
                ModelState.AddModelError(nameof(MangaAdminCreateViewModel.KapakDosyasi),
                    "Dosya 5 MB'ı geçemez.");
                return;
            }

            if (!AllowedMimeTypes.Contains(dosya.ContentType?.ToLowerInvariant()))
            {
                ModelState.AddModelError(nameof(MangaAdminCreateViewModel.KapakDosyasi),
                    "İzin verilen dosya tipleri: JPG, PNG, WEBP, GIF.");
                return;
            }

            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(uzanti))
            {
                ModelState.AddModelError(nameof(MangaAdminCreateViewModel.KapakDosyasi),
                    "İzin verilen dosya uzantıları: .jpg, .jpeg, .png, .webp, .gif.");
            }
        }

        private static string? Kirp(string? deger, int maxUzunluk)
        {
            if (string.IsNullOrWhiteSpace(deger)) return null;
            var temiz = deger.Trim();
            return temiz.Length <= maxUzunluk ? temiz : temiz.Substring(0, maxUzunluk);
        }
    }
}
