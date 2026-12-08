/* TaskFlow Gantt: Frappe Gantt reads the bars from the endpoint on #gantt. */
(function () {
  'use strict';

  var host = document.getElementById('gantt');
  if (!host) return;

  var endpoint = host.getAttribute('data-endpoint');
  var emptyBox = document.getElementById('ganttEmpty');
  if (!endpoint) return;

  function showEmpty() {
    if (emptyBox) emptyBox.hidden = false;
    host.hidden = true;
  }

  if (typeof Gantt === 'undefined') {
    showEmpty();
    return;
  }

  fetch(endpoint, { credentials: 'same-origin' })
    .then(function (response) {
      if (!response.ok) throw new Error('Gantt data failed with ' + response.status);
      return response.json();
    })
    .then(function (data) {
      var bars = (data.bars || []).map(function (bar) {
        return {
          id: String(bar.id),
          name: bar.name,
          start: bar.start,
          end: bar.end,
          progress: bar.progress || 0,
          dependencies: bar.dependencies || '',
          custom_class: bar.custom_class || ''
        };
      });

      if (bars.length === 0) {
        showEmpty();
        return;
      }

      if (emptyBox) emptyBox.hidden = true;
      host.hidden = false;

      var gantt = new Gantt('#gantt', bars, {
        view_mode: 'Week',
        date_format: 'YYYY-MM-DD',
        language: 'en',
        bar_height: 26,
        padding: 16
      });

      document.querySelectorAll('[data-scale]').forEach(function (button) {
        button.addEventListener('click', function () {
          var mode = button.getAttribute('data-scale');
          gantt.change_view_mode(mode);
          document.querySelectorAll('[data-scale]').forEach(function (other) {
            other.setAttribute('aria-pressed', other === button ? 'true' : 'false');
          });
        });
      });

      var today = document.getElementById('goToday');
      if (today) {
        today.addEventListener('click', function (event) {
          event.preventDefault();
          gantt.change_view_mode(gantt.options.view_mode || 'Month');
          var scroller = host.querySelector('.gantt-container');
          if (scroller) scroller.scrollLeft = 0;
        });
      }
    })
    .catch(showEmpty);
})();
