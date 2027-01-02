// Landing gate: login, registration, email codes, reset links, Google and onboarding.
const RETURNING_KEY = 'finalq.returning';
const PENDING_KEY = 'finalq.pending'; // address waiting for its code, kept across a reload
const returningEmail = () => localStorage.getItem(RETURNING_KEY);
let resetToken = null, authMode = 'login', opener = null;
let pendingEmail = '', pendingRemember = true, resendTimer = null;

const AUTH_HEADINGS = {
  login: ['Welcome back', 'أهلاً بيك تاني', 'Log in to continue studying.', 'سجّل دخولك وكمّل مذاكرة.'],
  register: ['Create your account', 'اعمل حسابك', 'It takes two short steps.', 'خطوتين وخلاص.'],
  otp: ['Check your email', 'بص على إيميلك', 'One last step to confirm the address is yours.', 'خطوة أخيرة علشان نتأكد إن الإيميل بتاعك.'],
  forgot: ['Forgot your password?', 'نسيت كلمة المرور؟', '1. Enter your email. 2. Open the link we send you. 3. Choose a new password.', '١. اكتب إيميلك. ٢. افتح اللينك اللي هنبعتهولك. ٣. اختار كلمة مرور جديدة.'],
  reset: ['Set a new password', 'كلمة مرور جديدة', 'Use at least 8 characters.', 'على الأقل 8 حروف.'],
  onboarding: ['Tell us what you study', 'قولنا بتدرس إيه', 'You can skip this and change it later.', 'تقدر تتخطاها وتغيرها بعدين.']
};

function openAuthOverlay(mode = 'login') {
  if (session.read() && mode !== 'onboarding') return enterApp();
  // Someone who already has an account on this device lands on sign in.
  if (mode === 'register' && returningEmail() !== null) {
    showAuth('login');
    return authMessage(L('You already have an account. Log in to continue.',
      'عندك حساب بالفعل. سجّل دخولك عشان تكمل.'), 'info',
      { text: L('Create another account', 'إنشاء حساب آخر'), run: () => switchAuthMode('register') });
  }
  showAuth(mode);
}

function showAuth(mode) {
  if ($('auth-overlay').classList.contains('hidden')) opener = document.activeElement;
  $('auth-overlay').classList.remove('hidden');
  $('landing-page').inert = true;
  switchAuthMode(mode);
}

function authHeading() {
  const [title, titleAr, sub, subAr] = AUTH_HEADINGS[authMode];
  $('auth-title').textContent = L(title, titleAr);
  $('auth-sub').textContent = L(sub, subAr);
  // Editing the profile from inside the app returns to the app, not to the landing page.
  document.querySelector('.auth-top [data-i18n="backHome"]').textContent = $('app-shell').classList.contains('hidden') ? t('backHome') : L('Back', 'رجوع');
}

function switchAuthMode(mode) {
  authMode = mode;
  ['login', 'register', 'otp', 'forgot', 'reset', 'onboarding'].forEach(m => $('form-' + m).classList.toggle('hidden', m !== mode));
  const tabbed = mode === 'login' || mode === 'register';
  $('auth-tabs').classList.toggle('hidden', !tabbed);
  for (const tab of ['login', 'register']) $('tab-' + tab).setAttribute('aria-selected', String(tab === mode));
  $('google-block').classList.toggle('hidden', !tabbed || !state.config?.googleClientId);
  authHeading();
  authMessage('');
  clearFieldErrors();
  if (mode === 'register') {
    registerStep(1);
    academic.register.load().catch(e => authMessage(e.message));
  }
  if (mode === 'login' && !$('login-email').value) $('login-email').value = returningEmail() || '';
  $('form-' + mode).querySelector('input:not([type="checkbox"])')?.focus({ preventScroll: true });
}

function authMessage(text, type = 'error', action) {
  const box = $('auth-message');
  box.className = `msg msg-${type}${text ? '' : ' hidden'}`;
  box.textContent = text;
  if (action) {
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'link';
    button.style.marginInlineStart = '8px';
    button.textContent = action.text;
    button.onclick = action.run;
    box.appendChild(button);
  }
}

function fieldError(id, text) {
  $(id).setAttribute('aria-invalid', String(!!text));
  $(id + '-error').textContent = text;
  return !text;
}

function clearFieldErrors() {
  document.querySelectorAll('#auth-overlay .field-error').forEach(el => el.textContent = '');
  document.querySelectorAll('#auth-overlay [aria-invalid]').forEach(el => el.removeAttribute('aria-invalid'));
}

function inputProblem(input) {
  if (!input.value.trim()) return L('This field is required.', 'الحقل ده مطلوب.');
  if (input.type === 'email' && !/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(input.value.trim()))
    return L('Enter a valid email address.', 'اكتب إيميل صحيح.');
  if (input.minLength > 0 && input.value.length < input.minLength)
    return L(`Use at least ${input.minLength} characters.`, `على الأقل ${input.minLength} حروف.`);
  return '';
}

