/* TaskFlow timer: ticks the running clock on the time tracking page. */
(function () {
  'use strict';

  var card = document.getElementById('timerCard');
  var clock = document.getElementById('timerClock');
  if (!card || !clock) return;

  var raw = card.getAttribute('data-started-at');
  if (!raw) return;

  var started = new Date(raw);
  if (isNaN(started.getTime())) return;

  function pad(value) { return String(value).padStart(2, '0'); }

  function render() {
    var seconds = Math.max(0, Math.floor((Date.now() - started.getTime()) / 1000));
    clock.textContent = pad(Math.floor(seconds / 3600)) + ':' + pad(Math.floor(seconds % 3600 / 60)) + ':' + pad(seconds % 60);
  }

  render();
  setInterval(render, 1000);
})();
