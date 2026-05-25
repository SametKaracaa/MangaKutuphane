using MangaKutuphane.Models;

namespace MangaKutuphane.Data.Repositories
{
    /// <summary>
    /// Manga veri erişim katmanı arayüzü.
    /// </summary>
    public interface IMangaRepository
    {
        Task<Manga?> GetByIdAsync(int id);

        /// <summary>Manga adına göre tek bir kayıt döner (case-insensitive).</summary>
        Task<Manga?> GetByAdAsync(string ad);

        Task AddAsync(Manga manga);

        Task UpdateAsync(Manga manga);

        Task DeleteAsync(int id);

        /// <summary>
        /// Sayfalı + filtreli sorgu. KapakGorseli BLOB'u sorgu dışı bırakılır (projection).
        /// sadeceAdminEklediği=true ise sadece admin tarafından eklenmiş (EkleyenAdminId != null) mangalar döner;
        /// false ise admin + Jikan kaynaklı tüm mangalar.
        /// </summary>
        Task<(List<MangaListeDto> Liste, int Toplam)> FilterPagedAsync(
            string? ad,
            string? tur,
            string? yazar,
            int? yayinYili,
            int sayfa,
            int sayfaBoyutu,
            bool sadeceAdminEklediği = false);

        /// <summary>
        /// Aynı isimde başka bir manga var mı (case-insensitive). exceptId verilirse
        /// o kayıt hariç tutulur (Edit senaryosu için).
        /// </summary>
        Task<bool> ExistsByAdAsync(string ad, int? exceptId = null);

        /// <summary>
        /// Hızlı arama: Ad veya Yazar alanında q içeren mangaları döner (BLOB hariç).
        /// Live search için kullanılır.
        /// </summary>
        Task<List<MangaListeDto>> SearchAsync(string q, int limit);

        /// <summary>Lokal DB'deki tüm farklı Tür string'lerini döner (filtre datalist'i için).</summary>
        Task<List<string>> GetDistinctTurStringsAsync();

        /// <summary>Lokal DB'deki tüm farklı Yazar string'lerini döner (filtre datalist'i için).</summary>
        Task<List<string>> GetDistinctYazarStringsAsync();
    }
}
