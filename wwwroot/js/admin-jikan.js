// =============================================================================
// Admin paneli — Jikan Kataloğu canlı arama
//
// Jikan API filtreleme stratejisi:
//   - Ad   → q parametresi (Jikan başlıkta arar)
//   - Yazar → q'ya eklenir + sonuçlar client-side authors[].name'e göre süzülür
//             (Jikan'da yazar için doğrudan parametre yok)
//   - Tür  → genres={mal_id} parametresi (gerçek tür filtresi). Tür isimleri
//             /genres/manga endpoint'inden çekilir, isimden ID'ye eşlenir.
//             localStorage'da 24 saat cache.
//   - Yıl  → start_date / end_date
//
// 500 ms debounce, AbortController ile önceki istek iptal.
// "Sisteme Aktar" → form POST /Admin/AdminManga/JikanImport
// =============================================================================

(function () {
    const JIKAN_BASE = 'https://api.jikan.moe/v4/manga';
    const GENRES_ENDPOINT = 'https://api.jikan.moe/v4/genres/manga';
    const GENRES_CACHE_KEY = 'jikan_manga_genres_v1';
    const GENRES_CACHE_TTL_MS = 24 * 60 * 60 * 1000;
    const PAGE_LIMIT = 24;
    const DEBOUNCE_MS = 500;

    let currentPage = 1;
    let debounceTimer = null;
    let activeController = null;
    let genresMap = {};

    // ---------- Yardımcılar ----------

    function getFilters() {
        return {
            ad: document.getElementById('filterAd')?.value.trim() || '',
            tur: document.getElementById('filterTur')?.value.trim() || '',
            yazar: document.getElementById('filterYazar')?.value.trim() || '',
            yayinYili: document.getElementById('filterYayinYili')?.value.trim() || ''
        };
    }

    function escapeHtml(s) {
        if (s == null) return '';
        return String(s)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;');
    }

    function titleCase(s) {
        return String(s).replace(/\b\w/g, c => c.toUpperCase());
    }

    // ---------- Genres (Tür ID lookup) ----------

    async function loadGenres() {
        // localStorage cache
        try {
            const raw = localStorage.getItem(GENRES_CACHE_KEY);
            if (raw) {
                const obj = JSON.parse(raw);
                if (obj && obj.t && obj.m && (Date.now() - obj.t) < GENRES_CACHE_TTL_MS) {
                    return obj.m;
                }
            }
        } catch (_) { /* cache okunamadı, devam */ }

        try {
            const res = await fetch(GENRES_ENDPOINT);
            if (!res.ok) return {};
            const json = await res.json();
            const map = {};
            (json.data || []).forEach(g => {
                if (g && g.name && g.mal_id) {
                    map[String(g.name).toLowerCase().trim()] = g.mal_id;
                }
            });
            try {
                localStorage.setItem(GENRES_CACHE_KEY, JSON.stringify({ t: Date.now(), m: map }));
            } catch (_) { /* sessions limit dolu, geç */ }
            return map;
        } catch (e) {
            console.warn('Jikan /genres/manga çekilemedi:', e);
            return {};
        }
    }

    function populateGenreDatalist(map) {
        const datalist = document.getElementById('turlerList');
        if (!datalist) return;

        // Var olan option'ları (server-side lokal türler) koru
        const existing = new Set(
            [...datalist.querySelectorAll('option')].map(o => o.value.toLowerCase().trim())
        );

        const names = Object.keys(map)
            .map(k => titleCase(k))
            .filter(n => !existing.has(n.toLowerCase()))
            .sort((a, b) => a.localeCompare(b));

        for (const n of names) {
            const opt = document.createElement('option');
            opt.value = n;
            datalist.appendChild(opt);
        }
    }

    // ---------- URL kurma ----------

    function buildUrl(filters, page) {
        const params = new URLSearchParams();
        const qParts = [];

        if (filters.ad) qParts.push(filters.ad);
        // Yazar Jikan'da native parametre değil — q'ya ekle ki sonuç havuzu daralsın
        if (filters.yazar) qParts.push(filters.yazar);
        if (qParts.length > 0) params.set('q', qParts.join(' '));

        // Tür → genres ID (gerçek tür filtresi)
        if (filters.tur) {
            const id = genresMap[filters.tur.toLowerCase().trim()];
            if (id) params.set('genres', String(id));
        }

        // Yıl → start_date / end_date
        if (filters.yayinYili) {
            params.set('start_date', `${filters.yayinYili}-01-01`);
            params.set('end_date', `${filters.yayinYili}-12-31`);
        }

        params.set('page', String(page));
        params.set('limit', String(PAGE_LIMIT));

        // Hiçbir filtre yoksa popüler manga
        if (qParts.length === 0 && !filters.tur && !filters.yayinYili) {
            params.set('order_by', 'popularity');
            params.set('sort', 'asc');
        }

        return `${JIKAN_BASE}?${params.toString()}`;
    }

    // ---------- Render ----------

    function renderResults(items, filters) {
        const container = document.getElementById('jikanCatalogContainer');
        if (!container) return;

        if (!items || items.length === 0) {
            container.innerHTML = '<div class="col-12"><div class="alert alert-info">Bu filtrelerle sonuç bulunamadı.</div></div>';
            return;
        }

        container.innerHTML = items.map(m => {
            const img = m.images?.jpg?.image_url || '';
            const yazar = (m.authors || []).map(a => a.name).join(', ') || '';
            const tur = (m.genres || []).map(g => g.name).join(', ') || '';
            const yil = m.published?.prop?.from?.year || '';
            const ozet = m.synopsis || '';
            const toplam = m.chapters || '';

            const payload = JSON.stringify({
                ad: m.title || '',
                yazar: yazar,
                tur: tur,
                yayinYili: yil,
                toplamBolum: toplam,
                ozet: ozet,
                gorselUrl: img
            });

            return `
                <div class="col-md-3 mb-4">
                    <div class="card h-100 shadow-sm border-0">
                        ${img
                            ? `<img src="${escapeHtml(img)}" class="card-img-top" style="height:280px;object-fit:cover;" alt="${escapeHtml(m.title)}" loading="lazy" referrerpolicy="no-referrer">`
                            : `<div class="card-img-top d-flex align-items-center justify-content-center" style="height:280px;background:#eee;"><i class="bi bi-image display-4 text-muted"></i></div>`}
                        <div class="card-body d-flex flex-column">
                            <h6 class="card-title fw-bold text-truncate" title="${escapeHtml(m.title)}">${escapeHtml(m.title)}</h6>
                            <small class="text-muted text-truncate" title="${escapeHtml(yazar)}">${escapeHtml(yazar) || '-'}</small>
                            <small class="text-muted text-truncate" title="${escapeHtml(tur)}">${escapeHtml(tur) || '-'}</small>
                            <small class="text-muted">${escapeHtml(String(yil)) || '-'}</small>
                            <div class="mt-auto pt-3">
                                <button type="button" class="btn btn-sm btn-primary w-100 jikan-import-btn"
                                        data-manga='${payload.replace(/'/g, '&#39;')}'>
                                    <i class="bi bi-download me-1"></i>Sisteme Aktar
                                </button>
                            </div>
                        </div>
                    </div>
                </div>
            `;
        }).join('');

        container.querySelectorAll('.jikan-import-btn').forEach(btn => {
            btn.addEventListener('click', () => {
                try {
                    const data = JSON.parse(btn.getAttribute('data-manga') || '{}');
                    importManga(data);
                } catch (e) {
                    console.error('Manga verisi parse edilemedi', e);
                }
            });
        });
    }

    function renderPager(pagination, filtered) {
        const pagerEl = document.getElementById('jikanPager');
        if (!pagerEl || !pagination) {
            if (pagerEl) pagerEl.innerHTML = '';
            return;
        }

        const cur = pagination.current_page;
        const last = pagination.last_visible_page;
        const hasNext = pagination.has_next_page;
        const total = pagination.items?.total ?? 0;

        let info = `Sayfa ${cur} / ${last} · Toplam ${total} kayıt`;
        if (filtered != null && filtered !== pagination.items?.count) {
            info += ` (sayfada ${filtered} eşleşme)`;
        }

        let html = '<nav><ul class="pagination justify-content-center">';
        html += `<li class="page-item ${cur <= 1 ? 'disabled' : ''}">
                    <a class="page-link" href="#" data-jikan-page="${cur - 1}">Önceki</a>
                 </li>`;
        html += `<li class="page-item disabled"><span class="page-link">${info}</span></li>`;
        html += `<li class="page-item ${!hasNext ? 'disabled' : ''}">
                    <a class="page-link" href="#" data-jikan-page="${cur + 1}">Sonraki</a>
                 </li>`;
        html += '</ul></nav>';
        pagerEl.innerHTML = html;

        pagerEl.querySelectorAll('a[data-jikan-page]').forEach(a => {
            a.addEventListener('click', (e) => {
                e.preventDefault();
                const p = parseInt(a.getAttribute('data-jikan-page'), 10);
                if (!isNaN(p) && p >= 1) {
                    fetchJikan(p);
                    document.getElementById('jikanCatalogContainer')
                        ?.scrollIntoView({ behavior: 'smooth', block: 'start' });
                }
            });
        });
    }

    // ---------- Fetch ----------

    async function fetchJikan(page = 1) {
        if (activeController) activeController.abort();
        activeController = new AbortController();

        const filters = getFilters();
        const url = buildUrl(filters, page);
        const container = document.getElementById('jikanCatalogContainer');
        const pagerEl = document.getElementById('jikanPager');

        // Eğer Tür filtresi var ama genresMap'te bulunamadıysa kullanıcıya bilgi ver
        const turUnknown = filters.tur && !genresMap[filters.tur.toLowerCase().trim()];

        if (container) {
            container.innerHTML = '<div class="col-12 text-center py-4"><div class="spinner-border" role="status"></div></div>';
        }
        if (pagerEl) pagerEl.innerHTML = '';

        try {
            const res = await fetch(url, { signal: activeController.signal });
            if (!res.ok) throw new Error(`Jikan HTTP ${res.status}`);
            const json = await res.json();

            let items = json.data || [];

            // Client-side: yazar adı authors[].name içinde geçenleri tut
            if (filters.yazar) {
                const yzr = filters.yazar.toLowerCase();
                items = items.filter(m =>
                    (m.authors || []).some(a => (a.name || '').toLowerCase().includes(yzr))
                );
            }

            // Client-side: tür genres listesinde bulunmuyorsa name-bazlı fallback filter
            if (turUnknown) {
                const t = filters.tur.toLowerCase();
                items = items.filter(m =>
                    (m.genres || []).some(g => (g.name || '').toLowerCase().includes(t))
                );
            }

            renderResults(items, filters);
            renderPager(json.pagination, items.length);
            currentPage = page;

            if (turUnknown && container) {
                const note = document.createElement('div');
                note.className = 'col-12 mt-2';
                note.innerHTML = `<div class="alert alert-warning py-2 mb-0 small">
                    "<strong>${escapeHtml(filters.tur)}</strong>" Jikan tür listesinde bulunamadı,
                    sayfa içindeki sonuçlar isim eşleşmesiyle süzüldü.
                    Daha doğru sonuç için datalist'ten tür seçin.
                </div>`;
                container.insertBefore(note, container.firstChild);
            }
        } catch (err) {
            if (err.name === 'AbortError') return;
            console.error(err);
            if (container) {
                container.innerHTML = `<div class="col-12"><div class="alert alert-danger">Jikan API hatası: ${escapeHtml(err.message)}</div></div>`;
            }
        }
    }

    // ---------- Sisteme Aktar ----------

    function importManga(manga) {
        const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
        if (!token) {
            alert('Antiforgery token bulunamadı. Sayfayı yenileyin.');
            return;
        }

        const form = document.createElement('form');
        form.method = 'POST';
        form.action = '/Admin/AdminManga/JikanImport';

        const fields = {
            '__RequestVerificationToken': token,
            'ad': manga.ad || '',
            'yazar': manga.yazar || '',
            'tur': manga.tur || '',
            'yayinYili': manga.yayinYili || '',
            'toplamBolum': manga.toplamBolum || '',
            'ozet': manga.ozet || '',
            'gorselUrl': manga.gorselUrl || ''
        };

        Object.entries(fields).forEach(([k, v]) => {
            const input = document.createElement('input');
            input.type = 'hidden';
            input.name = k;
            input.value = v == null ? '' : String(v);
            form.appendChild(input);
        });

        document.body.appendChild(form);
        form.submit();
    }

    // ---------- Event'ler ----------

    function onFilterInput() {
        clearTimeout(debounceTimer);
        debounceTimer = setTimeout(() => fetchJikan(1), DEBOUNCE_MS);
    }

    document.addEventListener('DOMContentLoaded', async () => {
        genresMap = await loadGenres();
        populateGenreDatalist(genresMap);

        ['filterAd', 'filterTur', 'filterYazar', 'filterYayinYili'].forEach(id => {
            const el = document.getElementById(id);
            if (el) el.addEventListener('input', onFilterInput);
        });

        fetchJikan(1);
    });
})();
