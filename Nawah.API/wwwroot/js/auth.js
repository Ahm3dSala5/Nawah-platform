// Landing gate: login, registration, email links, Google and onboarding.
const RETURNING_KEY = 'nawah.returning';
const returningEmail = () => localStorage.getItem(RETURNING_KEY);
let resetToken = null;

function openAuthOverlay(mode = 'login') {
  if (session.read() && mode !== 'onboarding') return enterApp();
  // Someone who already has an account on this device lands on sign in.
  if (mode === 'register' && returningEmail() !== null) {
    showAuth('login');
    return authMessage(L('You already have an account. Sign in to continue.',
      'عندك حساب بالفعل. سجّل دخولك عشان تكمل.'), 'info',
      { text: L('Create another account', 'إنشاء حساب آخر'), run: () => switchAuthMode('register') });
  }
  showAuth(mode);
}

function showAuth(mode) {
  $('auth-overlay').classList.remove('hidden');
  switchAuthMode(mode);
}

function switchAuthMode(mode) {
  ['login', 'register', 'forgot', 'reset', 'onboarding'].forEach(m => $('form-' + m).classList.toggle('hidden', m !== mode));
  $('auth-tabs').classList.toggle('hidden', mode !== 'login' && mode !== 'register');
  for (const tab of ['login', 'register'])
    $('tab-' + tab).className = 'flex-1 py-2 rounded-lg transition ' +
      (tab === mode ? 'bg-white dark:bg-slate-900 shadow-sm text-brand dark:text-ai' : 'text-slate-600 dark:text-slate-400');
  $('google-button').classList.toggle('hidden', !state.config?.googleClientId || (mode !== 'login' && mode !== 'register'));
  $('resend-btn').classList.add('hidden');
  authMessage('');
  if (mode === 'login' && !$('login-email').value) $('login-email').value = returningEmail() || '';
}

function authMessage(text, type = 'error', action) {
  const box = $('auth-message');
  const colors = {
    error: 'bg-rose-50 text-rose-700 dark:bg-rose-950/40 dark:text-rose-300',
    info: 'bg-indigo-50 text-brand dark:bg-indigo-950/40 dark:text-ai',
    success: 'bg-emerald-50 text-emerald-700 dark:bg-emerald-950/40 dark:text-emerald-300'
  };
  box.className = `mb-4 p-3 rounded-xl text-xs font-semibold ${colors[type]} ${text ? '' : 'hidden'}`;
  box.textContent = text;
  if (action) {
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'ms-2 underline';
    button.textContent = action.text;
    button.onclick = action.run;
    box.appendChild(button);
  }
}

async function submitting(event, action) {
  event.preventDefault();
  const button = event.target.querySelector('[type=submit]');
  button.disabled = true;
  authMessage('');
  try { await action(); }
  catch (e) { authMessage(e.message); }
  finally { button.disabled = false; }
}

function submitLogin(event) {
  return submitting(event, async () => {
    const email = $('login-email').value.trim();
    try {
      const auth = await post('auth/login', { email, password: $('login-pass').value, deviceName: navigator.platform || 'web' });
      await signedIn(auth, email, $('login-remember').checked);
    } catch (e) {
      if (e.code === 'email_not_confirmed') {
        $('resend-btn').textContent = L('Resend the confirmation email', 'ابعت رسالة التأكيد تاني');
        $('resend-btn').classList.remove('hidden');
      }
      throw e;
    }
  });
}

function submitRegister(event) {
  return submitting(event, async () => {
    const email = $('reg-email').value.trim();
    if ($('reg-pass').value !== $('reg-pass2').value)
      throw new Error(L('The two passwords do not match.', 'كلمتا المرور غير متطابقتين.'));
    try {
      await post('auth/register', { fullName: $('reg-name').value.trim(), email, password: $('reg-pass').value });
    } catch (e) {
      if (e.status !== 409) throw e;
      showAuth('login');
      $('login-email').value = email;
      return authMessage(L('This email already has an account. Sign in instead.', 'الإيميل ده عليه حساب بالفعل. سجّل دخولك.'), 'info');
    }
    localStorage.setItem(RETURNING_KEY, email);
    event.target.reset();
    showAuth('login');
    $('login-email').value = email;
    authMessage(L('Account created. Open the link we emailed you, then sign in.',
      'الحساب اتعمل. افتح اللينك اللي بعتناه على إيميلك وبعدين سجّل دخولك.'), 'success');
  });
}

