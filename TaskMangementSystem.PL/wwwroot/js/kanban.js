// TaskFlow Kanban board: drag and drop with Dragula, saved through POST /Board/Move
(function () {
  var board = document.getElementById('board');
  if (!board || typeof dragula === 'undefined') return;

  var canMove = board.dataset.canMove === 'true';
  if (!canMove) { board.classList.add('board-readonly'); return; }

  var moveUrl = board.dataset.moveUrl;
  var tokenInput = document.querySelector('#board-token input[name="__RequestVerificationToken"]');
  var token = tokenInput ? tokenInput.value : '';
  var containers = Array.prototype.slice.call(board.querySelectorAll('.board-col-body'));
  var origin = null; // where the card was before the drag, used to undo a failed move

  var drake = dragula(containers, {
    // links and buttons inside a card must still work
    moves: function (el, source, handle) { return !handle.closest('a, button, form'); },
    // do not let a card be dropped in a column that is full (the server checks again)
    accepts: function (el, target, source) {
      if (target === source) return true;
      var limit = parseInt(target.dataset.wipLimit || '0', 10);
      return !(limit > 0 && target.querySelectorAll('.task-card:not(.gu-transit)').length >= limit);
    }
  });

  drake.on('drag', function (el, source) {
    origin = { source: source, next: el.nextElementSibling };
  });
  drake.on('over', function (el, container) { container.classList.add('drag-over'); });
  drake.on('out', function (el, container) { container.classList.remove('drag-over'); });

  drake.on('drop', function (el, target, source, sibling) {
    var position = Array.prototype.indexOf.call(target.querySelectorAll('.task-card'), el);
    var body = new URLSearchParams();
    body.set('taskId', el.dataset.taskId);
    body.set('columnId', target.dataset.columnId);
    body.set('position', position);
    body.set('__RequestVerificationToken', token);

    fetch(moveUrl, {
      method: 'POST',
      headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'X-Requested-With': 'XMLHttpRequest' },
      body: body.toString(),
      credentials: 'same-origin'
    })
      .then(function (r) {
        if (r.status === 403) throw new Error('You are not allowed to move tasks.');
        if (!r.ok) throw new Error('The task could not be moved.');
        return r.json();
      })
      .then(function (data) {
        if (!data.success) throw new Error(data.error || 'The task could not be moved.');
        refreshCounts();
      })
      .catch(function (err) {
        // put the card back where it was and tell the user why
        if (origin) origin.source.insertBefore(el, origin.next);
        refreshCounts();
        toast(err.message);
      });
  });

  function refreshCounts() {
    containers.forEach(function (c) {
      var n = c.querySelectorAll('.task-card').length;
      var badge = document.querySelector('[data-count-for="' + c.dataset.columnId + '"]');
      if (!badge) return;
      var limit = parseInt(c.dataset.wipLimit || '0', 10);
      badge.textContent = limit > 0 ? n + '/' + limit : n;
      badge.classList.toggle('at-limit', limit > 0 && n >= limit);
    });
  }

  function toast(message) {
    var t = document.createElement('div');
    t.className = 'board-toast';
    t.setAttribute('role', 'alert');
    t.textContent = message;
    document.body.appendChild(t);
    setTimeout(function () { t.remove(); }, 4000);
  }
})();
