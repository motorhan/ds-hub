/* Runs synchronously in <head> (no defer) so the correct theme is applied before first paint.
   Kept as an external file so the Content-Security-Policy can forbid all inline scripts. */
(function () {
  var theme = null;
  try {
    var saved = localStorage.getItem('dshub-theme');
    if (saved === 'light' || saved === 'dark') theme = saved;
  } catch (e) {}
  if (!theme && window.matchMedia) {
    // First visit: follow the operating system preference
    theme = window.matchMedia('(prefers-color-scheme: light)').matches ? 'light' : 'dark';
  }
  document.documentElement.setAttribute('data-theme', theme || 'dark');
})();
