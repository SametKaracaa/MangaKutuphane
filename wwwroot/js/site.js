// ============================================================
// MANGA KÜTÜPHANESİ — site.js
// Tema değiştirme ve Pillar Men kanji animasyonu
// ============================================================

// ============================================================
// BÖLÜM 1: PİLLAR MEN KANJİ OLUŞTURMA FONKSİYONLARI
// ============================================================

/**
 * Tek bir kanji img elemanı oluşturur ve container'a ekler.
 * @param {HTMLElement} container  - Kanjinin ekleneceği div (#kanji-container)
 * @param {string}      kanjiSrc  - Kanji görselinin yolu
 * @param {string}      taraf     - 'left' veya 'right'
 * @param {number}      index     - Döngü sayacı (boyut hesabı için)
 */
// Sabit yerleşim tablosu — her yenilemede aynı görünüm.
// Aşağıdan yukarıya: boyut artıyor, x ekseninde zigzag yapıyor.
// vw birimi: viewport genişliğinin yüzdesi. Zoom/ekran fark etmeksizin oranı korur.
// index 0 = en üst (en büyük), index 4 = en alt (en küçük)
const KANJI_LAYOUT = [
    { topPct: 5,  yatayVw: 5,  derece: 0, boyutVw: 15 }, // En üst — en büyük, hafif içeride
    { topPct: 30, yatayVw: 0,  derece: 0, boyutVw: 12 }, // Tam kenarda
    { topPct: 45, yatayVw: 10, derece: 0, boyutVw: 10 }, // Biraz içeride
    { topPct: 65, yatayVw: 5,  derece: 0, boyutVw: 7  }, // Kenara yakın
    { topPct: 80, yatayVw: 2,  derece: 0, boyutVw: 5  }  // En alt — en küçük
];

function createSingleKanji(container, kanjiSrc, taraf, index) {
    const cfg = KANJI_LAYOUT[index];

    const img = document.createElement('img');
    img.src = kanjiSrc;
    img.alt = '';
    img.setAttribute('aria-hidden', 'true');
    img.style.position  = 'absolute';
    img.style.width     = cfg.boyutVw + 'vw';
    img.style.height    = cfg.boyutVw + 'vw';
    img.style.objectFit = 'contain';
    img.style.top       = cfg.topPct + '%';
    img.style.transform = `rotate(${cfg.derece}deg)`;
    img.style.opacity   = '0.85';

    // Sola mı sağa mı yerleşecek (vw — viewport genişliğine göre)
    if (taraf === 'left') {
        img.style.left = cfg.yatayVw + 'vw';
    } else {
        img.style.right = cfg.yatayVw + 'vw';
    }

    container.appendChild(img);
}

/**
 * Pillar Men teması aktifse #kanji-container'ı kanji görselleriyle doldurur.
 * Tema değiştiğinde container temizlenir ve yeniden oluşturulur.
 */
function createKanjis() {
    const container = document.getElementById('kanji-container');
    if (!container) return;

    // Container'ı temizle (tema geçişlerinde eski kanjiler kalmasın)
    container.innerHTML = '';

    // Hem <html> hem <body> üzerindeki data-theme'i kontrol et (foolproof)
    const currentTheme =
        document.documentElement.getAttribute('data-theme') ||
        document.body.getAttribute('data-theme');

    // Pillar Men teması değilse hiçbir şey ekleme
    if (currentTheme !== 'pillarmen') return;

    // Kullanıcının yüklediği kanji görseli
    const kanjiSrc = '/images/image_2.png';

    console.log('[PillarMen] Kanjiler oluşturuluyor...');

    // Sol sütun: 5 kanji (küçükten büyüğe)
    for (let i = 0; i < 5; i++) {
        createSingleKanji(container, kanjiSrc, 'left', i);
    }

    // Sağ sütun: 5 kanji (küçükten büyüğe)
    for (let i = 0; i < 5; i++) {
        createSingleKanji(container, kanjiSrc, 'right', i);
    }
}

// ============================================================
// BÖLÜM 2: TEMA DEĞİŞTİRME FONKSİYONU
// ============================================================

/**
 * Seçilen temayı anında DOM'a uygular ve
 * arka planda AJAX ile veritabanına kaydeder.
 * Ayrıca Pillar Men kanjilerini günceller.
 * @param {string} selectedTheme - Seçilen tema adı ('light', 'dark', 'space', 'pillarmen')
 * @param {Event}  event         - Tıklama eventi (preventDefault için)
 */
window.changeTheme = function(selectedTheme, event) {
    if (event) {
        event.preventDefault();
    }

    console.log('[Tema] Butona tıklandı, tema: ' + selectedTheme);

    // Anında Görsel Tepki: hem <html> hem <body>'yi güncelle
    document.documentElement.setAttribute('data-theme', selectedTheme);
    document.body.setAttribute('data-theme', selectedTheme);

    // Pillar Men kanjilerini güncelle (tema değişince yeniden oluştur veya temizle)
    createKanjis();

    // Anti-Forgery Token (CSRF) değerini sayfadan oku
    const tokenElement = document.querySelector('input[name="__RequestVerificationToken"]');
    const token = tokenElement ? tokenElement.value : '';

    // Arka planda veritabanına kaydet
    fetch('/api/Settings/ChangeTheme', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': token
        },
        body: JSON.stringify({ theme: selectedTheme })
    })
    .then(response => {
        if (!response.ok) {
            console.error('[Tema] Sunucu hatası. Durum Kodu:', response.status);
        }
        return response.json();
    })
    .then(data => {
        if (data && data.success) {
            console.log('[Tema] Veritabanına kaydedildi: ' + selectedTheme);
        } else {
            console.error('[Tema] Veritabanına kaydedilemedi.', data);
        }
    })
    .catch(error => {
        console.error('[Tema] Fetch Ağ Hatası:', error);
    });
};

// ============================================================
// BÖLÜM 3: SAYFA YÜKLENDİĞİNDE TETİKLE
// ============================================================

document.addEventListener('DOMContentLoaded', function () {
    // Event listener (yedek güvence — inline onclick zaten var)
    const themeBtns = document.querySelectorAll('.theme-btn');
    themeBtns.forEach(btn => {
        btn.addEventListener('click', function (e) {
            const selectedTheme = this.getAttribute('data-theme-val');
            window.changeTheme(selectedTheme, e);
        });
    });

    // Pillar Men aktifse sayfa açıldığında kanjileri oluştur
    createKanjis();
});