// Shows a message under every wrong field and moves to the first one.
function validate(ids) {
  const bad = ids.filter(id => !fieldError(id, inputProblem($(id))));
  if (bad.length) $(bad[0]).focus();
  return !bad.length;
}

async function submitting(event, action) {
  event.preventDefault();
  const button = event.submitter || event.target.querySelector('[type=submit]');
  if (button?.disabled) return;
  if (button) { button.disabled = true; button.setAttribute('aria-busy', 'true'); }
  authMessage('');
  try { await action(); }
  catch (e) { authMessage(e.message); }
  finally { if (button) { button.disabled = false; button.removeAttribute('aria-busy'); } }
}

function submitLogin(event) {
  event.preventDefault();
  if (!validate(['login-email', 'login-pass'])) return;
  return submitting(event, async () => {
    const email = $('login-email').value.trim(), remember = $('login-remember').checked;
    try {
      const auth = await post('auth/login', { email, password: $('login-pass').value, deviceName: navigator.platform || 'web' });
      await signedIn(auth, email, remember);
    } catch (e) {
      if (e.code !== 'email_not_confirmed') throw e;
      // The password was right but the address was never confirmed, so send a code now.
      await post('auth/resend-verification', { email });
      showOtp(email, remember);
    }
  });
}

function registerStep(step) {
  $('reg-step1').classList.toggle('hidden', step !== 1);
  $('reg-step2').classList.toggle('hidden', step !== 2);
  $('prog-2').classList.toggle('on', step === 2);
}

function passwordStrength() {
  const value = $('reg-pass').value;
  const score = !value ? 0 : value.length < 8 ? 1 : 1 + [value.length >= 12,
    /[a-z]/.test(value) && /[A-Z]/.test(value) || /\d/.test(value) && /\D/.test(value), /[^\w\s]/.test(value)].filter(Boolean).length;
  $('reg-meter').dataset.score = score;
  $('reg-strength').textContent = ['', L('Too weak', 'ضعيفة جداً'), L('Fair', 'مقبولة'), L('Good', 'كويسة'), L('Strong', 'قوية')][score];
}

const passwordsMatch = () => fieldError('reg-pass2', $('reg-pass').value === $('reg-pass2').value ? ''
  : L('The two passwords do not match.', 'كلمتا المرور غير متطابقتين.'));

function submitRegister(event) {
  event.preventDefault();
  if ($('reg-step2').classList.contains('hidden')) {
    if (validate(['reg-name', 'reg-email', 'reg-pass', 'reg-pass2']) && passwordsMatch()) {
      authMessage('');
      // Focus stays off the university list, which would open over the buttons.
      registerStep(2);
      document.activeElement?.blur();
    }
    return;
  }
  const { universityId, facultyId } = academic.register;
  $('reg-step2-error').textContent = universityId && facultyId ? ''
    : L('Choose your university and faculty from the lists.', 'اختار الجامعة والكلية من القوائم.');
  if (!universityId || !facultyId) return;
  return submitting(event, async () => {
    const email = $('reg-email').value.trim();
    try {
      await post('auth/register', { fullName: $('reg-name').value.trim(), email, password: $('reg-pass').value, universityId, facultyId });
    } catch (e) {
      if (e.status !== 409) throw e;
      showAuth('login');
      $('login-email').value = email;
      return authMessage(L('This email already has an account. Log in instead.', 'الإيميل ده عليه حساب بالفعل. سجّل دخولك.'), 'info');
    }
    $('form-register').reset();
    passwordStrength();
    academic.register.clear();
    showOtp(email, true);
  });
}

function showOtp(email, remember, sent = true) {
  pendingEmail = email;
  pendingRemember = remember;
  sessionStorage.setItem(PENDING_KEY, email);
  $('otp-email').textContent = email;
  $('otp-code').value = '';
  showAuth('otp');
  countdown(sent ? 60 : 0);
}

function countdown(seconds) {
  clearInterval(resendTimer);
  const button = $('otp-resend');
  const tick = () => {
    button.disabled = seconds > 0;
    button.textContent = seconds > 0 ? L(`Resend code in ${seconds}s`, `ابعت كود تاني بعد ${seconds} ث`) : L('Resend code', 'ابعت كود تاني');
    if (seconds-- <= 0) clearInterval(resendTimer);
  };
  resendTimer = setInterval(tick, 1000);
  tick();
}

// Accepts Arabic digits and pasted text, and submits once six digits are in.
function otpInput(input) {
  input.value = input.value.replace(/[\u0660-\u0669]/g, d => d.charCodeAt(0) - 0x660)
    .replace(/[\u06F0-\u06F9]/g, d => d.charCodeAt(0) - 0x6F0).replace(/\D/g, '').slice(0, 6);
  fieldError('otp-code', '');
  if (input.value.length === 6) $('form-otp').requestSubmit();
}

