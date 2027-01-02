// Application shell: start-up, navigation and sign out.
const views = {};
const TITLES = {
  dashboard: 'navDashboard', upload: 'uploadLecture', studio: 'navStudio', practice: 'navPractice',
  revision: 'navRevision', library: 'navLibrary', assistant: 'navAssistant', flashcards: 'navFlashcards',
  notes: 'navNotes', planner: 'navPlanner', analytics: 'navAnalytics', groups: 'navGroups', account: 'account'
};

async function enterApp() {
  try {
    [state.me, state.profile] = await Promise.all([api('me'), api('me/profile')]);
  } catch (e) {
    if (session.read()) showToast(e.message, 'error');
    return;
  }
  closeAuthOverlay();
  $('landing-page').classList.add('hidden');
  $('app-shell').classList.remove('hidden');
  $('user-name').textContent = state.me.fullName;
  $('user-initials').textContent = state.me.fullName.split(/\s+/).slice(0, 2).map(w => w[0]).join('').toUpperCase();
  $('sidebar-uni').textContent = state.profile.program || state.me.email;
  // Where a landing button wanted to go; kept in storage so it survives the trip to the inbox.
  navigate(sessionStorage.getItem('finalq.next') || 'dashboard');
  sessionStorage.removeItem('finalq.next');
  if (!state.profile.onboardingCompletedAt) await openOnboarding();
}

async function navigate(view) {
  if (!views[view]) view = 'dashboard';
  clearInterval(state.timer);
  document.onkeydown = null;
  state.view = view;
  const id = ++state.renderId;
  $('page-title').textContent = t(TITLES[view]);
  document.querySelectorAll('[data-nav]').forEach(b => {
    if (b.dataset.nav === view) b.setAttribute('aria-current', 'page');
    else b.removeAttribute('aria-current');
  });
  toggleSidebar(false);
  toggleAccountMenu(false);
  document.querySelectorAll('dialog').forEach(d => d.close('cancel'));
  const main = $('main-content');
  main.innerHTML = skeleton();
  window.scrollTo(0, 0);
  // Each view renders into its own element, so a slow one can never overwrite a newer page.
  const root = document.createElement('div');
  root.className = 'space-y-4 animate-fade';
  try { await views[view](root); }
  catch (e) {
    root.innerHTML = emptyState('alert', L('This page could not be loaded', 'الصفحة دي ما اتحملتش'), e.message,
      `<button type="button" class="${BTN} mt-2" onclick="navigate('${view}')">${L('Try again', 'حاول تاني')}</button>`);
  }
  if (id === state.renderId) main.replaceChildren(root);
}

function toggleSidebar(open) {
  $('sidebar').classList.toggle('open', open);
  $('sidebar-backdrop').classList.toggle('hidden', !open);
  $('open-sidebar').setAttribute('aria-expanded', String(open));
}

function toggleAccountMenu(open = $('account-menu').classList.contains('hidden')) {
  $('account-menu').classList.toggle('hidden', !open);
  $('account-button').setAttribute('aria-expanded', String(open));
}
document.addEventListener('click', e => { if (!e.target.closest('.menu')) toggleAccountMenu(false); });
document.addEventListener('keydown', e => {
  if (e.key !== 'Escape' || $('app-shell').classList.contains('hidden')) return;
  toggleSidebar(false);
  toggleAccountMenu(false);
});

async function signOut() {
  session.clear();
  location.assign(location.pathname);
}

function sessionExpired() {
  $('app-shell').classList.add('hidden');
  $('landing-page').classList.remove('hidden');
  document.documentElement.classList.remove('restoring');
  showAuth('login');
  authMessage(L('Your session ended. Sign in again.', 'الجلسة انتهت. سجّل دخولك تاني.'), 'info');
}

async function boot() {
  const theme = localStorage.getItem('finalq.theme');
  applyTheme(theme ? theme === 'dark' : matchMedia('(prefers-color-scheme: dark)').matches);
  applyLanguage();
  landing.init();
  try { state.config = await api('config'); applyPricing(); setupGoogle(); } catch { /* static numbers stay */ }
  try {
    if (!handleEmailLink()) {
      if (session.read()) await enterApp();
      else resumeOtp();
    }
  } finally {
    document.documentElement.classList.remove('restoring');
  }
}
