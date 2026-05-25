using MangaKutuphane.Models;

namespace MangaKutuphane.ViewModels
{
    /// <summary>
    /// Jikan API'sinden manga arama sayfası için ViewModel.
    /// </summary>
    public class JikanAramaViewModel
    {
        public string? Sorgu { get; set; }
        public List<JikanMangaSonucu> Sonuclar { get; set; } = new();
    }
}
