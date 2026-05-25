using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MangaKutuphane.Models
{
    /// <summary>
    /// Manga varlık sınıfı (global katalog).
    /// Kullanıcı bağlamlı bilgiler KullaniciMangaKaydi tablosunda tutulur.
    /// Kapak görseli VARBINARY(MAX) olarak byte dizisi şeklinde saklanır.
    /// </summary>
    public class Manga
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Manga adı zorunludur.")]
        [StringLength(200)]
        [Display(Name = "Manga Adı")]
        public string Ad { get; set; } = string.Empty;

        [StringLength(150)]
        [Display(Name = "Yazar")]
        public string? Yazar { get; set; }

        [StringLength(100)]
        [Display(Name = "Tür")]
        public string? Tur { get; set; }

        [Display(Name = "Yayın Yılı")]
        public int? YayinYili { get; set; }

        [Display(Name = "Toplam Bölüm")]
        public int? ToplamBolum { get; set; }

        [StringLength(2000)]
        [Display(Name = "Özet")]
        public string? Ozet { get; set; }

        [Display(Name = "Kapak Görseli")]
        public byte[]? KapakGorseli { get; set; }

        [StringLength(50)]
        public string? GorselMimeType { get; set; }

        [Display(Name = "Eklenme Tarihi")]
        public DateTime EklenmeTarihi { get; set; } = DateTime.Now;

        public string? EkleyenAdminId { get; set; }

        [ForeignKey(nameof(EkleyenAdminId))]
        public ApplicationUser? EkleyenAdmin { get; set; }

        public ICollection<KullaniciMangaKaydi> KullaniciMangaKayitlari { get; set; }
            = new List<KullaniciMangaKaydi>();
    }
}
