(() => {
    const colors = ['#059669', '#60a5fa', '#f59e0b', '#a78bfa', '#2dd4bf', '#ef7474', '#64748b', '#84cc16'];
    const charts = [];
    const formatter = new Intl.NumberFormat('fr-MA', { maximumFractionDigits: 2 });

    function render() {
        charts.splice(0).forEach(chart => chart.destroy());
        const style = getComputedStyle(document.documentElement);
        const muted = style.getPropertyValue('--muted').trim();
        const border = style.getPropertyValue('--border').trim();
        const surface = style.getPropertyValue('--surface').trim();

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
                        backgroundColor: circle ? colors : line ? 'rgba(5,150,105,.12)' : '#10b981',
                        borderColor: circle ? surface : '#059669',
                        borderWidth: circle ? 3 : line ? 2 : 0,
                        borderRadius: circle ? 0 : 5,
                        fill: line,
                        tension: .3,
                        pointRadius: Labels.length < 32 ? 3 : 0
                    }]
                },
                options: {
                    indexAxis: horizontal ? 'y' : 'x',
                    maintainAspectRatio: false,
                    animation: false,
                    cutout: '69%',
                    scales: circle ? undefined : { x: horizontal ? valuesAxis : labelsAxis, y: horizontal ? labelsAxis : valuesAxis },
                    plugins: {
                        legend: { display: circle, position: 'bottom', labels: { color: muted, usePointStyle: true } },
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
