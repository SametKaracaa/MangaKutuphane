using MangaKutuphane.Areas.Admin.ViewModels;
using MangaKutuphane.Data;
using MangaKutuphane.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MangaKutuphane.Areas.Admin.Controllers
{
    /// <summary>
    /// Admin paneli giriş sayfası — özet rakamlar, son eklenen mangalar ve
    /// kayıtlı kullanıcıların listesi.
    /// </summary>
    [Area("Admin")]
    [Authorize(Roles = DbSeeder.AdminRoleName)]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var toplamManga = await _context.Mangalar.CountAsync();
            var toplamKullanici = await _context.Users.CountAsync();

            var sonMangalar = await _context.Mangalar
                .OrderByDescending(m => m.EklenmeTarihi)
                .Take(5)
                .Select(m => new MangaListeDto
                {
                    Id = m.Id,
                    Ad = m.Ad,
                    Yazar = m.Yazar,
                    Tur = m.Tur,
                    YayinYili = m.YayinYili,
                    ToplamBolum = m.ToplamBolum,
                    KapakVarMi = m.KapakGorseli != null && m.KapakGorseli.Length > 0,
                    EklenmeTarihi = m.EklenmeTarihi
                })
                .ToListAsync();

            // Kullanıcı listesi — her satıra rolleri ve manga kayıt sayısı dahil
            var kullanicilar = await (
                from u in _context.Users
                orderby u.Email
                select new KullaniciOzetViewModel
                {
                    Id = u.Id,
                    TamAd = u.TamAd,
                    Email = u.Email,
                    EmailConfirmed = u.EmailConfirmed,
                    LockoutEnd = u.LockoutEnd,
                    KayitSayisi = _context.KullaniciMangaKayitlari
                        .Count(k => k.KullaniciId == u.Id),
                    Roller = (from ur in _context.UserRoles
                              join r in _context.Roles on ur.RoleId equals r.Id
                              where ur.UserId == u.Id
                              orderby r.Name
                              select r.Name!).ToList()
                }
            ).ToListAsync();

            ViewBag.ToplamManga = toplamManga;
            ViewBag.ToplamKullanici = toplamKullanici;
            ViewBag.SonMangalar = sonMangalar;
            ViewBag.Kullanicilar = kullanicilar;

            return View();
        }
    }
}
