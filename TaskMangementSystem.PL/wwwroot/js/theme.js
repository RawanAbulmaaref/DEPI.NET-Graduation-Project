/* TaskFlow light / dark theme: remembers the choice, applies it before first paint */
(function () {
  var K = 'tf-theme';
  function get() { try { return localStorage.getItem(K) || 'light'; } catch (e) { return 'light'; } }
  function apply(t) {
    var d = document.documentElement;
    d.setAttribute('data-theme', t); d.setAttribute('data-bs-theme', t);
    document.querySelectorAll('[aria-label="Toggle theme"] i').forEach(function (i) { i.className = 'bi bi-' + (t === 'dark' ? 'sun' : 'moon'); });
  }
  apply(get());
  document.addEventListener('DOMContentLoaded', function () {
    apply(get());
    document.querySelectorAll('[aria-label="Toggle theme"]').forEach(function (b) {
      b.addEventListener('click', function (e) {
        e.preventDefault();
        var t = get() === 'dark' ? 'light' : 'dark';
        try { localStorage.setItem(K, t); } catch (x) {}
        apply(t);
      });
    });
  });
})();
