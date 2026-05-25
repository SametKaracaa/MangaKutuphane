namespace MangaKutuphane.Models
{
    /// <summary>
    /// Jikan API'sinden dönen manga sonuçlarını temsil eden DTO.
    /// </summary>
    public class JikanMangaSonucu
    {
        public int MalId { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string? Yazar { get; set; }
        public string? Tur { get; set; }
        public int? YayinYili { get; set; }
        public int? ToplamBolum { get; set; }
        public string? Ozet { get; set; }
        public string? KapakUrl { get; set; }
    }
}
