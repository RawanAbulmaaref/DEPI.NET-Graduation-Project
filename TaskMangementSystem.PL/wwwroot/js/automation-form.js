// Automation rule form: show only the fields the chosen trigger / action needs
(function () {
  var trigger = document.getElementById('triggerType');
  var action = document.getElementById('actionType');
  if (!trigger || !action) return;

  var leadBox = document.getElementById('leadBox');
  var userBox = document.getElementById('userBox');
  var webhookBox = document.getElementById('webhookBox');

  function sync() {
    leadBox.hidden = trigger.value !== 'TaskDueSoon';
    userBox.hidden = action.value !== 'AssignUser';
    webhookBox.hidden = action.value !== 'CallWebhook';
  }

  trigger.addEventListener('change', sync);
  action.addEventListener('change', sync);
  sync();
})();
