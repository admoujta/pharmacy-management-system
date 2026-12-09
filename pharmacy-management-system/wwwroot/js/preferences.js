(() => {
    const root = document.documentElement;
    const systemTheme = matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
    root.dataset.bsTheme = systemTheme;
    try {
        root.dataset.bsTheme = localStorage.getItem('nova-theme') || systemTheme;
        root.classList.toggle('nav-collapsed', localStorage.getItem('nova-sidebar') === 'collapsed');
    } catch {
        // Browser storage is optional.
    }
})();
