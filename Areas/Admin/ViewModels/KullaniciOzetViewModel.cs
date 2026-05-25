using System;
using System.Collections.Generic;

namespace MangaKutuphane.Areas.Admin.ViewModels
{
    /// <summary>
    /// Admin Dashboard'da kullanıcı tablosunu beslemek için DTO.
    /// Sadece görünür alanları taşır (parola hash'i vb. asla buraya konmaz).
    /// </summary>
    public class KullaniciOzetViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string? TamAd { get; set; }
        public string? Email { get; set; }
        public bool EmailConfirmed { get; set; }
        public DateTimeOffset? LockoutEnd { get; set; }
        public int KayitSayisi { get; set; }
        public List<string> Roller { get; set; } = new();

        public bool Kilitli => LockoutEnd.HasValue && LockoutEnd.Value > DateTimeOffset.UtcNow;
    }
}
