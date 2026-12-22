// Loaded in <head> so the theme is applied before first paint (no light flash).
// Mode is 'light', 'dark' or 'system'; the effective theme goes on <html data-theme>.
(function () {
    const storageKey = 'theme';
    const media = window.matchMedia('(prefers-color-scheme: dark)');

    function getMode() {
        try {
            const mode = localStorage.getItem(storageKey);
            return mode === 'light' || mode === 'dark' ? mode : 'system';
        } catch {
            return 'system';
        }
    }

    function apply(mode) {
        const dark = mode === 'dark' || (mode === 'system' && media.matches);
        document.documentElement.setAttribute('data-theme', dark ? 'dark' : 'light');
    }

    apply(getMode());
    media.addEventListener('change', () => {
        if (getMode() === 'system')
            apply('system');
    });

    window.appTheme = {
        getMode,
        setMode(mode) {
            try {
                if (mode === 'system')
                    localStorage.removeItem(storageKey);
                else
                    localStorage.setItem(storageKey, mode);
            } catch {
                // Storage unavailable (private mode): still apply for this session
            }
            apply(mode);
        }
    };
})();
