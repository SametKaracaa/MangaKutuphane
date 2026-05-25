using MangaKutuphane.Models;

namespace MangaKutuphane.ViewModels
{
    /// <summary>
    /// Kullanıcının kendi kütüphanesi (Listem) sayfası için ViewModel.
    /// </summary>
    public class KullaniciListemViewModel
    {
        public string? Ad { get; set; }
        public string? Tur { get; set; }
        public string? Yazar { get; set; }
        public int? YayinYili { get; set; }
        public OkumaDurumu? Durum { get; set; }

        public List<KullaniciKayitViewDto> Kayitlar { get; set; } = new List<KullaniciKayitViewDto>();
    }
}
