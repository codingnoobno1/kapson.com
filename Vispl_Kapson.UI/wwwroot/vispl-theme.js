window.visplErpTheme = (function () {
    const STORAGE_KEY = 'vispl_erp_theme_v1';

    function applyVars(payload) {
        if (!payload || !payload.vars) return;
        const root = document.documentElement;
        for (const [k, v] of Object.entries(payload.vars)) {
            root.style.setProperty(k, v);
        }
        root.setAttribute('data-vispl-theme', payload.key || 'kapson-navy');
        root.setAttribute('data-vispl-dark', payload.isDark ? 'true' : 'false');
    }

    return {
        apply: function (payload, persistCache) {
            applyVars(payload);
            if (persistCache) {
                try {
                    localStorage.setItem(STORAGE_KEY, JSON.stringify(payload));
                } catch (_) { }
            }
        }
    };
})();
