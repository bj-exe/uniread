(() => {
    const form = document.getElementById('analytics-filter');
    const results = document.getElementById('analytics-results');
    const dialog = document.getElementById('report-detail');
    const status = document.getElementById('refresh-status');
    const auto = document.getElementById('auto-refresh');
    const { from, to, range, subject, minPrice, maxPrice } = form.elements;
    const money = new Intl.NumberFormat('en-PH', { style: 'currency', currency: 'PHP' });
    const visible = new Set(['active', 'sold']);
    const metric = new Map();
    let data, pending;

    function renderLegend(chart) {
        const inventory = chart.dataset.chart === 'inventory';
        const selected = metric.get(chart.dataset.group) || 'days';
        chart.querySelectorAll('.chart-legend button').forEach(button => {
            const series = button.dataset.series;
            const on = inventory ? visible.has(series) : series === selected;
            button.setAttribute('aria-pressed', String(on));
            button.disabled = inventory && on && visible.size === 1;
        });
        chart.querySelectorAll('.report-bar').forEach(bar => {
            if (inventory) {
                bar.hidden = !visible.has(bar.dataset.series);
            } else {
                bar.dataset.series = selected;
                bar.querySelector('strong').textContent = bar.dataset[selected];
                bar.querySelector('.bar-line span').style.width = bar.dataset[selected + 'Width'];
            }
        });
    }

    function sync() {
        const state = results.querySelector('#analytics-state').dataset;
        data = JSON.parse(results.querySelector('#report-data').textContent);
        const current = subject.value;
        const choices = new Set(data.subjects);
        if (current) choices.add(current);
        subject.replaceChildren(new Option('All subjects', ''));
        choices.forEach(name => subject.add(new Option(name, name)));
        subject.value = current;
        range.value = state.range;
        from.value = state.from;
        to.value = state.to;
        document.getElementById('rangeLabel').textContent = state.label;
        form.querySelectorAll('[data-range]').forEach(button => {
            const active = button.dataset.range === state.range;
            button.classList.toggle('active', active);
            button.setAttribute('aria-pressed', String(active));
        });
        results.querySelectorAll('.report-chart').forEach(renderLegend);
    }

    function showDetails(chart, bar) {
        const sold = bar.dataset.series !== 'active';
        const rows = data.listings.filter(x => x[chart.dataset.group] === bar.dataset.key && !!x.sold === sold);
        const total = rows.reduce((sum, x) => sum + x.price, 0);
        const views = rows.reduce((sum, x) => sum + x.views, 0);
        dialog.querySelector('h2').textContent = bar.dataset.key;
        dialog.querySelector('p').textContent =
            rows.length + (sold ? ' sold' : ' active') + ' · ' + money.format(total) +
            ' total listing value · ' + views + ' views';
        dialog.querySelector('ul').replaceChildren(...rows.map(x => {
            const li = document.createElement('li');
            const title = document.createElement('b');
            title.textContent = x.title + ' · ' + money.format(x.price);
            const detail = document.createElement('div');
            detail.textContent = [x.subject, x.condition, x.views + ' views', 'Listed ' + x.listed,
                x.sold ? 'Sold ' + x.sold + ' (' + x.days.toFixed(1) + ' days)' : 'Active'].join(' · ');
            li.append(title, detail);
            return li;
        }));
        dialog.showModal();
        dialog.scrollTop = 0;
    }

    results.addEventListener('click', event => {
        const button = event.target.closest('button[data-series]');
        if (!button) return;
        const chart = button.closest('.report-chart');
        if (button.classList.contains('report-bar')) return showDetails(chart, button);
        const series = button.dataset.series;
        if (chart.dataset.chart === 'inventory') {
            if (visible.has(series)) visible.delete(series);
            else visible.add(series);
        } else {
            metric.set(chart.dataset.group, series);
        }
        renderLegend(chart);
    });

    function validatePrices() {
        maxPrice.setCustomValidity(minPrice.valueAsNumber > maxPrice.valueAsNumber
            ? 'Maximum price must be at least the minimum price.' : '');
    }

    function updated() {
        status.textContent = 'Updated ' + new Date().toLocaleTimeString();
    }

    async function load(background = false) {
        validatePrices();
        if (!(background ? form.checkValidity() : form.reportValidity())) return;
        pending?.abort();
        const request = new AbortController();
        pending = request;
        const params = new URLSearchParams(new FormData(form));
        if (range.value !== 'custom') {
            params.delete('from');
            params.delete('to');
        }
        for (const [key, value] of [...params]) if (!value) params.delete(key);
        const url = form.action + '?' + params;
        results.setAttribute('aria-busy', 'true');
        results.classList.toggle('loading', !background);
        try {
            const response = await fetch(url, {
                signal: request.signal, headers: { 'X-Requested-With': 'XMLHttpRequest' }
            });
            if (response.redirected) return location.reload();
            if (!response.ok) throw new Error();
            const html = await response.text();
            if (pending !== request || request.signal.aborted || (background && (dialog.open || !auto.checked))) return;
            const template = document.createElement('template');
            template.innerHTML = html;
            const next = template.content.querySelector('#report-data');
            if (!next) throw new Error();
            if (!background || next.textContent !== results.querySelector('#report-data').textContent ||
                template.content.querySelector('#analytics-state').dataset.label !== document.getElementById('rangeLabel').textContent) {
                results.replaceChildren(template.content);
                sync();
            }
            history.replaceState(null, '', url);
            updated();
        } catch (error) {
            if (!request.signal.aborted) status.textContent = 'Update failed. Showing previous results. Try Refresh.';
        } finally {
            if (pending === request) {
                pending = null;
                results.classList.remove('loading');
                results.setAttribute('aria-busy', 'false');
            }
        }
    }

    form.addEventListener('input', () => {
        pending?.abort();
        validatePrices();
    });
    form.addEventListener('change', event => {
        if (event.target === from || event.target === to) {
            if (from.value && to.value && from.value > to.value) [from.value, to.value] = [to.value, from.value];
            range.value = from.value || to.value ? 'custom' : 'all';
        }
        load();
    });
    form.querySelectorAll('[data-range]').forEach(button => button.addEventListener('click', () => {
        range.value = button.dataset.range;
        load();
    }));
    form.addEventListener('submit', event => {
        if (event.submitter?.name === 'format') return;
        event.preventDefault();
        load();
    });
    function tick() {
        if (auto.checked && !pending && !document.hidden && !dialog.open &&
            !document.activeElement.matches('#analytics-filter input:focus')) load(true);
    }
    document.getElementById('refresh-now').addEventListener('click', () => load());
    auto.addEventListener('change', tick);
    document.addEventListener('visibilitychange', tick);
    setInterval(tick, 15000);
    sync();
    updated();
})();
