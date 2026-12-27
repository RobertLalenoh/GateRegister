// Gate Register: small client-side helpers (no framework needed)
// The whole file is one "immediately invoked function": (() => { ... })() runs at once,
// keeps its variables private, and returns an object with the functions views may call
// (here only GateRegister.autoRefresh). The script is loaded at the end of <body>,
// so all HTML elements already exist when it runs.
window.GateRegister = (() => {
    // Clock in the top bar
    const clock = document.getElementById('clock');
    if (clock) {
        const tz = clock.dataset.tz || undefined;
        const lang = document.documentElement.lang === 'id' ? 'id-ID' : 'en-GB';
        // toLocaleTimeString with timeZone shows Jakarta time even if the tablet's clock is set differently.
        const tick = () => {
            try { clock.textContent = new Date().toLocaleTimeString(lang, { hour: '2-digit', minute: '2-digit', timeZone: tz }); } catch (e) { }
        };
        tick();
        setInterval(tick, 15000);
    }

    // Instant search on the guard screen: <input data-filter="#list .person" data-empty="#listEmpty">
    // data-* attributes are read via element.dataset: data-filter -> input.dataset.filter.
    document.querySelectorAll('input[data-filter]').forEach(input => {
        const apply = () => {
            const q = input.value.trim().toLowerCase();
            let shown = 0;
            document.querySelectorAll(input.dataset.filter).forEach(row => {
                const hit = !q || (row.dataset.search || '').includes(q);
                // The hidden property adds/removes the HTML hidden attribute; Bootstrap makes [hidden] display:none.
                row.hidden = !hit;
                if (hit) shown++;
            });
            const empty = input.dataset.empty && document.querySelector(input.dataset.empty);
            if (empty) empty.hidden = shown > 0;
        };
        input.addEventListener('input', apply);
        apply();
    });

    // Filter forms that submit themselves: <form data-autosubmit>
    document.querySelectorAll('form[data-autosubmit]').forEach(form => {
        let timer;
        // change = a select, radio or date changed: submit at once. input = typing: wait 400 ms after
        // the last key press (debounce), so the page does not reload on every letter.
        form.addEventListener('change', () => form.requestSubmit());
        form.addEventListener('input', e => {
            if (e.target.type !== 'search' && e.target.type !== 'text') return;
            clearTimeout(timer);
            timer = setTimeout(() => form.requestSubmit(), 400);
        });
    });

    // Keep typing where you left off after an auto-submitted search
    const q = document.querySelector('form[data-autosubmit] input[type=search]');
    if (q && q.value) { q.focus(); q.setSelectionRange(q.value.length, q.value.length); }

    // Reload the guard screen regularly so other gates' check-ins appear,
    // but never while the guard is typing or a form field has focus.
    function autoRefresh(seconds) {
        setInterval(() => {
            const a = document.activeElement;
            const busy = a && (a.tagName === 'INPUT' || a.tagName === 'TEXTAREA' || a.tagName === 'SELECT') && a.value;
            if (!busy && document.visibilityState === 'visible') location.reload();
        }, seconds * 1000);
    }

    return { autoRefresh };
})();
