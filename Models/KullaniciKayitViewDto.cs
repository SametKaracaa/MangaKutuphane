namespace MangaKutuphane.Models
{
    /// <summary>
    /// Kullanıcının kütüphanesindeki manga kaydı + manga bilgilerini birleşik tutan view DTO'su.
    /// Kapak BLOB'u sorguya alınmaz; sadece "var mı yok mu" bilgisi taşınır.
    /// Hem Kütüphanem listesinde hem Detay/Düzenle/Sil sayfalarında kullanılır.
    /// </summary>
    public class KullaniciKayitViewDto
    {
        public int Id { get; set; }
        public int MangaId { get; set; }

        public string Ad { get; set; } = string.Empty;
        public string? Yazar { get; set; }
        public string? Tur { get; set; }
        public int? YayinYili { get; set; }
        public int? ToplamBolum { get; set; }
        public string? Ozet { get; set; }
        public bool KapakVarMi { get; set; }

        public int OkunanBolum { get; set; }
        public OkumaDurumu Durum { get; set; }
        public int? Puan { get; set; }
        public DateTime EklenmeTarihi { get; set; }
    }
}
