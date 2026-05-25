using MangaKutuphane.Data.Repositories;
using MangaKutuphane.Models;

namespace MangaKutuphane.Services
{
    /// <summary>
    /// Manga iş mantığı (Business Logic) katmanı implementasyonu.
    /// </summary>
    public class MangaService : IMangaService
    {
        private readonly IMangaRepository _mangaRepository;
        private readonly ILogger<MangaService> _logger;

        public MangaService(IMangaRepository mangaRepository, ILogger<MangaService> logger)
        {
            _mangaRepository = mangaRepository;
            _logger = logger;
        }

        public Task<Manga?> GetByIdAsync(int id) => _mangaRepository.GetByIdAsync(id);

        public Task<Manga?> GetByAdAsync(string ad) => _mangaRepository.GetByAdAsync(ad);

        public async Task AddMangaAsync(Manga manga)
        {
            manga.EklenmeTarihi = DateTime.Now;
            await _mangaRepository.AddAsync(manga);
            _logger.LogInformation("Manga eklendi: {Ad} (Id={Id})", manga.Ad, manga.Id);
        }

        public async Task UpdateMangaAsync(Manga manga)
        {
            await _mangaRepository.UpdateAsync(manga);
            _logger.LogInformation("Manga güncellendi: {Ad} (Id={Id})", manga.Ad, manga.Id);
        }

        public async Task DeleteMangaAsync(int id)
        {
            await _mangaRepository.DeleteAsync(id);
            _logger.LogInformation("Manga silindi: Id={Id}", id);
        }

        public Task<(List<MangaListeDto> Liste, int Toplam)> FilterPagedAsync(
            string? ad, string? tur, string? yazar, int? yayinYili, int sayfa, int sayfaBoyutu,
            bool sadeceAdminEklediği = false)
        {
            return _mangaRepository.FilterPagedAsync(ad, tur, yazar, yayinYili, sayfa, sayfaBoyutu, sadeceAdminEklediği);
        }

        public Task<bool> ExistsByAdAsync(string ad, int? exceptId = null)
        {
            return _mangaRepository.ExistsByAdAsync(ad, exceptId);
        }

        public Task<List<MangaListeDto>> SearchAsync(string q, int limit)
            => _mangaRepository.SearchAsync(q, limit);

        public Task<List<string>> GetDistinctTurStringsAsync()
            => _mangaRepository.GetDistinctTurStringsAsync();

        public Task<List<string>> GetDistinctYazarStringsAsync()
            => _mangaRepository.GetDistinctYazarStringsAsync();
    }
}