async function resendVerification() {
  try {
    await post('auth/resend-verification', { email: $('login-email').value.trim() });
    authMessage(L('Confirmation email sent.', 'رسالة التأكيد اتبعتت.'), 'success');
  } catch (e) { authMessage(e.message); }
}

const submitForgot = event => submitting(event, async () => {
  await post('auth/forgot-password', { email: $('forgot-email').value.trim() });
  authMessage(L('If the email is registered, a reset link is on its way.', 'لو الإيميل مسجّل هيوصلك لينك تغيير كلمة المرور.'), 'success');
});

const submitReset = event => submitting(event, async () => {
  await post('auth/reset-password', { token: resetToken, newPassword: $('reset-pass').value });
  session.clear();
  showAuth('login');
  authMessage(L('Password changed. Sign in with the new one.', 'كلمة المرور اتغيرت. سجّل دخولك بالجديدة.'), 'success');
});

async function signedIn(auth, email, remember) {
  session.save(auth, remember);
  localStorage.setItem(RETURNING_KEY, email || '');
  $('form-login').reset();
  await enterApp();
}

// Links inside emails arrive as #verify=TOKEN or #reset=TOKEN.
async function handleEmailLink() {
  const [, kind, token] = location.hash.match(/^#(verify|reset)=([\w-]+)$/) || [];
  if (!kind) return false;
  history.replaceState(null, '', location.pathname);
  if (kind === 'reset') { resetToken = token; showAuth('reset'); return true; }
  showAuth('login');
  try {
    await post('auth/verify-email', { token });
    authMessage(L('Email confirmed. You can sign in now.', 'الإيميل اتأكد. تقدر تسجّل دخولك.'), 'success');
  } catch (e) { authMessage(e.message); }
  return true;
}

function setupGoogle() {
  const clientId = state.config?.googleClientId;
  if (!clientId) return;
  const script = document.createElement('script');
  script.src = 'https://accounts.google.com/gsi/client';
  script.onload = () => {
    google.accounts.id.initialize({
      client_id: clientId,
      callback: async ({ credential }) => {
        try { await signedIn(await post('auth/google', { idToken: credential, deviceName: 'web' }), '', true); }
        catch (e) { authMessage(e.message); }
      }
    });
    google.accounts.id.renderButton($('google-button'), { theme: 'outline', size: 'large', text: 'continue_with' });
  };
  document.head.appendChild(script);
}

async function openOnboarding() {
  showAuth('onboarding');
  const p = state.profile;
  $('onb-year').value = p.academicYear || '';
  $('onb-program').value = p.program || '';
  $('onb-lang').value = p.explanationLanguage || 'mixed';
  try {
    const countries = await api('countries');
    $('onb-country').innerHTML = options(countries, p.countryId, localName);
    await loadUniversities();
  } catch (e) { authMessage(e.message); }
}

async function loadUniversities() {
  const country = $('onb-country').value;
  const list = country ? await api(`countries/${country}/universities`) : [];
  $('onb-uni').innerHTML = `<option value="">—</option>` + options(list, state.profile.universityId, localName);
  await loadFaculties();
}

async function loadFaculties() {
  const university = $('onb-uni').value;
  const list = university ? await api(`universities/${university}/faculties`) : [];
  $('onb-faculty').innerHTML = `<option value="">—</option>` + options(list, state.profile.facultyId, localName);
}

const submitOnboarding = event => submitting(event, async () => {
  state.profile = await patch('me/profile', {
    countryId: $('onb-country').value || null,
    universityId: $('onb-uni').value || null,
    facultyId: $('onb-faculty').value || null,
    academicYear: Number($('onb-year').value) || null,
    program: $('onb-program').value.trim(),
    explanationLanguage: $('onb-lang').value,
    uiLanguage: state.lang,
    completeOnboarding: true
  });
  closeAuthOverlay();
});

async function skipOnboarding() {
  try { state.profile = await patch('me/profile', { completeOnboarding: true }); } catch (e) { showToast(e.message, 'error'); }
  closeAuthOverlay();
}

const closeAuthOverlay = () => $('auth-overlay').classList.add('hidden');
const backToLanding = () => session.read() ? skipOnboarding() : closeAuthOverlay();
const togglePass = id => { const i = $(id); i.type = i.type === 'password' ? 'text' : 'password'; };
