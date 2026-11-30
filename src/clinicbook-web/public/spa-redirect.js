// Restores deep links encoded by the GitHub Pages 404 fallback.
(function () {
  var query = window.location.search.substring(1);
  if (!query) {
    return;
  }

  try {
    var route = decodeURIComponent(query);
    if (route.startsWith('/')) {
      window.history.replaceState(null, '', route);
    }
  } catch {
    // Leave the current URL unchanged if the fallback query is malformed.
  }
})();
