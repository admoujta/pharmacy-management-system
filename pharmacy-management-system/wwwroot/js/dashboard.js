(() => {
    const colors = ['#047857', '#2563eb', '#b45309', '#7c3aed', '#0e7490', '#be123c', '#64748b', '#4d7c0f'];
    const darkColors = ['#34d399', '#60a5fa', '#fbbf24', '#a78bfa', '#22d3ee', '#fb7185', '#94a3b8', '#a3e635'];
    const charts = [];
    const formatter = new Intl.NumberFormat('fr-MA', { maximumFractionDigits: 2 });

    function render() {
        charts.splice(0).forEach(chart => chart.destroy());
        const style = getComputedStyle(document.documentElement);
        const muted = style.getPropertyValue('--muted').trim();
        const border = style.getPropertyValue('--border').trim();
        const surface = style.getPropertyValue('--surface').trim();
        const trend = style.getPropertyValue('--chart-line').trim();
        const fill = style.getPropertyValue('--chart-fill').trim();
        const dark = document.documentElement.dataset.bsTheme === 'dark';
        Chart.defaults.font.family = style.getPropertyValue('--font').trim();

        document.querySelectorAll('canvas[data-chart]').forEach(canvas => {
            const { Desc, Type, Labels, Values } = JSON.parse(canvas.dataset.chart);
            const circle = Type === 'doughnut';
            const horizontal = Type === 'horizontal';
            const line = Type === 'line';
            const valuesAxis = { beginAtZero: true, ticks: { color: muted, callback: value => formatter.format(value) }, grid: { color: border } };
            const labelsAxis = { ticks: { color: muted, maxTicksLimit: horizontal ? undefined : 8 }, grid: { display: false } };
            const chart = new Chart(canvas, {
                type: horizontal ? 'bar' : Type,
                data: {
                    labels: Labels,
                    datasets: [{
                        label: Desc,
                        data: Values,
                        backgroundColor: circle ? (dark ? darkColors : colors) : line ? fill : trend,
                        borderColor: circle ? surface : trend,
                        borderWidth: circle ? 3 : line ? 2 : 0,
                        borderRadius: circle ? 0 : 5,
                        fill: line,
                        tension: .3,
                        cubicInterpolationMode: 'monotone',
                        pointRadius: Labels.length < 20 ? 3 : 0
                    }]
                },
                options: {
                    indexAxis: horizontal ? 'y' : 'x',
                    maintainAspectRatio: false,
                    animation: false,
                    cutout: '69%',
                    scales: circle ? undefined : { x: horizontal ? valuesAxis : labelsAxis, y: horizontal ? labelsAxis : valuesAxis },
                    plugins: {
                        legend: { display: circle, position: 'bottom', labels: { color: muted, usePointStyle: true, boxWidth: 9 } },
                        tooltip: { callbacks: { label: context => formatter.format(context.raw) } }
                    }
                }
            });
            charts.push(chart);
        });
    }

    if (window.Chart) {
        render();
        document.addEventListener('nova:theme', render);
    }
})();
