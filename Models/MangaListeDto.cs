namespace MangaKutuphane.Models
{
    /// <summary>
    /// Manga listesi sorgularında BLOB'u (KapakGorseli) bellekten dışlamak için
    /// kullanılan projeksiyon DTO'su.
    /// </summary>
    public class MangaListeDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string? Yazar { get; set; }
        public string? Tur { get; set; }
        public int? YayinYili { get; set; }
        public int? ToplamBolum { get; set; }
        public bool KapakVarMi { get; set; }
        public DateTime EklenmeTarihi { get; set; }
    }
}
