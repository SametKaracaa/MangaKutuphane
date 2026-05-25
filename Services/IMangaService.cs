using MangaKutuphane.Models;

namespace MangaKutuphane.Services
{
    /// <summary>
    /// Manga iş mantığı (Business Logic) katmanı arayüzü.
    /// </summary>
    public interface IMangaService
    {
        Task<Manga?> GetByIdAsync(int id);

        Task<Manga?> GetByAdAsync(string ad);

        Task AddMangaAsync(Manga manga);

        Task UpdateMangaAsync(Manga manga);

        Task DeleteMangaAsync(int id);

        Task<(List<MangaListeDto> Liste, int Toplam)> FilterPagedAsync(
            string? ad, string? tur, string? yazar, int? yayinYili,
            int sayfa, int sayfaBoyutu,
            bool sadeceAdminEklediği = false);

        /// <summary>Aynı isimde başka manga var mı (case-insensitive).</summary>
        Task<bool> ExistsByAdAsync(string ad, int? exceptId = null);

        Task<List<MangaListeDto>> SearchAsync(string q, int limit);

        Task<List<string>> GetDistinctTurStringsAsync();

        Task<List<string>> GetDistinctYazarStringsAsync();
    }
}
