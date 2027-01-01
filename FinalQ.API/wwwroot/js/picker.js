// Searchable drop-down lists for choosing a university, then one of its faculties.

// Ignores the spelling differences people skip when typing Arabic.
const fold = text => String(text).toLowerCase()
  .replace(/[\u064B-\u0652\u0640]/g, '').replace(/[أإآ]/g, 'ا').replace(/ة/g, 'ه').replace(/ى/g, 'ي');

const TYPE_NAMES = {
  Public: ['Public', 'حكومية'], Private: ['Private', 'خاصة'], National: ['National', 'أهلية'],
  Technological: ['Technological', 'تكنولوجية'], International: ['International', 'دولية']
};

function createPicker(host, placeholder, onChange) {
  host.className = 'relative';
  host.innerHTML = `<input type="text" role="combobox" aria-expanded="false" autocomplete="off" class="${INPUT}">
    <ul role="listbox" class="hidden absolute z-50 inset-x-0 mt-1 max-h-56 overflow-y-auto rounded-xl border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-900 shadow-xl text-sm"></ul>`;
  const [input, list] = host.children;
  let items = [], matches = [], selected = null, active = 0;

  const label = i => localName(i);
  const note = i => i.type ? L(...TYPE_NAMES[i.type]) : '';

  const close = () => {
    list.classList.add('hidden');
    input.setAttribute('aria-expanded', 'false');
    input.value = selected ? label(selected) : '';
  };
  const render = () => {
    list.innerHTML = matches.map((m, i) => `<li role="option" data-i="${i}" class="px-3 py-2 cursor-pointer flex justify-between gap-2 ${i === active ? 'bg-brand/10 text-brand dark:text-ai' : ''}"><span>${esc(label(m))}</span><span class="${MUTED} shrink-0">${esc(note(m))}</span></li>`).join('')
      || `<li class="px-3 py-2 ${MUTED}">${L('No results', 'مفيش نتايج')}</li>`;
    list.querySelector(`[data-i="${active}"]`)?.scrollIntoView({ block: 'nearest' });
  };
  const open = query => {
    const words = fold(query).split(/\s+/).filter(Boolean);
    matches = items.filter(i => words.every(w => fold(`${i.nameAr} ${i.nameEn} ${note(i)}`).includes(w)));
    active = 0;
    list.classList.remove('hidden');
    input.setAttribute('aria-expanded', 'true');
    render();
  };
  const choose = item => {
    selected = item;
    close();
    onChange?.(item);
  };

  input.onfocus = () => { input.select(); open(''); };
  input.onclick = () => open('');
  input.oninput = () => open(input.value);
  input.onblur = close;
  input.onkeydown = e => {
    if (list.classList.contains('hidden')) return;
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
      e.preventDefault();
      active = Math.max(0, Math.min(matches.length - 1, active + (e.key === 'ArrowDown' ? 1 : -1)));
      render();
    }
    if (e.key === 'Enter') { e.preventDefault(); if (matches[active]) choose(matches[active]); }
    if (e.key === 'Escape') close();
  };
  // Fires before blur, so the click is not lost when the list closes.
  list.onmousedown = e => {
    e.preventDefault();
    const row = e.target.closest('[data-i]');
    if (row) choose(matches[row.dataset.i]);
  };

  return {
    get id() { return selected?.id || null; },
    setItems(next, selectedId) {
      items = next;
      selected = items.find(i => i.id === selectedId) || null;
      input.disabled = !items.length;
      close();
    },
    refresh() {
      input.placeholder = placeholder();
      close();
    }
  };
}

let universityList = null;
const universities = () => universityList ??= api('universities').catch(e => { universityList = null; throw e; });

function academicPair(universityHost, facultyHost) {
  let pair, latest = 0;
  const parts = () => pair ??= [
    createPicker($(universityHost), () => L('Search for your university…', 'ابحث عن جامعتك…'), u => loadFaculties(u.id)),
    createPicker($(facultyHost), () => L('Choose your faculty…', 'اختار كليتك…'))
  ];
  const loadFaculties = async (universityId, facultyId) => {
    const [, faculty] = parts(), id = ++latest;
    faculty.setItems([]);
    if (!universityId) return;
    const items = await api(`universities/${universityId}/faculties`);
    if (id === latest) faculty.setItems(items, facultyId);
  };
  return {
    get universityId() { return parts()[0].id; },
    get facultyId() { return parts()[1].id; },
    async load(universityId, facultyId) {
      const [university] = parts();
      // Keep what the visitor already picked when they switch tabs.
      const keep = universityId === undefined;
      const wanted = keep ? university.id : universityId;
      const wantedFaculty = keep ? parts()[1].id : facultyId;
      this.refresh();
      university.setItems(await universities(), wanted);
      await loadFaculties(university.id, wantedFaculty);
    },
    clear() { parts()[0].setItems([]); parts()[1].setItems([]); universityList = null; },
    refresh() { pair?.forEach(p => p.refresh()); }
  };
}

const academic = {
  register: academicPair('reg-uni', 'reg-faculty'),
  onboarding: academicPair('onb-uni', 'onb-faculty'),
  refresh() { this.register.refresh(); this.onboarding.refresh(); }
};
