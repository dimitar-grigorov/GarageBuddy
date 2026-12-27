// Runs before anything is drawn. Later the page would flash in light colours first.
document.documentElement.dataset.bsTheme = localStorage.getItem('theme')
  ?? (matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
