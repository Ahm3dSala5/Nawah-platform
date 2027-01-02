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

const CARD = 'ds-card';
const INPUT = 'ds-input';
const BTN = 'ds-btn ds-btn-primary';
const BTN2 = 'ds-btn ds-btn-secondary';
const DANGER = 'ds-btn ds-btn-danger';
const MUTED = 'ds-muted';

const ic = (name, cls = '') => `<svg class="ic ${cls}" aria-hidden="true"><use href="#i-${name}"/></svg>`;
const card = (inner, extra = '') => `<div class="${CARD} ${extra}">${inner}</div>`;
// An empty state says what is missing and, when there is something to do about it, offers it.
const emptyState = (icon, title, text = '', action = '') =>
  `<div class="${CARD} ds-empty">${ic(icon)}<b>${esc(title)}</b>${text ? `<p>${esc(text)}</p>` : ''}${action}</div>`;
const empty = text => emptyState('info', text);
const uploadAction = () => `<button type="button" class="${BTN} mt-2" onclick="navigate('upload')">${ic('upload')}${L('Upload a lecture', 'ارفع محاضرة')}</button>`;
const heading = (title, sub = '', actions = '') =>
  `<div class="ds-page-head"><div><h2>${esc(title)}</h2>${sub ? `<p class="${MUTED} mt-1">${esc(sub)}</p>` : ''}</div>${actions}</div>`;
const section = (icon, title, aside = '') => `<div class="ds-section-head"><h3>${ic(icon)}${esc(title)}</h3>${aside}</div>`;
const badge = (text, tone = '', icon = '') => `<span class="ds-badge ${tone}">${icon ? ic(icon) : ''}${esc(text)}</span>`;
const skeleton = () => `<div class="ds-loading" role="status"><span class="sr-only">${L('Loading', 'جاري التحميل')}</span><div class="ds-skeleton"></div><div class="ds-skeleton"></div><div class="ds-skeleton"></div></div>`;
const options = (items, selected, label = i => i.name) => items.map(i =>
  `<option value="${esc(i.id)}" ${i.id === selected ? 'selected' : ''}>${esc(label(i))}</option>`).join('');
const localName = i => state.lang === 'ar' ? i.nameAr : i.nameEn;
const localDate = (d = new Date()) => new Date(d - d.getTimezoneOffset() * 60000).toISOString().slice(0, 10);
const niceDate = value => new Date(value).toLocaleDateString(state.lang === 'ar' ? 'ar-EG' : 'en-GB', { day: 'numeric', month: 'short', year: 'numeric' });
const niceSize = bytes => bytes >= 2 ** 20 ? `${(bytes / 2 ** 20).toFixed(1)} MB` : `${Math.max(1, Math.round(bytes / 1024))} KB`;

// Lays out generated text as headings, lists and short paragraphs. Everything is escaped first.
function formatText(text) {
  const inline = line => esc(line).replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>').replace(/`([^`]+)`/g, '<code>$1</code>');
  const out = [];
  let list = null;
  const closeList = () => { if (list) out.push(`</${list}>`); list = null; };
  for (const raw of String(text ?? '').split('\n')) {
    const line = raw.trim();
    const bullet = line.match(/^(?:[-*•])\s+(.*)/), numbered = line.match(/^\d+[.)]\s+(.*)/), title = line.match(/^#{1,4}\s+(.*)/);
    if (!line) { closeList(); continue; }
    if (bullet || numbered) {
      const kind = bullet ? 'ul' : 'ol';
      if (list !== kind) { closeList(); out.push(`<${kind} dir="auto">`); list = kind; }
      out.push(`<li>${inline((bullet || numbered)[1])}</li>`);
      continue;
    }
    closeList();
    if (title) { out.push(`<h4 dir="auto">${inline(title[1])}</h4>`); continue; }
    // A very long block is broken every few sentences so it stays readable.
    const parts = line.length > 420 ? line.match(/[^.!?؟]+(?:[.!?؟]+(?=\s|$)|[.!?؟]*)/g) || [line] : [line];
    let paragraph = '';
    parts.forEach((part, i) => {
      paragraph += part;
      if (paragraph.length > 260 || i === parts.length - 1) { out.push(`<p dir="auto">${inline(paragraph.trim())}</p>`); paragraph = ''; }
    });
  }
  closeList();
  return out.join('');
}

// One dialog for every confirmation and short question. Resolves to null when dismissed.
function ask({ title, body = '', confirmText, danger = false, input = null }) {
  const dialog = document.createElement('dialog');
  dialog.className = 'ds-dialog';
  dialog.innerHTML = `<form method="dialog"><h2>${esc(title)}</h2>${body ? `<p class="${MUTED} mt-2">${esc(body)}</p>` : ''}
    ${input ? `<label class="ds-field mt-3">${esc(input.label)}<input class="${INPUT}" type="${input.type || 'text'}" required maxlength="${input.maxlength || 500}" autocomplete="${input.autocomplete || 'off'}" dir="auto"></label>` : ''}
    <div class="ds-actions"><button class="${BTN2}" value="cancel" formnovalidate>${L('Cancel', 'إلغاء')}</button>
    <button class="${danger ? DANGER : BTN}" value="ok">${esc(confirmText || L('Confirm', 'تأكيد'))}</button></div></form>`;
  // The first button must not be the default: Enter in the field confirms.
  dialog.querySelector('input')?.addEventListener('keydown', e => {
    if (e.key === 'Enter') { e.preventDefault(); if (e.target.value.trim()) dialog.close('ok'); }
  });
  document.body.appendChild(dialog);
  dialog.addEventListener('click', e => { if (e.target === dialog) dialog.close('cancel'); });
  dialog.showModal();
  return new Promise(resolve => dialog.addEventListener('close', () => {
    resolve(dialog.returnValue !== 'ok' ? null : input ? dialog.querySelector('input').value.trim() : true);
    dialog.remove();
  }, { once: true }));
}

function showToast(msg, type = 'info') {
  const el = document.createElement('div');
  el.className = `ds-toast ${type} animate-fade`;
  el.innerHTML = `${ic({ success: 'done', error: 'alert', info: 'info' }[type])}<span>${esc(msg)}</span>`;
  $('toast-container').appendChild(el);
  setTimeout(() => el.remove(), 4500);
}

// Runs an action with its button disabled and reports failures.
async function busy(button, action) {
  if (button) { button.disabled = true; button.setAttribute('aria-busy', 'true'); }
  try { return await action(); }
  catch (e) {
    if (e.code === 'quota') { showToast(e.message, 'error'); navigate('account'); }
    else showToast(e.message, 'error');
  }
  finally { if (button) { button.disabled = false; button.removeAttribute('aria-busy'); } }
}

function applyTheme(dark, remember = false) {
  document.documentElement.classList.toggle('dark', dark);
  document.documentElement.classList.toggle('light', !dark);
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
