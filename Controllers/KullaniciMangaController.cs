using MangaKutuphane.Data;
using MangaKutuphane.Models;
using MangaKutuphane.Services;
using MangaKutuphane.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MangaKutuphane.Controllers
{
    /// <summary>
    /// Kullanıcının kişisel kütüphanesi (Many-to-Many: User &lt;-&gt; Manga via KullaniciMangaKaydi).
    /// Manga özelliklerini sadece admin değiştirebilir.
    /// Yeni manga eklerken Jikan kaynaklı seçim yapılırsa otomatik olarak lokal kataloğa kaydedilir,
    /// sonra Many-to-Many ilişkisi oluşturulur.
    /// </summary>
    [Authorize]
    public class KullaniciMangaController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IMangaService _mangaService;
        private readonly IJikanService _jikanService;
        private readonly ILogger<KullaniciMangaController> _logger;

        public KullaniciMangaController(
            ApplicationDbContext context,
            IMangaService mangaService,
            IJikanService jikanService,
            ILogger<KullaniciMangaController> logger)
        {
            _context = context;
            _mangaService = mangaService;
            _jikanService = jikanService;
            _logger = logger;
        }

        private string GetKullaniciId() =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // ----------------------------------------------------------------------
        // KÜTÜPHANEM (Listem) — kullanıcının kendi listesi, filtreli
        // ----------------------------------------------------------------------

        public async Task<IActionResult> Listem(
            string? ad,
            string? tur,
            string? yazar,
            int? yayinYili,
            OkumaDurumu? durum)
        {
            var kayitlar = await FilterKayitlariAsync(ad, tur, yazar, yayinYili, durum);

            var (turler, yazarlar) = await BuildFiltreDatalistAsync();
            ViewBag.Turler = turler;
            ViewBag.Yazarlar = yazarlar;

            return View(new KullaniciListemViewModel
            {
                Ad = ad,
                Tur = tur,
                Yazar = yazar,
                YayinYili = yayinYili,
                Durum = durum,
                Kayitlar = kayitlar
            });
        }

        private async Task<List<KullaniciKayitViewDto>> FilterKayitlariAsync(
            string? ad, string? tur, string? yazar, int? yayinYili, OkumaDurumu? durum)
        {
            var kullaniciId = GetKullaniciId();

            var sorgu = _context.KullaniciMangaKayitlari
                .Where(k => k.KullaniciId == kullaniciId)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(ad))
                sorgu = sorgu.Where(k => k.Manga!.Ad.Contains(ad));
            if (!string.IsNullOrWhiteSpace(tur))
                sorgu = sorgu.Where(k => k.Manga!.Tur != null && k.Manga!.Tur.Contains(tur));
            if (!string.IsNullOrWhiteSpace(yazar))
                sorgu = sorgu.Where(k => k.Manga!.Yazar != null && k.Manga!.Yazar.Contains(yazar));
            if (yayinYili.HasValue)
                sorgu = sorgu.Where(k => k.Manga!.YayinYili == yayinYili.Value);
            if (durum.HasValue)
                sorgu = sorgu.Where(k => k.Durum == durum.Value);

            return await sorgu
                .OrderByDescending(k => k.EklenmeTarihi)
                .Select(k => new KullaniciKayitViewDto
                {
                    Id = k.Id,
                    MangaId = k.MangaId,
                    Ad = k.Manga!.Ad,
                    Yazar = k.Manga.Yazar,
                    Tur = k.Manga.Tur,
                    YayinYili = k.Manga.YayinYili,
                    ToplamBolum = k.Manga.ToplamBolum,
                    Ozet = k.Manga.Ozet,
                    KapakVarMi = k.Manga.KapakGorseli != null && k.Manga.KapakGorseli.Length > 0,
                    OkunanBolum = k.OkunanBolum,
                    Durum = k.Durum,
                    Puan = k.Puan,
                    EklenmeTarihi = k.EklenmeTarihi
                })
                .ToListAsync();
        }

        private async Task<(List<string> Turler, List<string> Yazarlar)> BuildFiltreDatalistAsync()
        {
            var kullaniciId = GetKullaniciId();

            var turStrings = await _context.KullaniciMangaKayitlari
                .Where(k => k.KullaniciId == kullaniciId && k.Manga!.Tur != null && k.Manga!.Tur != "")
                .Select(k => k.Manga!.Tur!)
                .Distinct()
                .ToListAsync();

            var yazarStrings = await _context.KullaniciMangaKayitlari
                .Where(k => k.KullaniciId == kullaniciId && k.Manga!.Yazar != null && k.Manga!.Yazar != "")
                .Select(k => k.Manga!.Yazar!)
                .Distinct()
                .ToListAsync();

            var turler = turStrings
                .SelectMany(s => s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(t => t, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var yazarlar = yazarStrings
                .SelectMany(s => s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Where(y => !string.IsNullOrWhiteSpace(y))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(y => y, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return (turler, yazarlar);
        }

        // ----------------------------------------------------------------------
        // KÜTÜPHANEYE EKLE — AJAX live search + tek POST
        // ----------------------------------------------------------------------

        [HttpGet]
        public IActionResult Ekle()
        {
            // View artık statik liste taşımıyor; arama AJAX ile /api/manga/search üzerinden yapılır.
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(
            string kaynak,
            int? mangaId,
            int? malId,
            int okunanBolum,
            OkumaDurumu durum,
            int? puan)
        {
            var kullaniciId = GetKullaniciId();

            Manga? manga = null;

            if (string.Equals(kaynak, "local", StringComparison.OrdinalIgnoreCase) && mangaId.HasValue)
            {
                manga = await _context.Mangalar.FindAsync(mangaId.Value);
                if (manga == null)
                {
                    TempData["Hata"] = "Seçilen manga sistemde bulunamadı.";
                    return RedirectToAction(nameof(Ekle));
                }
            }
            else if (string.Equals(kaynak, "jikan", StringComparison.OrdinalIgnoreCase) && malId.HasValue)
            {
                manga = await ImportJikanMangaAsync(malId.Value);
                if (manga == null)
                {
                    TempData["Hata"] = "Jikan'dan manga bilgisi alınamadı.";
                    return RedirectToAction(nameof(Ekle));
                }
            }
            else
            {
                TempData["Hata"] = "Manga seçimi yapılmadı.";
                return RedirectToAction(nameof(Ekle));
            }

            // Zaten kütüphanede mi?
            var zaten = await _context.KullaniciMangaKayitlari
                .AnyAsync(k => k.KullaniciId == kullaniciId && k.MangaId == manga.Id);
            if (zaten)
            {
                TempData["Uyari"] = $"'{manga.Ad}' zaten kütüphanenizde mevcut.";
                return RedirectToAction(nameof(Listem));
            }

            if (okunanBolum < 0) okunanBolum = 0;

            if (puan.HasValue && (puan.Value < 1 || puan.Value > 10))
            {
                TempData["Hata"] = "Puan 1 ile 10 arasında olmalıdır.";
                return RedirectToAction(nameof(Ekle));
            }

            // Otomatik durum senkronizasyonu (Düzenle ekranıyla aynı kurallar)
            if (manga.ToplamBolum is int toplam && toplam > 0)
            {
                if (okunanBolum >= toplam)
                {
                    okunanBolum = toplam;
                    durum = OkumaDurumu.Tamamlandi;
                }
                else if (durum == OkumaDurumu.Tamamlandi)
                {
                    okunanBolum = toplam;
                }
            }

            if (durum != OkumaDurumu.Tamamlandi && durum != OkumaDurumu.YarimBirakildi)
            {
                durum = okunanBolum == 0 ? OkumaDurumu.Okunacak : OkumaDurumu.Okunuyor;
            }

            _context.KullaniciMangaKayitlari.Add(new KullaniciMangaKaydi
            {
                KullaniciId = kullaniciId,
                MangaId = manga.Id,
                OkunanBolum = okunanBolum,
                Durum = durum,
                Puan = puan,
                EklenmeTarihi = DateTime.Now
            });

            try
            {
                await _context.SaveChangesAsync();
                TempData["Basari"] = $"'{manga.Ad}' kütüphanenize eklendi.";
                return RedirectToAction(nameof(Listem));
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "KullaniciMangaKaydi eklenirken hata. KullaniciId={KullaniciId}, MangaId={MangaId}",
                    kullaniciId, manga.Id);
                TempData["Uyari"] = "Bu manga zaten kütüphanenizde.";
                return RedirectToAction(nameof(Listem));
            }
        }

        /// <summary>
        /// Jikan'dan manga detayını çeker; lokal Mangalar tablosunda aynı isimde
        /// kayıt varsa onu, yoksa yeni bir kayıt oluşturup (kapak indirme dahil) döndürür.
        /// </summary>
        private async Task<Manga?> ImportJikanMangaAsync(int malId)
        {
            var jikanManga = await _jikanService.GetByMalIdAsync(malId);
            if (jikanManga == null || string.IsNullOrWhiteSpace(jikanManga.Ad))
                return null;

            // Race condition guard: aynı isimde lokal kayıt zaten varsa onu kullan
            var mevcut = await _mangaService.GetByAdAsync(jikanManga.Ad);
            if (mevcut != null) return mevcut;

            var yeniManga = new Manga
            {
                Ad = Kirp(jikanManga.Ad, 200) ?? jikanManga.Ad,
                Yazar = Kirp(jikanManga.Yazar, 150),
                Tur = Kirp(jikanManga.Tur, 100),
                YayinYili = jikanManga.YayinYili,
                ToplamBolum = jikanManga.ToplamBolum,
                Ozet = Kirp(jikanManga.Ozet, 2000),
                EklenmeTarihi = DateTime.Now
                // EkleyenAdminId null → kullanıcı kaynaklı kayıt (admin değil)
            };

            if (!string.IsNullOrWhiteSpace(jikanManga.KapakUrl))
            {
                var (bytes, mime) = await _jikanService.KapakIndirAsync(jikanManga.KapakUrl);
                if (bytes != null && bytes.Length > 0)
                {
                    yeniManga.KapakGorseli = bytes;
                    yeniManga.GorselMimeType = mime;
                }
            }

            _context.Mangalar.Add(yeniManga);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Jikan'dan kataloga otomatik manga eklendi: {Ad} (Id={Id}, MalId={MalId})",
                yeniManga.Ad, yeniManga.Id, malId);

            return yeniManga;
        }

        // ----------------------------------------------------------------------
        // GÖRÜNTÜLE (Detay)
        // ----------------------------------------------------------------------

        [HttpGet]
        public async Task<IActionResult> Detay(int kayitId)
        {
            var dto = await GetKayitDtoAsync(kayitId);
            if (dto == null) return NotFound();
            return View(dto);
        }

        // ----------------------------------------------------------------------
        // DÜZENLE
        // ----------------------------------------------------------------------

        [HttpGet]
        public async Task<IActionResult> Duzenle(int kayitId)
        {
            var dto = await GetKayitDtoAsync(kayitId);
            if (dto == null) return NotFound();
            ViewBag.Yeni = false;
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int kayitId, int okunanBolum, OkumaDurumu durum, int? puan)
        {
            var kullaniciId = GetKullaniciId();
            var kayit = await _context.KullaniciMangaKayitlari
                .Include(k => k.Manga)
                .FirstOrDefaultAsync(k => k.Id == kayitId);

            if (kayit == null || kayit.KullaniciId != kullaniciId)
                return NotFound();

            if (okunanBolum < 0) okunanBolum = 0;

            if (puan.HasValue && (puan.Value < 1 || puan.Value > 10))
            {
                TempData["Hata"] = "Puan 1 ile 10 arasında olmalıdır.";
                return RedirectToAction(nameof(Duzenle), new { kayitId });
            }

            if (kayit.Manga?.ToplamBolum is int toplam && toplam > 0)
            {
                if (okunanBolum >= toplam)
                {
                    okunanBolum = toplam;
                    durum = OkumaDurumu.Tamamlandi;
                }
                else if (durum == OkumaDurumu.Tamamlandi)
                {
                    okunanBolum = toplam;
                }
            }

            if (durum != OkumaDurumu.Tamamlandi && durum != OkumaDurumu.YarimBirakildi)
            {
                durum = okunanBolum == 0 ? OkumaDurumu.Okunacak : OkumaDurumu.Okunuyor;
            }

            kayit.OkunanBolum = okunanBolum;
            kayit.Durum = durum;
            kayit.Puan = puan;
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Okuma kaydınız güncellendi.";
            return RedirectToAction(nameof(Listem));
        }

        // ----------------------------------------------------------------------
        // SİL
        // ----------------------------------------------------------------------

        [HttpGet]
        public async Task<IActionResult> Sil(int kayitId)
        {
            var dto = await GetKayitDtoAsync(kayitId);
            if (dto == null) return NotFound();
            return View(dto);
        }

        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnaylandi(int kayitId)
        {
            var kullaniciId = GetKullaniciId();
            var kayit = await _context.KullaniciMangaKayitlari
                .FirstOrDefaultAsync(k => k.Id == kayitId);

            if (kayit == null || kayit.KullaniciId != kullaniciId)
                return NotFound();

            _context.KullaniciMangaKayitlari.Remove(kayit);
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Manga kütüphanenizden kaldırıldı.";
            return RedirectToAction(nameof(Listem));
        }

        // ----------------------------------------------------------------------
        // Helpers
        // ----------------------------------------------------------------------

        private async Task<KullaniciKayitViewDto?> GetKayitDtoAsync(int kayitId)
        {
            var kullaniciId = GetKullaniciId();
            return await _context.KullaniciMangaKayitlari
                .Where(k => k.Id == kayitId && k.KullaniciId == kullaniciId)
                .Select(k => new KullaniciKayitViewDto
                {
                    Id = k.Id,
                    MangaId = k.MangaId,
                    Ad = k.Manga!.Ad,
                    Yazar = k.Manga.Yazar,
                    Tur = k.Manga.Tur,
                    YayinYili = k.Manga.YayinYili,
                    ToplamBolum = k.Manga.ToplamBolum,
                    Ozet = k.Manga.Ozet,
                    KapakVarMi = k.Manga.KapakGorseli != null && k.Manga.KapakGorseli.Length > 0,
                    OkunanBolum = k.OkunanBolum,
                    Durum = k.Durum,
                    Puan = k.Puan,
                    EklenmeTarihi = k.EklenmeTarihi
                })
                .FirstOrDefaultAsync();
        }

        private static string? Kirp(string? deger, int maxUzunluk)
        {
            if (string.IsNullOrWhiteSpace(deger)) return null;
            var temiz = deger.Trim();
            return temiz.Length <= maxUzunluk ? temiz : temiz.Substring(0, maxUzunluk);
        }
    }
}
