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
  navigate('dashboard');
  if (!state.profile.onboardingCompletedAt) await openOnboarding();
}

async function navigate(view) {
  if (!views[view]) view = 'dashboard';
  clearInterval(state.timer);
  state.view = view;
  const id = ++state.renderId;
  $('page-title').textContent = t(TITLES[view]);
  document.querySelectorAll('.nav-btn').forEach(b => {
    const active = b.dataset.nav === view;
    ['bg-brand/10', 'text-brand', 'dark:text-ai'].forEach(c => b.classList.toggle(c, active));
    b.classList.toggle('text-slate-600', !active);
    b.classList.toggle('dark:text-slate-300', !active);
  });
  toggleSidebar(false);
  const main = $('main-content');
  main.innerHTML = `<div class="text-center py-16 text-brand"><i class="fa-solid fa-circle-notch fa-spin text-2xl"></i></div>`;
  // Each view renders into its own element, so a slow one can never overwrite a newer page.
  const root = document.createElement('div');
  root.className = 'space-y-5 animate-fade';
  try { await views[view](root); }
  catch (e) { root.innerHTML = empty(e.message); }
  if (id === state.renderId) main.replaceChildren(root);
}

function toggleSidebar(open) {
  $('sidebar').classList.toggle('-translate-x-full', !open);
  $('sidebar').classList.toggle('rtl:translate-x-full', !open);
  $('sidebar-backdrop').classList.toggle('hidden', !open);
}

async function signOut() {
  session.clear();
  location.assign(location.pathname);
}

function sessionExpired() {
  $('app-shell').classList.add('hidden');
  $('landing-page').classList.remove('hidden');
  showAuth('login');
  authMessage(L('Your session ended. Sign in again.', 'الجلسة انتهت. سجّل دخولك تاني.'), 'info');
}

async function boot() {
  const dark = localStorage.getItem('finalq.theme');
  applyTheme(dark ? dark === 'dark' : matchMedia('(prefers-color-scheme: dark)').matches);
  applyLanguage();
  try { state.config = await api('config'); applyPricing(); setupGoogle(); } catch { /* static numbers stay */ }
  if (!await handleEmailLink() && session.read()) await enterApp();
}
