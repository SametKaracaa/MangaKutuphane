using Microsoft.AspNetCore.Mvc;

namespace MangaKutuphane.Controllers
{
    /// <summary>
    /// Ana sayfa controller'ı. Giriş yapmamış kullanıcıları karşılar.
    /// </summary>
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (User.IsInRole("Admin"))
                {
                    return RedirectToAction("Index", "AdminManga", new { area = "Admin" });
                }
                return RedirectToAction("Listem", "KullaniciManga");
            }
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }
    }
}
