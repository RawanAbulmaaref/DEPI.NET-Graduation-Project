// Customize dashboard: move a widget up or down. The order of the hidden "widgetTypes"
// inputs in the list is the order that gets saved.
(function () {
  var list = document.getElementById('widgetList');
  if (!list) return;

  list.addEventListener('click', function (e) {
    var btn = e.target.closest('.move-up, .move-down');
    if (!btn) return;

    var row = btn.closest('.widget-row');
    if (btn.classList.contains('move-up') && row.previousElementSibling) {
      list.insertBefore(row, row.previousElementSibling);
    } else if (btn.classList.contains('move-down') && row.nextElementSibling) {
      list.insertBefore(row.nextElementSibling, row);
    }
    btn.focus();
  });
})();
