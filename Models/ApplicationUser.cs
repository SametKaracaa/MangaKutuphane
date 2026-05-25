using Microsoft.AspNetCore.Identity;

namespace MangaKutuphane.Models
{
    /// <summary>
    /// Uygulama kullanıcısı. ASP.NET Core Identity'nin IdentityUser sınıfından türer.
    /// </summary>
    public class ApplicationUser : IdentityUser
    {
        [System.ComponentModel.DataAnnotations.StringLength(100)]
        [System.ComponentModel.DataAnnotations.Display(Name = "Ad Soyad")]
        public string? TamAd { get; set; }

        public string ThemePreference { get; set; } = "light";

        public ICollection<KullaniciMangaKaydi> OkumaKayitlari { get; set; }
            = new List<KullaniciMangaKaydi>();
    }
}
