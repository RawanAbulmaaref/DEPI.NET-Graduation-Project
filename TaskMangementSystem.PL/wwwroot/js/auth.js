// TaskFlow auth pages: password eye, strength meter and quick client-side checks.
// Valid forms are posted to the MVC controller; the server validates again.
const $ = (s, r = document) => r.querySelector(s);
const setErr = (input, msg) => { const e = input.closest('.field').querySelector('.err'); e.textContent = msg || ''; input.classList.toggle('bad', !!msg); input.classList.remove('input-validation-error'); return !msg; };

document.querySelectorAll('[data-toggle-password]').forEach(b => b.addEventListener('click', () => {
  const i = document.getElementById(b.dataset.togglePassword), show = i.type === 'password';
  i.type = show ? 'text' : 'password';
  b.querySelector('i').className = 'bi bi-eye' + (show ? '-slash' : '');
  b.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
}));

const meter = $('#strength'), pw = $('#Password');
if (meter && pw) pw.addEventListener('input', () => {
  const v = pw.value;
  meter.dataset.s = v ? Math.max(1, [v.length >= 8, /[A-Z]/.test(v) && /[a-z]/.test(v), /\d/.test(v), /[^A-Za-z0-9]/.test(v)].filter(Boolean).length) : 0;
});

const form = $('form[data-auth]');
if (form) {
  const btn = form.querySelector('.btn-main'), label = btn.textContent;

  // typing clears the error message under that field (including server-side ones)
  form.querySelectorAll('input').forEach(i => i.addEventListener('input', () => setErr(i, '')));

  form.addEventListener('submit', e => {
    const f = id => document.getElementById(id);
    let ok = true;
    if (f('FullName')) ok = setErr(f('FullName'), f('FullName').value.trim() ? '' : 'Please enter your full name.') && ok;
    const em = f('Email'), emOk = /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(em.value.trim());
    ok = setErr(em, !em.value.trim() ? 'Email address is required.' : emOk ? '' : 'Please enter a valid email address.') && ok;
    if (f('Password')) ok = setErr(f('Password'), f('Password').value.length >= 8 ? '' : 'Use at least 8 characters.') && ok;
    if (f('ConfirmPassword')) ok = setErr(f('ConfirmPassword'), f('ConfirmPassword').value === f('Password').value ? '' : 'Passwords do not match.') && ok;

    if (!ok) { e.preventDefault(); return; }

    // valid: let the browser post the form to the controller
    btn.disabled = true;
    btn.textContent = 'Please wait...';
  });

  // coming back with the Back button should not leave the button disabled
  window.addEventListener('pageshow', () => { btn.disabled = false; btn.textContent = label; });
}
