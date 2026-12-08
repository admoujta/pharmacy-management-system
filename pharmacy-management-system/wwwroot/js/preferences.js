(() => {
    try {
        document.documentElement.dataset.bsTheme = localStorage.getItem('nova-theme') === 'dark' ? 'dark' : 'light';
        document.documentElement.classList.toggle('nav-collapsed', localStorage.getItem('nova-sidebar') === 'collapsed');
    } catch {
        // Browser storage is optional.
    }
})();
