(() => {
    const pos = document.querySelector('[data-pos]');
    if (!pos) return;

    const select = selector => pos.querySelector(selector);
    const query = select('[data-product-query]');
    const category = select('[data-product-category]');
    const products = select('[data-products]');
    const productStatus = select('[data-product-status]');
    const items = select('[data-cart-items]');
    const cartStatus = select('[data-cart-status]');
    const submit = select('[data-cart-submit]');
    const money = new Intl.NumberFormat('fr-MA', { style: 'currency', currency: 'MAD' });
    const date = new Intl.DateTimeFormat('fr-MA', { timeZone: 'UTC' });
    const cart = new Map();
    let request;
    let timer;

    function updateCart(message = '') {
        let total = 0;
        let invalid = false;
        let index = 0;
        for (const { lot, row, input } of cart.values()) {
            const quantity = input.valueAsNumber;
            const valid = Number.isInteger(quantity) && quantity > 0 && quantity <= lot.stock && lot.price > 0;
            const subtotal = Number.isFinite(quantity) && quantity > 0 ? quantity * lot.price : 0;
            row.querySelector('[data-subtotal]').textContent = money.format(subtotal);
            row.querySelector('[data-lot-id]').name = 'Lignes[' + index + '].IdLot';
            input.name = 'Lignes[' + index + '].Quantite';
            input.setAttribute('aria-invalid', String(!valid));
            invalid ||= !valid;
            total += subtotal;
            index++;
        }
        select('[data-cart-empty]').hidden = cart.size > 0;
        select('[data-cart-total]').value = money.format(total);
        cartStatus.textContent = invalid ? 'Vérifiez les quantités ou retirez les lots indisponibles.' : message;
        cartStatus.classList.toggle('text-danger', invalid);
        submit.disabled = invalid || cart.size === 0;
    }

    function setLot(row, lot) {
        row.querySelector('[data-name]').textContent = lot.medicine;
        const expiry = date.format(new Date(lot.expiry.slice(0, 10)));
        row.querySelector('[data-meta]').textContent = lot.batch
            ? lot.stock + ' dispo. · première échéance ' + expiry + ' · lot ' + lot.batch
            : 'Lot indisponible';
    }

    function add(lot, quantity, restoring = false) {
        const existing = cart.get(lot.id);
        if (existing) {
            if (!restoring && (existing.input.valueAsNumber || 0) + quantity > lot.stock) {
                cartStatus.textContent = 'Stock disponible atteint pour ' + lot.medicine + '.';
                cartStatus.classList.add('text-danger');
                return;
            }
            existing.lot = lot;
            existing.input.value = (existing.input.valueAsNumber || 0) + quantity;
            existing.input.max = lot.stock;
            setLot(existing.row, lot);
        } else {
            const row = select('[data-cart-template]').content.firstElementChild.cloneNode(true);
            const input = row.querySelector('[data-quantity]');
            const remove = row.querySelector('[data-remove]');
            setLot(row, lot);
            input.value = quantity;
            input.max = lot.stock;
            row.querySelector('[data-quantity-label]').textContent = 'Quantité · ' + lot.medicine + ' · ' + lot.batch;
            row.querySelector('[data-lot-id]').value = lot.id;
            remove.setAttribute('aria-label', 'Retirer ' + lot.medicine + ' · ' + lot.batch);
            input.addEventListener('input', () => updateCart());
            remove.addEventListener('click', () => {
                cart.delete(lot.id);
                const next = row.nextElementSibling ?? row.previousElementSibling;
                row.remove();
                updateCart();
                (next?.querySelector('[data-remove]') ?? query).focus();
            });
            cart.set(lot.id, { lot, row, input });
            items.append(row);
        }
        updateCart(restoring ? '' : lot.medicine + ' ajouté au panier.');
    }

    async function search(addBarcode = false) {
        clearTimeout(timer);
        request?.abort();
        const current = new AbortController();
        request = current;
        const url = new URL(pos.dataset.url, location.href);
        const term = query.value.trim();
        url.searchParams.set('q', term);
        if (category.value) url.searchParams.set('categorie', category.value);
        products.setAttribute('aria-busy', 'true');
        productStatus.textContent = 'Recherche en cours…';
        try {
            const response = await fetch(url, { signal: current.signal, headers: { Accept: 'application/json' } });
            if (!response.ok) throw new Error('Recherche indisponible');
            const lots = await response.json();
            if (request !== current) return;
            const barcode = addBarcode && term && lots.find(lot => lot.barcode.toUpperCase() === term.toUpperCase());
            if (barcode) {
                add(barcode, 1);
                query.select();
            }
            products.replaceChildren();
            for (const lot of lots) {
                const row = select('[data-product-template]').content.firstElementChild.cloneNode(true);
                setLot(row, lot);
                row.querySelector('[data-price]').textContent = money.format(lot.price);
                const button = row.querySelector('[data-add]');
                button.setAttribute('aria-label', 'Ajouter ' + lot.medicine + ' · ' + lot.batch);
                button.addEventListener('click', () => add(lot, 1));
                products.append(row);
            }
            productStatus.textContent = lots.length === 0 ? 'Aucun lot disponible pour cette recherche.' :
                lots.length === 24 ? '24 références affichées. Affinez la recherche pour voir d’autres résultats.' : '';
        } catch (error) {
            if (request === current && error.name !== 'AbortError') {
                productStatus.textContent = 'Recherche indisponible. Réessayez.';
            }
        } finally {
            if (request === current) products.removeAttribute('aria-busy');
        }
    }

    for (const { lot, quantity } of JSON.parse(pos.dataset.cart)) add(lot, quantity, true);
    updateCart();
    select('[data-product-search]').addEventListener('click', () => search());
    category.addEventListener('change', () => search());
    query.addEventListener('input', () => {
        clearTimeout(timer);
        request?.abort();
        timer = setTimeout(search, 250);
    });
    query.addEventListener('keydown', event => {
        if (event.key !== 'Enter') return;
        event.preventDefault();
        search(true);
    });
    pos.closest('form').addEventListener('submit', event => {
        updateCart();
        if (submit.disabled) event.preventDefault();
    });
    search();
})();
