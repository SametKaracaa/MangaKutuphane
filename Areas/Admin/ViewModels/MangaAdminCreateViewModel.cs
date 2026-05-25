using System.ComponentModel.DataAnnotations;

namespace MangaKutuphane.Areas.Admin.ViewModels
{
    /// <summary>
    /// Admin panelinde manga ekleme/düzenleme formu için kullanılan ViewModel.
    /// Kapak görseli IFormFile olarak dosya yüklemesiyle alınır.
    /// </summary>
    public class MangaAdminCreateViewModel
    {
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
        [Range(1900, 2100, ErrorMessage = "Yayın yılı 1900-2100 aralığında olmalı.")]
        public int? YayinYili { get; set; }

        [Display(Name = "Toplam Bölüm")]
        [Range(0, int.MaxValue)]
        public int? ToplamBolum { get; set; }

        [StringLength(2000)]
        [Display(Name = "Özet")]
        public string? Ozet { get; set; }

        /// <summary>Yeni yüklenen kapak dosyası. Create ve Edit'te isteğe bağlı.</summary>
        [Display(Name = "Kapak Görseli")]
        public IFormFile? KapakDosyasi { get; set; }

        public bool MevcutGorselVar { get; set; }
    }
}
