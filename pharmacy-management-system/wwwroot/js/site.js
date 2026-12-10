(() => {
    const root = document.documentElement;
    const themes = document.querySelectorAll('[data-theme-toggle]');
    const confirmDialog = document.querySelector('#nova-confirm');
    const confirmedForms = new WeakSet();
    let pendingConfirmation;

    function save(key, value) {
        try {
            localStorage.setItem(key, value);
        } catch {
            // Layout preferences are optional.
        }
    }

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
