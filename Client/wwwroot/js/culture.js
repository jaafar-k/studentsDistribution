// Picks the UI culture before Blazor starts so the first paint already has the right lang/dir.
// Program.cs reads it through appCulture.get(); LanguageToggle saves a new one through appCulture.set().
(function () {
    const storageKey = 'culture';
    const supported = ['en', 'fr', 'ar-LB'];

    function resolve() {
        const saved = localStorage.getItem(storageKey);
        if (supported.includes(saved)) return saved;
        const browser = (navigator.language || '').toLowerCase();
        if (browser.startsWith('fr')) return 'fr';
        if (browser.startsWith('ar')) return 'ar-LB';
        return 'en';
    }

    const culture = resolve();
    const rtl = culture.startsWith('ar');
    document.documentElement.lang = culture;
    document.documentElement.dir = rtl ? 'rtl' : 'ltr';

    if (rtl) {
        const ltrSheet = document.querySelector('link[href*="bootstrap/bootstrap.min"]');
        const rtlSheet = document.getElementById('bootstrap-rtl');
        if (ltrSheet && rtlSheet) {
            rtlSheet.disabled = false;
            ltrSheet.disabled = true;
        }
    }

    // Static markup in index.html is shown before (or without) Blazor, so it can't use the .resx files
    const staticText = {
        fr: { title: 'Répartition des étudiants', loading: 'Chargement…', error: 'Une erreur inattendue s’est produite.', reload: 'Recharger', dismiss: 'Fermer' },
        'ar-LB': { title: 'توزيع الطلاب', loading: 'جارٍ التحميل…', error: 'حدث خطأ غير متوقع.', reload: 'إعادة التحميل', dismiss: 'إغلاق' }
    }[culture];

    if (staticText) {
        document.title = staticText.title;
        document.addEventListener('DOMContentLoaded', function () {
            document.querySelectorAll('[data-l10n]').forEach(function (el) {
                const key = el.getAttribute('data-l10n');
                if (!staticText[key]) return;
                if (el.hasAttribute('aria-label')) el.setAttribute('aria-label', staticText[key]);
                else el.textContent = staticText[key];
            });
        });
    }

    window.appCulture = {
        get: function () { return culture; },
        set: function (value) {
            if (!supported.includes(value)) return;
            localStorage.setItem(storageKey, value);
            location.reload();
        }
    };
})();
