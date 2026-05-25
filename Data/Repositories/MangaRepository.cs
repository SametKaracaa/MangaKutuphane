using MangaKutuphane.Models;
using Microsoft.EntityFrameworkCore;

namespace MangaKutuphane.Data.Repositories
{
    /// <summary>
    /// Manga Repository implementasyonu.
    /// </summary>
    public class MangaRepository : IMangaRepository
    {
        private readonly ApplicationDbContext _context;

        public MangaRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Manga?> GetByIdAsync(int id)
        {
            return await _context.Mangalar.FindAsync(id);
        }

        public async Task<Manga?> GetByAdAsync(string ad)
        {
            if (string.IsNullOrWhiteSpace(ad)) return null;
            var normalize = ad.Trim().ToLower();
            return await _context.Mangalar
                .FirstOrDefaultAsync(m => m.Ad.ToLower() == normalize);
        }

        public async Task AddAsync(Manga manga)
        {
            await _context.Mangalar.AddAsync(manga);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Manga manga)
        {
            _context.Mangalar.Update(manga);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var manga = await _context.Mangalar.FindAsync(id);
            if (manga != null)
            {
                _context.Mangalar.Remove(manga);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<(List<MangaListeDto> Liste, int Toplam)> FilterPagedAsync(
            string? ad,
            string? tur,
            string? yazar,
            int? yayinYili,
            int sayfa,
            int sayfaBoyutu,
            bool sadeceAdminEklediği = false)
        {
            if (sayfa < 1) sayfa = 1;
            if (sayfaBoyutu < 1) sayfaBoyutu = 12;

            var sorgu = _context.Mangalar.AsQueryable();

            if (sadeceAdminEklediği)
            {
                sorgu = sorgu.Where(m => m.EkleyenAdminId != null);
            }

            if (!string.IsNullOrWhiteSpace(ad))
            {
                sorgu = sorgu.Where(m => m.Ad.Contains(ad));
            }

            if (!string.IsNullOrWhiteSpace(tur))
            {
                sorgu = sorgu.Where(m => m.Tur != null && m.Tur.Contains(tur));
            }

            if (!string.IsNullOrWhiteSpace(yazar))
            {
                sorgu = sorgu.Where(m => m.Yazar != null && m.Yazar.Contains(yazar));
            }

            if (yayinYili.HasValue)
            {
                sorgu = sorgu.Where(m => m.YayinYili == yayinYili.Value);
            }

            var toplam = await sorgu.CountAsync();

            var liste = await sorgu
                .OrderBy(m => m.EkleyenAdminId == null ? 1 : 0)
                .ThenByDescending(m => m.EklenmeTarihi)
                .Skip((sayfa - 1) * sayfaBoyutu)
                .Take(sayfaBoyutu)
                .Select(m => new MangaListeDto
                {
                    Id = m.Id,
                    Ad = m.Ad,
                    Yazar = m.Yazar,
                    Tur = m.Tur,
                    YayinYili = m.YayinYili,
                    ToplamBolum = m.ToplamBolum,
                    KapakVarMi = m.KapakGorseli != null && m.KapakGorseli.Length > 0,
                    EklenmeTarihi = m.EklenmeTarihi
                })
                .ToListAsync();

            return (liste, toplam);
        }

        public async Task<bool> ExistsByAdAsync(string ad, int? exceptId = null)
        {
            var normalize = ad.Trim().ToLower();
            var sorgu = _context.Mangalar.AsQueryable();

            if (exceptId.HasValue)
                sorgu = sorgu.Where(m => m.Id != exceptId.Value);

            return await sorgu.AnyAsync(m => m.Ad.Trim().ToLower() == normalize);
        }

        public async Task<List<MangaListeDto>> SearchAsync(string q, int limit)
        {
            if (string.IsNullOrWhiteSpace(q) || limit <= 0) return new List<MangaListeDto>();
            var query = q.Trim();

            return await _context.Mangalar
                .Where(m => m.Ad.Contains(query)
                            || (m.Yazar != null && m.Yazar.Contains(query)))
                .OrderBy(m => m.EkleyenAdminId == null ? 1 : 0)
                .ThenBy(m => m.Ad)
                .Take(limit)
                .Select(m => new MangaListeDto
                {
                    Id = m.Id,
                    Ad = m.Ad,
                    Yazar = m.Yazar,
                    Tur = m.Tur,
                    YayinYili = m.YayinYili,
                    ToplamBolum = m.ToplamBolum,
                    KapakVarMi = m.KapakGorseli != null && m.KapakGorseli.Length > 0,
                    EklenmeTarihi = m.EklenmeTarihi
                })
                .ToListAsync();
        }

        public async Task<List<string>> GetDistinctTurStringsAsync()
        {
            return await _context.Mangalar
                .Where(m => m.Tur != null && m.Tur != "")
                .Select(m => m.Tur!)
                .Distinct()
                .ToListAsync();
        }

        public async Task<List<string>> GetDistinctYazarStringsAsync()
        {
            return await _context.Mangalar
                .Where(m => m.Yazar != null && m.Yazar != "")
                .Select(m => m.Yazar!)
                .Distinct()
                .ToListAsync();
        }
    }
}
