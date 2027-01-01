// Shared state, translation, theme and small HTML builders.
const state = {
  lang: localStorage.getItem('finalq.lang') || 'en',
  view: 'dashboard', me: null, profile: null, config: null,
  lectureId: null, renderId: 0
};

const $ = id => document.getElementById(id);
const t = key => i18n[state.lang][key] || key;
const L = (en, ar) => state.lang === 'ar' ? ar : en;
const esc = v => String(v ?? '').replace(/[&<>"']/g,
  c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

const CARD = 'bg-white dark:bg-slate-900 border border-slate-200 dark:border-slate-800 rounded-2xl p-5';
const INPUT = 'w-full px-3.5 py-2.5 rounded-xl border border-slate-200 dark:border-slate-700 bg-slate-50 dark:bg-slate-800 text-sm outline-none focus:ring-2 focus:ring-brand/30';
const BTN = 'px-4 py-2 rounded-xl bg-brand hover:bg-brand-hover text-white text-sm font-semibold transition disabled:opacity-50';
const BTN2 = 'px-3 py-2 rounded-xl border border-slate-200 dark:border-slate-700 hover:border-brand text-xs font-semibold transition disabled:opacity-50';
const MUTED = 'text-xs text-slate-500 dark:text-slate-400';

const card = (inner, extra = '') => `<div class="${CARD} ${extra}">${inner}</div>`;
const empty = text => `<div class="${CARD} text-center text-sm text-slate-500">${esc(text)}</div>`;
const heading = (title, sub = '') => `<div><h2 class="text-xl font-extrabold tracking-tight">${esc(title)}</h2>${sub ? `<p class="${MUTED} mt-1">${esc(sub)}</p>` : ''}</div>`;
const options = (items, selected, label = i => i.name) => items.map(i =>
  `<option value="${esc(i.id)}" ${i.id === selected ? 'selected' : ''}>${esc(label(i))}</option>`).join('');
const localName = i => state.lang === 'ar' ? i.nameAr : i.nameEn;
const localDate = (d = new Date()) => new Date(d - d.getTimezoneOffset() * 60000).toISOString().slice(0, 10);

function showToast(msg, type = 'info') {
  const color = { success: 'bg-emerald-600', error: 'bg-rose-600', info: 'bg-slate-800' }[type];
  const el = document.createElement('div');
  el.className = `${color} text-white text-xs font-semibold px-4 py-3 rounded-xl shadow-lg animate-fade`;
  el.textContent = msg;
  $('toast-container').appendChild(el);
  setTimeout(() => el.remove(), 4500);
}

// Runs an action with its button disabled and reports failures.
async function busy(button, action) {
  if (button) button.disabled = true;
  try { return await action(); }
  catch (e) {
    if (e.code === 'quota') { showToast(e.message, 'error'); navigate('account'); }
    else showToast(e.message, 'error');
  }
  finally { if (button) button.disabled = false; }
}

function applyTheme(dark, remember = false) {
  document.documentElement.classList.toggle('dark', dark);
  document.documentElement.classList.toggle('light', !dark);
  document.querySelectorAll('.theme-icon-sync, #theme-icon').forEach(i => {
    i.classList.toggle('fa-sun', dark);
    i.classList.toggle('fa-moon', !dark);
  });
  // Only an explicit choice is saved, so the site keeps following the device until then.
  if (remember) localStorage.setItem('finalq.theme', dark ? 'dark' : 'light');
}
function toggleTheme() {
  applyTheme(!document.documentElement.classList.contains('dark'), true);
  renderGoogle();
}

function applyLanguage() {
  document.documentElement.lang = state.lang;
  document.documentElement.dir = state.lang === 'ar' ? 'rtl' : 'ltr';
  const label = state.lang === 'en' ? 'العربية' : 'English';
  document.querySelectorAll('.lang-label-sync, #lang-label').forEach(el => el.textContent = label);
  document.querySelectorAll('[data-i18n]').forEach(el => {
    const text = i18n[state.lang][el.dataset.i18n];
    if (text) el.textContent = text;
  });
  for (const [attr, target] of [['data-i18n-html', 'innerHTML'], ['data-i18n-aria', 'aria-label'], ['data-i18n-ph', 'placeholder']])
    document.querySelectorAll(`[${attr}]`).forEach(el => {
      const text = i18n[state.lang][el.getAttribute(attr)];
      if (!text) return;
      if (target === 'innerHTML') el.innerHTML = text; else el.setAttribute(target, text);
    });
  document.title = L('FinalQ — Understand your lectures and practise for exams', 'FinalQ — افهم محاضراتك واتدرب على الامتحان');
  applyPricing();
  academic.refresh();
  landing.refresh();
  authHeading();
  renderGoogle();
}
function toggleLanguage() {
  state.lang = state.lang === 'en' ? 'ar' : 'en';
  localStorage.setItem('finalq.lang', state.lang);
  applyLanguage();
  if (!$('app-shell').classList.contains('hidden')) navigate(state.view);
}

// Landing page numbers come from the server so they never drift from the enforced limits.
function applyPricing() {
  const c = state.config;
  if (!c) return;
  const gb = b => b >= 2 ** 30 ? `${+(b / 2 ** 30).toFixed(1)} GB` : `${Math.round(b / 2 ** 20)} MB`;
  document.querySelectorAll('[data-price]').forEach(el => el.textContent = c.priceEgp);
  document.querySelectorAll('[data-lim]').forEach(el => {
    const [plan, key] = el.dataset.lim.split('.');
    el.textContent = key === 'storageBytes' ? gb(c[plan][key]) : c[plan][key];
  });
}