function submitOtp(event) {
  event.preventDefault();
  if (!/^\d{6}$/.test($('otp-code').value))
    return fieldError('otp-code', L('Enter the 6-digit code.', 'اكتب الكود المكوّن من 6 أرقام.'));
  return submitting(event, async () => {
    const auth = await post('auth/verify-email', { email: pendingEmail, code: $('otp-code').value, deviceName: navigator.platform || 'web' });
    sessionStorage.removeItem(PENDING_KEY);
    clearInterval(resendTimer);
    await signedIn(auth, pendingEmail, pendingRemember);
  });
}

async function resendCode() {
  $('otp-resend').disabled = true;
  try {
    await post('auth/resend-verification', { email: pendingEmail });
    countdown(60);
    authMessage(L('We sent a new code.', 'بعتنالك كود جديد.'), 'success');
  } catch (e) { countdown(0); authMessage(e.message); }
}

function leaveOtp() {
  sessionStorage.removeItem(PENDING_KEY);
  clearInterval(resendTimer);
  switchAuthMode('register');
}

const submitForgot = event => {
  event.preventDefault();
  if (!validate(['forgot-email'])) return;
  return submitting(event, async () => {
    await post('auth/forgot-password', { email: $('forgot-email').value.trim() });
    authMessage(L('If the email is registered, a reset link is on its way.', 'لو الإيميل مسجّل هيوصلك لينك تغيير كلمة المرور.'), 'success');
  });
};

const submitReset = event => {
  event.preventDefault();
  if (!validate(['reset-pass'])) return;
  return submitting(event, async () => {
    await post('auth/reset-password', { token: resetToken, newPassword: $('reset-pass').value });
    session.clear();
    showAuth('login');
    authMessage(L('Password changed. Log in with the new one.', 'كلمة المرور اتغيرت. سجّل دخولك بالجديدة.'), 'success');
  });
};

async function signedIn(auth, email, remember) {
  session.save(auth, remember);
  localStorage.setItem(RETURNING_KEY, email || '');
  sessionStorage.removeItem(PENDING_KEY);
  $('form-login').reset();
  await enterApp();
}

// Password reset links arrive as #reset=TOKEN.
function handleEmailLink() {
  const [, token] = location.hash.match(/^#reset=([\w-]+)$/) || [];
  if (!token) return false;
  history.replaceState(null, '', location.pathname);
  resetToken = token;
  showAuth('reset');
  return true;
}

function resumeOtp() {
  const email = sessionStorage.getItem(PENDING_KEY);
  if (email) showOtp(email, true, false);
}

// Google accounts are already verified by Google, so they never see a code.
function setupGoogle() {
  const clientId = state.config?.googleClientId;
  if (!clientId) return;
  const script = document.createElement('script');
  script.src = 'https://accounts.google.com/gsi/client';
  script.onload = () => {
    google.accounts.id.initialize({
      client_id: clientId,
      callback: async ({ credential }) => {
        authMessage('');
        try { await signedIn(await post('auth/google', { idToken: credential, deviceName: navigator.platform || 'web' }), '', true); }
        catch (e) { authMessage(e.message); }
      }
    });
    renderGoogle();
  };
  document.head.appendChild(script);
  if (authMode === 'login' || authMode === 'register') $('google-block').classList.remove('hidden');
}

function renderGoogle() {
  if (!window.google?.accounts) return;
  $('google-button').replaceChildren();
  google.accounts.id.renderButton($('google-button'), {
    theme: document.documentElement.classList.contains('dark') ? 'filled_black' : 'outline',
    size: 'large', text: 'continue_with', locale: state.lang, width: Math.min(400, window.innerWidth - 40)
  });
}

async function openOnboarding() {
  showAuth('onboarding');
  const p = state.profile;
  $('onb-year').value = p.academicYear || '';
  $('onb-program').value = p.program || '';
  $('onb-lang').value = p.explanationLanguage || 'mixed';
  try { await academic.onboarding.load(p.universityId, p.facultyId); }
  catch (e) { authMessage(e.message); }
}

const submitOnboarding = event => submitting(event, async () => {
  state.profile = await patch('me/profile', {
    universityId: academic.onboarding.universityId,
    facultyId: academic.onboarding.facultyId,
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

function closeAuthOverlay() {
  $('auth-overlay').classList.add('hidden');
  $('landing-page').inert = false;
  opener?.focus?.();
}
const backToLanding = () => session.read() ? skipOnboarding() : closeAuthOverlay();
function togglePass(id, button) {
  const input = $(id), show = input.type === 'password';
  input.type = show ? 'text' : 'password';
  button.setAttribute('aria-pressed', String(show));
}

$('reg-pass').addEventListener('input', passwordStrength);
$('reg-pass2').addEventListener('input', () => $('reg-pass2').value.length >= $('reg-pass').value.length && passwordsMatch());
