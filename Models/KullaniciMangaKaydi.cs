using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MangaKutuphane.Models
{
    /// <summary>
    /// Bir kullanıcının kataloğa eklediği mangayla ilgili okuma takibi.
    /// (KullaniciId, MangaId) kombinasyonu üzerinde unique index vardır.
    /// </summary>
    public class KullaniciMangaKaydi
    {
        public int Id { get; set; }

        [Required]
        public string KullaniciId { get; set; } = string.Empty;
        [ForeignKey(nameof(KullaniciId))]
        public ApplicationUser? Kullanici { get; set; }

        [Required]
        public int MangaId { get; set; }
        [ForeignKey(nameof(MangaId))]
        public Manga? Manga { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Okunan bölüm negatif olamaz.")]
        [Display(Name = "Okunan Bölüm")]
        public int OkunanBolum { get; set; } = 0;

        [Required(ErrorMessage = "Okuma durumu seçilmelidir.")]
        [Display(Name = "Okuma Durumu")]
        public OkumaDurumu Durum { get; set; } = OkumaDurumu.Okunacak;

        [Range(1, 10, ErrorMessage = "Puan 1 ile 10 arasında olmalıdır.")]
        [Display(Name = "Puan")]
        public int? Puan { get; set; }

        public DateTime EklenmeTarihi { get; set; } = DateTime.Now;
    }
}
