namespace MangaKutuphane.Models
{
    /// <summary>
    /// Kullanıcının bir mangayı hangi aşamada okuduğunu belirten enum.
    /// Veritabanında int olarak saklanır.
    /// </summary>
    public enum OkumaDurumu
    {
        /// <summary>Manga henüz okunmaya başlanmadı, listeye eklenmiş.</summary>
        Okunacak = 0,

        /// <summary>Manga şu an aktif olarak okunuyor.</summary>
        Okunuyor = 1,

        /// <summary>Manganın tüm bölümleri okunmuş ve tamamlanmış.</summary>
        Tamamlandi = 2,

        /// <summary>Manga bir süre okunduktan sonra yarım bırakılmış.</summary>
        YarimBirakildi = 3
    }
}
