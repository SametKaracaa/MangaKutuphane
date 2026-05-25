namespace MangaKutuphane.Models
{
    /// <summary>
    /// /api/manga/search endpoint'inin tek tip JSON çıktısı.
    /// Hem lokal DB sonuçlarını hem Jikan API sonuçlarını taşır; isLocal flag'i
    /// kaynağı ayırt eder. POST submit'inde kaynak/id ile birlikte sunucuya gider.
    /// </summary>
    public class MangaAramaItem
    {
        public bool IsLocal { get; set; }

        /// <summary>Lokal manga ise Mangalar.Id, Jikan ise null.</summary>
        public int? Id { get; set; }

        /// <summary>Jikan kaynaklıysa MyAnimeList Id, lokal ise null.</summary>
        public int? MalId { get; set; }

        public string Ad { get; set; } = string.Empty;
        public string? Yazar { get; set; }
        public string? Tur { get; set; }
        public int? YayinYili { get; set; }
        public int? ToplamBolum { get; set; }

        /// <summary>Lokal: /Katalog/Gorsel/{id}, Jikan: image_url</summary>
        public string? KapakUrl { get; set; }
    }
}
