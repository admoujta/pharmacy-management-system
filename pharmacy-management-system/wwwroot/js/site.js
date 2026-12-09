(() => {
    const root = document.documentElement;
    const sidebar = document.querySelector('#sidebar');
    const toggle = document.querySelector('#sidebarToggle');
    const shell = document.querySelector('.app-shell');
    const backdrop = document.querySelector('.nav-backdrop');
    const drawerClose = document.querySelector('.drawer-close');
    const desktop = matchMedia('(min-width: 992px)');
    const themes = document.querySelectorAll('[data-theme-toggle]');
    const search = document.querySelector('.top-search input');
    const confirmDialog = document.querySelector('#nova-confirm');
    const confirmedForms = new WeakSet();
    let sidebarTooltips = [];
    let pendingConfirmation;

    function save(key, value) {
        try {
            localStorage.setItem(key, value);
        } catch {
            // Layout preferences are optional.
        }
    }

    function updateNavigation() {
        const drawerOpen = !desktop.matches && root.classList.contains('nav-open');
        const compact = desktop.matches && root.classList.contains('nav-collapsed');
        toggle?.setAttribute('aria-expanded', String(desktop.matches ? !compact : drawerOpen));
        toggle?.setAttribute('aria-label', desktop.matches
            ? (compact ? 'Développer le menu' : 'Réduire le menu')
            : 'Ouvrir le menu');
        if (sidebar && compact && sidebarTooltips.length === 0) {
            sidebarTooltips = [...sidebar.querySelectorAll('.side-link')].map(link => new bootstrap.Tooltip(link, {
                container: 'body', placement: 'right', title: link.getAttribute('aria-label')
            }));
        } else if (!compact) {
            sidebarTooltips.forEach(tooltip => tooltip.dispose());
            sidebarTooltips = [];
        }
        if (shell) shell.inert = drawerOpen;
        if (sidebar) sidebar.inert = !desktop.matches && !drawerOpen;
        if (drawerOpen) {
            sidebar.setAttribute('role', 'dialog');
            sidebar.setAttribute('aria-modal', 'true');
        } else {
            sidebar?.removeAttribute('role');
            sidebar?.removeAttribute('aria-modal');
        }
    }

    function closeDrawer() {
        root.classList.remove('nav-open');
        updateNavigation();
        toggle?.focus();
    }

    toggle?.addEventListener('click', () => {
        if (desktop.matches) {
            const collapsed = root.classList.toggle('nav-collapsed');
            save('nova-sidebar', collapsed ? 'collapsed' : 'expanded');
            updateNavigation();
            return;
        }
        root.classList.add('nav-open');
        updateNavigation();
        drawerClose?.focus();
    });

    backdrop?.addEventListener('click', closeDrawer);
    drawerClose?.addEventListener('click', closeDrawer);
    desktop.addEventListener('change', () => {
        const hadFocus = sidebar?.contains(document.activeElement);
        root.classList.remove('nav-open');
        updateNavigation();
        if (!desktop.matches && hadFocus) toggle?.focus();
    });
    updateNavigation();

    function updateThemeButton() {
        const dark = root.dataset.bsTheme === 'dark';
        for (const theme of themes) {
            const label = dark ? 'Désactiver le mode sombre' : 'Activer le mode sombre';
            theme.setAttribute('aria-pressed', String(dark));
            theme.setAttribute('aria-label', label);
            const text = theme.querySelector('span');
            if (text) text.textContent = label;
            theme.querySelector('i').className = dark ? 'bi bi-sun' : 'bi bi-moon';
        }
    }

    themes.forEach(theme => {
        theme.addEventListener('click', () => {
            root.dataset.bsTheme = root.dataset.bsTheme === 'dark' ? 'light' : 'dark';
            save('nova-theme', root.dataset.bsTheme);
            updateThemeButton();
            document.dispatchEvent(new Event('nova:theme'));
        });
    });
    updateThemeButton();

    document.addEventListener('keydown', event => {
        if (root.classList.contains('nav-open')) {
            if (event.key === 'Escape') closeDrawer();
            if (event.key === 'Tab') {
                const controls = sidebar.querySelectorAll('a[href], button');
                const first = controls[0];
                const last = controls[controls.length - 1];
                if (event.shiftKey && document.activeElement === first) {
                    event.preventDefault();
                    last.focus();
                } else if (!event.shiftKey && document.activeElement === last) {
                    event.preventDefault();
                    first.focus();
                }
            }
            return;
        }
        const commandSearch = (event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k';
        const slashSearch = event.key === '/' && !event.ctrlKey && !event.metaKey &&
            !event.target.closest('input, textarea, select, [contenteditable]');
        if (!event.altKey && !confirmDialog?.open && (commandSearch || slashSearch) && search) {
            event.preventDefault();
            search.focus();
        }
    });

    document.querySelectorAll('[data-password-toggle]').forEach(button => {
        const input = document.getElementById(button.getAttribute('aria-controls'));
        if (!input) return;
        button.hidden = false;
        button.addEventListener('click', () => {
            const show = input.type === 'password';
            input.type = show ? 'text' : 'password';
            button.setAttribute('aria-pressed', String(show));
            button.setAttribute('aria-label', show ? 'Masquer le mot de passe' : 'Afficher le mot de passe');
            button.querySelector('i').className = show ? 'bi bi-eye-slash' : 'bi bi-eye';
        });
    });

    document.querySelectorAll('.row-actions [data-bs-toggle="dropdown"]').forEach(button => {
        new bootstrap.Dropdown(button, {
            popperConfig: defaults => ({ ...defaults, strategy: 'fixed' })
        });
    });

    const scrollRegions = new ResizeObserver(entries => {
        for (const { target } of entries) {
            const overflowing = target.scrollWidth > target.clientWidth;
            if (overflowing) {
                target.tabIndex = 0;
                target.setAttribute('role', 'region');
                if (!target.hasAttribute('aria-label')) target.setAttribute('aria-label', 'Tableau défilant');
            } else {
                target.removeAttribute('tabindex');
            }
        }
    });
    document.querySelectorAll('.table-responsive').forEach(region => scrollRegions.observe(region));

    document.querySelectorAll('[data-print]').forEach(button => {
        button.addEventListener('click', () => window.print());
    });

    confirmDialog?.addEventListener('close', () => {
        const { form, submitter } = pendingConfirmation;
        pendingConfirmation = undefined;
        if (confirmDialog.returnValue === 'confirm') {
            confirmedForms.add(form);
            try {
                form.requestSubmit(submitter || undefined);
            } finally {
                confirmedForms.delete(form);
            }
        }
    });

    document.addEventListener('submit', event => {
        const form = event.target;
        const submitter = event.submitter;
        if (event.defaultPrevented || form.method !== 'post') return;
        const confirmation = form.dataset.confirm;
        if (confirmation && !confirmedForms.has(form)) {
            if (confirmDialog?.showModal) {
                event.preventDefault();
                if (confirmDialog.open) return;
                pendingConfirmation = { form, submitter };
                confirmDialog.returnValue = '';
                confirmDialog.querySelector('#confirm-message').textContent = confirmation;
                confirmDialog.showModal();
                return;
            }
            if (!window.confirm(confirmation)) {
                event.preventDefault();
                return;
            }
        }
        if (submitter) {
            queueMicrotask(() => {
                if (event.defaultPrevented) return;
                submitter.setAttribute('aria-busy', 'true');
                if (!submitter.name) submitter.disabled = true;
            });
        }
    });
    window.addEventListener('pageshow', event => {
        if (!event.persisted) return;
        document.querySelectorAll('button[aria-busy="true"], input[aria-busy="true"]').forEach(button => {
            button.disabled = false;
            button.removeAttribute('aria-busy');
        });
    });
})();
