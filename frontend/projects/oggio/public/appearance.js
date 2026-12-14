// Applies a chosen theme before first paint (L2-109). A file of its own because the
// content security policy (script-src 'self') blocks inline scripts.
(function () {
  try {
    var choice = localStorage.getItem('oggio.appearance');
    if (choice === 'light' || choice === 'dark') {
      document.documentElement.dataset.appearance = choice;
    }
  } catch {
    // Blocked storage leaves the device preference in charge.
  }
})();
