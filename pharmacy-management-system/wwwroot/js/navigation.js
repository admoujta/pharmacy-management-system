(() => {
    const root = document.documentElement;
    const sidebar = document.querySelector('#sidebar');
    const shell = document.querySelector('.app-shell');
    const skipLink = document.querySelector('.skip-link');
    const mode = sidebar.querySelector('.sidebar-mode');
    const opener = document.querySelector('.drawer-toggle');
    const closer = sidebar.querySelector('.drawer-close');
    const backdrop = document.querySelector('.nav-backdrop');
    const account = sidebar.querySelector('.account-trigger');
    const search = document.querySelector('#global-search');
    const desktop = matchMedia('(min-width: 992px)');
    const sections = [...sidebar.querySelectorAll('[data-nav-section]')].map(element => ({
        id: element.dataset.navSection,
        element,
        button: element.querySelector('.side-section-toggle'),
        panel: element.querySelector('.side-section-panel')
    }));
    const current = sections.find(section => section.element.dataset.current);
    let opened = current?.id;
    let tooltips = [];

    if (!opened) {
        try {
            const remembered = sessionStorage.getItem('nova-sidebar-section');
            opened = sections.find(section => section.id === remembered)?.id;
        } catch {
            // Navigation also works when storage is unavailable.
        }
    }

    function updateNavigation() {
        const compact = desktop.matches && root.classList.contains('nav-collapsed');
        const drawerOpen = !desktop.matches && root.classList.contains('nav-open');
        const modeLabel = compact ? 'Développer le menu' : 'Réduire le menu';
        mode.setAttribute('aria-label', modeLabel);
        mode.title = modeLabel;
        mode.setAttribute('aria-expanded', String(!compact));
        opener.setAttribute('aria-expanded', String(drawerOpen));
        sidebar.inert = !desktop.matches && !drawerOpen;
        shell.inert = drawerOpen;
        skipLink.inert = drawerOpen;
        if (drawerOpen) {
            sidebar.setAttribute('role', 'dialog');
            sidebar.setAttribute('aria-modal', 'true');
        } else {
            sidebar.removeAttribute('role');
            sidebar.removeAttribute('aria-modal');
        }

        for (const section of sections) {
            const expanded = !compact && opened === section.id;
            section.element.dataset.open = String(expanded);
            section.button.setAttribute('aria-expanded', String(expanded));
            section.panel.inert = !expanded;
        }

        if (compact && tooltips.length === 0) {
            tooltips = [...sidebar.querySelectorAll('[data-rail-tooltip]')].map(element => new bootstrap.Tooltip(element, {
                container: 'body', placement: 'right', title: element.dataset.railTooltip
            }));
        } else if (!compact && tooltips.length > 0) {
            tooltips.forEach(tooltip => tooltip.dispose());
            tooltips = [];
        }
    }

    function setCompact(compact) {
        root.classList.toggle('nav-collapsed', compact);
        try {
            localStorage.setItem('nova-sidebar', compact ? 'collapsed' : 'expanded');
        } catch {
            // The current document still remembers the mode.
        }
    }

    for (const section of sections) {
        section.button.addEventListener('click', () => {
            sidebar.dataset.interacted = '';
            const compact = desktop.matches && root.classList.contains('nav-collapsed');
            opened = !compact && opened === section.id ? undefined : section.id;
            if (compact) setCompact(false);
            try {
                sessionStorage.setItem('nova-sidebar-section', opened ?? '');
            } catch {
                // The current document still remembers the open section.
            }
            updateNavigation();
        });
    }

    function closeDrawer(focusTarget = opener) {
        if (!root.classList.contains('nav-open')) return;
        bootstrap.Dropdown.getInstance(account)?.hide();
        root.classList.remove('nav-open');
        updateNavigation();
        focusTarget.focus({ preventScroll: true });
    }

    mode.addEventListener('click', () => {
        bootstrap.Dropdown.getInstance(account)?.hide();
        setCompact(!root.classList.contains('nav-collapsed'));
        updateNavigation();
    });
    opener.addEventListener('click', () => {
        root.classList.add('nav-open');
        updateNavigation();
        closer.focus({ preventScroll: true });
    });
    closer.addEventListener('click', () => closeDrawer());
    backdrop.addEventListener('click', () => closeDrawer());
    sidebar.addEventListener('click', event => {
        if (event.target.closest('a[href]') && !event.ctrlKey && !event.metaKey && !event.shiftKey && !event.altKey) closeDrawer();
    });
    desktop.addEventListener('change', () => {
        const focused = document.activeElement;
        const drawerHadFocus = root.classList.contains('nav-open') && sidebar.contains(focused);
        bootstrap.Dropdown.getInstance(account)?.hide();
        root.classList.remove('nav-open');
        updateNavigation();
        if (!desktop.matches && sidebar.contains(focused)) opener.focus();
        if (desktop.matches && (drawerHadFocus || focused === opener)) mode.focus();
    });

    function focusSearch() {
        if (root.classList.contains('nav-open')) closeDrawer(search);
        else search.focus();
    }

    sidebar.querySelector('[data-sidebar-search]')?.addEventListener('click', focusSearch);

    document.addEventListener('keydown', event => {
        if (event.defaultPrevented) return;
        const drawerOpen = root.classList.contains('nav-open');
        const commandSearch = (event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k';
        const slashSearch = !drawerOpen && event.key === '/' && !event.ctrlKey && !event.metaKey &&
            !event.target.closest('input, textarea, select, [contenteditable]');
        if (search && !event.altKey && !document.querySelector('#nova-confirm[open]') && (commandSearch || slashSearch)) {
            event.preventDefault();
            focusSearch();
            return;
        }
        if (!drawerOpen) return;

        if (event.key === 'Escape') {
            event.preventDefault();
            closeDrawer();
        }
        if (event.key === 'Tab') {
            const controls = [...sidebar.querySelectorAll('a[href], button:not(:disabled)')]
                .filter(control => control.offsetParent !== null && !control.closest('[inert]'));
            const first = controls[0];
            const last = controls.at(-1);
            const focused = document.activeElement;
            if (!controls.includes(focused) || (event.shiftKey ? focused === first : focused === last)) {
                event.preventDefault();
                (event.shiftKey ? last : first).focus();
            }
        }
    });

    updateNavigation();
})();
