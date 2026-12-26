const chart = document.getElementById('brandChart');
if (chart) {
  new ApexCharts(chart, {
    chart: { type: 'bar', height: 300, toolbar: { show: false } },
    colors: ['#435ebe'],
    dataLabels: { enabled: false },
    series: [{ name: 'Models', data: JSON.parse(chart.dataset.counts) }],
    xaxis: { categories: JSON.parse(chart.dataset.names) },
  }).render();
}
