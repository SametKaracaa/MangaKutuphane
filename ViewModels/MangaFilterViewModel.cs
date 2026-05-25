using MangaKutuphane.Models;

namespace MangaKutuphane.ViewModels
{
    /// <summary>
    /// Manga kataloğunda filtreleme + sayfalama için kullanılan ViewModel.
    /// </summary>
    public class MangaFilterViewModel
    {
        public string? Ad { get; set; }

        public string? Tur { get; set; }

        public string? Yazar { get; set; }

        public int? YayinYili { get; set; }

        public int Sayfa { get; set; } = 1;

        public int SayfaBoyutu { get; set; } = 12;

        public int ToplamKayit { get; set; }

        public int ToplamSayfa => SayfaBoyutu <= 0
            ? 0
            : (int)Math.Ceiling((double)ToplamKayit / SayfaBoyutu);

        public List<MangaListeDto> Mangalar { get; set; } = new List<MangaListeDto>();

        /// <summary>
        /// Jikan API'sinden gelen ve lokal DB'de henüz olmayan mangalar.
        /// Katalog sayfasında lokal mangaların altında gösterilir.
        /// </summary>
        public List<JikanMangaSonucu> JikanMangalar { get; set; } = new List<JikanMangaSonucu>();
    }
}
