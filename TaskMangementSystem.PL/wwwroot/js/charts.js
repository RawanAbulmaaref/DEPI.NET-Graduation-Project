/* TaskFlow charts: every canvas marked data-chart="..." loads its series from data-endpoint
   and draws it with Chart.js. The server sends plain JSON, so nothing is inlined in the page. */
(function () {
  'use strict';

  if (typeof Chart === 'undefined') return;

  var css = getComputedStyle(document.documentElement);
  function token(name, fallback) {
    var value = css.getPropertyValue(name);
    return value && value.trim() ? value.trim() : fallback;
  }

  var text = token('--tf-muted', '#6b7280');
  var grid = token('--tf-border', 'rgba(148,163,184,.25)');
  var brand = token('--tf-brand', '#5b4bff');

  Chart.defaults.font.family = "'Inter', system-ui, sans-serif";
  Chart.defaults.color = text;
  Chart.defaults.plugins.legend.labels.usePointStyle = true;

  function emptyState(canvas, isEmpty) {
    var box = document.querySelector('[data-chart-empty="' + canvas.id + '"]');
    if (!box) return;
    box.hidden = !isEmpty;
    canvas.hidden = isEmpty;
  }

  function lineOptions(stacked) {
    return {
      responsive: true,
      maintainAspectRatio: false,
      interaction: { mode: 'index', intersect: false },
      scales: {
        x: { grid: { display: false }, ticks: { maxRotation: 0, autoSkipPadding: 12 } },
        y: {
          beginAtZero: true,
          stacked: !!stacked,
          grid: { color: grid },
          ticks: { precision: 0 }
        }
      }
    };
  }

  function pieOptions() {
    return {
      responsive: true,
      maintainAspectRatio: false,
      cutout: '62%',
      plugins: { legend: { position: 'right' } }
    };
  }

  function drawStatusPie(canvas, data) {
    var values = data.values || [];
    var total = values.reduce(function (sum, n) { return sum + n; }, 0);
    emptyState(canvas, total === 0);
    if (total === 0) return;

    new Chart(canvas, {
      type: 'doughnut',
      data: {
        labels: data.labels || [],
        datasets: [{
          data: values,
          backgroundColor: ['#5b4bff', '#3b9cff', '#12b886', '#f59f00', '#ff5d6c', '#8b5cf6', '#0ea5e9', '#94a3b8'],
          borderWidth: 0
        }]
      },
      options: pieOptions()
    });
  }

  function drawWorkloadBar(canvas, data) {
    var values = data.values || [];
    emptyState(canvas, values.length === 0);
    if (values.length === 0) return;

    new Chart(canvas, {
      type: 'bar',
      data: {
        labels: data.labels || [],
        datasets: [{
          label: 'Open tasks',
          data: values,
          backgroundColor: brand,
          borderRadius: 6,
          maxBarThickness: 34
        }]
      },
      options: lineOptions(false)
    });
  }

  function drawTrend(canvas, data) {
    var created = data.created || [];
    var completed = data.completed || [];
    emptyState(canvas, created.length === 0 && completed.length === 0);
    if (created.length === 0 && completed.length === 0) return;

    new Chart(canvas, {
      type: 'line',
      data: {
        labels: data.labels || [],
        datasets: [
          {
            label: 'Created',
            data: created,
            borderColor: '#3b9cff',
            backgroundColor: 'rgba(59,156,255,.12)',
            fill: true,
            tension: .35,
            pointRadius: 0,
            borderWidth: 2
          },
          {
            label: 'Completed',
            data: completed,
            borderColor: '#12b886',
            backgroundColor: 'rgba(18,184,134,.12)',
            fill: true,
            tension: .35,
            pointRadius: 0,
            borderWidth: 2
          }
        ]
      },
      options: lineOptions(false)
    });
  }

  function drawBurndown(canvas, data) {
    var actual = data.actual || [];
    var hasActual = actual.some(function (v) { return v !== null && v !== undefined; });
    emptyState(canvas, (data.labels || []).length === 0);
    if ((data.labels || []).length === 0) return;

    new Chart(canvas, {
      type: 'line',
      data: {
        labels: data.labels || [],
        datasets: [
          {
            label: 'Ideal',
            data: data.ideal || [],
            borderColor: '#94a3b8',
            borderDash: [6, 4],
            pointRadius: 0,
            borderWidth: 2,
            fill: false
          },
          {
            label: 'Remaining',
            data: actual,
            borderColor: brand,
            backgroundColor: 'rgba(91,75,255,.12)',
            fill: true,
            tension: .3,
            pointRadius: hasActual ? 2 : 0,
            spanGaps: false,
            borderWidth: 2
          }
        ]
      },
      options: lineOptions(false)
    });
  }

  function drawVelocity(canvas, data) {
    var completed = data.completed || [];
    emptyState(canvas, completed.length === 0);
    if (completed.length === 0) return;

    new Chart(canvas, {
      type: 'bar',
      data: {
        labels: data.labels || [],
        datasets: [
          {
            label: 'Completed hours',
            data: completed,
            backgroundColor: '#12b886',
            borderRadius: 6,
            maxBarThickness: 34
          },
          {
            label: 'Planned hours',
            data: data.planned || [],
            backgroundColor: 'rgba(148,163,184,.45)',
            borderRadius: 6,
            maxBarThickness: 34
          }
        ]
      },
      options: lineOptions(false)
    });
  }

  var renderers = {
    statusPie: drawStatusPie,
    workloadBar: drawWorkloadBar,
    trend: drawTrend,
    burndown: drawBurndown,
    velocity: drawVelocity
  };

  document.querySelectorAll('canvas[data-chart]').forEach(function (canvas) {
    var kind = canvas.getAttribute('data-chart');
    var endpoint = canvas.getAttribute('data-endpoint');
    var render = renderers[kind];
    if (!render || !endpoint) return;

    fetch(endpoint, { headers: { 'X-Requested-With': 'fetch' }, credentials: 'same-origin' })
      .then(function (response) {
        if (!response.ok) throw new Error('Chart data failed with ' + response.status);
        return response.json();
      })
      .then(function (data) { render(canvas, data); })
      .catch(function () {
        // A failed series leaves the empty state in place instead of a broken canvas
        emptyState(canvas, true);
      });
  });
})();
