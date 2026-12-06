// TaskFlow shared layout: keyboard shortcuts
(function () {
  var search = document.getElementById('globalSearch');
  var modalEl = document.getElementById('shortcutsModal');
  var pendingG = false, gTimer = null;

  function typing(el) {
    return el && (el.tagName === 'INPUT' || el.tagName === 'TEXTAREA' || el.tagName === 'SELECT' || el.isContentEditable);
  }

  document.addEventListener('keydown', function (e) {
    // Ctrl/Cmd + K -> focus search (works even while typing)
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
      e.preventDefault();
      if (search) { search.focus(); search.select(); }
      return;
    }
    if (typing(e.target) || e.ctrlKey || e.metaKey || e.altKey) return;

    if (e.key === '/') { e.preventDefault(); if (search) search.focus(); return; }

    if (e.key === '?') {
      if (modalEl && window.bootstrap) bootstrap.Modal.getOrCreateInstance(modalEl).show();
      return;
    }

    if (e.key.toLowerCase() === 't') {
      var toggle = document.querySelector('[aria-label="Toggle theme"]');
      if (toggle) toggle.click();
      return;
    }

    // "g" then a letter -> go to a page (links marked with data-shortcut="x")
    if (pendingG) {
      pendingG = false; clearTimeout(gTimer);
      var link = document.querySelector('[data-shortcut="' + e.key.toLowerCase() + '"]');
      if (link && link.getAttribute('href') && link.getAttribute('href') !== '#') window.location = link.href;
      return;
    }
    if (e.key.toLowerCase() === 'g') {
      pendingG = true;
      gTimer = setTimeout(function () { pendingG = false; }, 1200);
    }
  });
})();
