const chart = document.getElementById('brandChart');
if (chart) {
  // The chart puts the name into the page as it is, so a name with tags in it would become a part of the page.
  const asText = name => new Option(name).innerHTML;
  new ApexCharts(chart, {
    chart: { type: 'bar', height: 300, toolbar: { show: false } },
    colors: ['#435ebe'],
    dataLabels: { enabled: false },
    series: [{ name: 'Models', data: JSON.parse(chart.dataset.counts) }],
    tooltip: { x: { formatter: asText } },
    xaxis: { categories: JSON.parse(chart.dataset.names) },
  }).render();
}
