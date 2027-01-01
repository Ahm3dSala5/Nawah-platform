// Assistant, flashcards, notes, planner and study groups.
const bubble = (mine, author, text) => `<div class="flex ${mine ? 'justify-end' : ''}"><div class="max-w-[85%] rounded-2xl px-4 py-2.5 text-sm whitespace-pre-wrap ${mine ? 'bg-brand text-white' : 'bg-slate-100 dark:bg-slate-800'}" dir="auto">${author ? `<div class="text-[10px] font-bold opacity-70">${esc(author)}</div>` : ''}${esc(text)}</div></div>`;

const chatBox = () => card(`<div data-log class="h-[55vh] overflow-y-auto space-y-3"></div><form class="flex gap-2 mt-3"><input required maxlength="2000" dir="auto" class="${INPUT}" placeholder="${L('Write a message…', 'اكتب رسالة…')}"><button class="${BTN}"><i class="fa-solid fa-paper-plane"></i></button></form>`);

views.assistant = async root => {
  const lectures = await api('lectures');
  root.innerHTML = heading(t('navAssistant')) + `<select class="${INPUT}"><option value="">${L('All my lectures', 'كل محاضراتي')}</option>${options(lectures, null, l => l.title)}</select>` + chatBox();
  const select = root.querySelector('select'), log = root.querySelector('[data-log]'), form = root.querySelector('form');
  const add = m => { log.insertAdjacentHTML('beforeend', bubble(m.role.toLowerCase() === 'user', null, m.content)); log.scrollTop = log.scrollHeight; };
  const load = async () => {
    const history = await api('assistant/messages' + (select.value ? '?lectureId=' + select.value : ''));
    log.innerHTML = '';
    history.forEach(add);
  };
  select.onchange = () => busy(null, load);
  form.onsubmit = e => {
    e.preventDefault();
    const input = form.querySelector('input'), message = input.value.trim();
    if (!message) return;
    busy(form.querySelector('button'), async () => {
      const reply = await post('assistant/messages', { message, lectureId: select.value || null });
      add({ role: 'user', content: message });
      add(reply);
      input.value = '';
    });
  };
  await load();
};

views.flashcards = async root => {
  const [cards, lectures] = await Promise.all([api('flashcards?dueOnly=true'), api('lectures')]);
  root.innerHTML = heading(t('navFlashcards'), L(`${cards.length} due now`, `${cards.length} كارت للمراجعة`)) + `<div data-card></div>` +
    (lectures.length ? card(`<div class="flex gap-2 flex-wrap"><select class="${INPUT} sm:!w-64">${options(lectures, state.lectureId, l => l.title)}</select><button data-gen class="${BTN}">${L('Generate cards', 'ولّد كروت')}</button></div>`) : '') +
    card(`<form class="space-y-2"><input name="front" required maxlength="1000" placeholder="${L('Question', 'السؤال')}" class="${INPUT}" dir="auto"><input name="back" required maxlength="2000" placeholder="${L('Answer', 'الإجابة')}" class="${INPUT}" dir="auto"><button class="${BTN2}">${L('Add card', 'أضف كارت')}</button></form>`);
  const area = root.querySelector('[data-card]');
  let i = 0, flipped = false;
  const render = () => {
    const c = cards[i];
    if (!c) return area.innerHTML = empty(L('Nothing due. Well done.', 'مفيش كروت للمراجعة. برافو.'));
    area.innerHTML = `<button data-flip class="${CARD} w-full min-h-[200px] text-lg font-semibold animate-fade" dir="auto">${esc(flipped ? c.back : c.front)}</button>
      <div class="flex gap-2 justify-center mt-3 ${flipped ? '' : 'hidden'}"><button data-grade="0" class="${BTN2} text-rose-600">${L('Review again', 'راجعه تاني')}</button><button data-grade="2" class="${BTN}">${L('Got it', 'عرفته')}</button></div>`;
  };
  area.onclick = e => {
    const b = e.target.closest('button');
    if (!b) return;
    if (b.dataset.flip !== undefined) { flipped = !flipped; return render(); }
    busy(b, async () => { await post(`flashcards/${cards[i].id}/review`, { grade: Number(b.dataset.grade) }); i++; flipped = false; render(); });
  };
  const gen = root.querySelector('[data-gen]');
  if (gen) gen.onclick = () => busy(gen, async () => {
    const { jobId } = await post(`lectures/${gen.previousElementSibling.value}/flashcards?count=20`);
    await waitForJob(jobId);
    if (root.isConnected) navigate('flashcards');
  });
  const form = root.querySelector('form');
  form.onsubmit = e => {
    e.preventDefault();
    busy(form.querySelector('button'), async () => { await post('flashcards', { front: form.front.value, back: form.back.value }); navigate('flashcards'); });
  };
  render();
};

views.notes = async root => {
  const notes = await api('notes');
  root.innerHTML = heading(t('navNotes')) + card(`<form class="space-y-2"><input name="title" required maxlength="200" placeholder="${L('Title', 'العنوان')}" class="${INPUT}" dir="auto"><textarea name="body" rows="4" maxlength="20000" class="${INPUT}" dir="auto"></textarea><button class="${BTN}">${L('Save note', 'احفظ الملاحظة')}</button></form>`) +
    `<div class="grid sm:grid-cols-2 gap-3">${notes.map(n => card(`<div class="font-bold text-sm" dir="auto">${esc(n.title)}</div><p class="text-sm whitespace-pre-wrap mt-1" dir="auto">${esc(n.body)}</p><div class="flex gap-2 mt-2"><button class="${BTN2}" data-edit="${n.id}">${L('Edit', 'تعديل')}</button><button class="${BTN2} text-rose-600" data-del="${n.id}">${L('Delete', 'مسح')}</button></div>`)).join('')}</div>`;
  const form = root.querySelector('form');
  let editing = null;
  form.onsubmit = e => {
    e.preventDefault();
    busy(form.querySelector('button'), async () => {
      const body = { title: form.title.value, body: form.body.value, lectureId: editing?.lectureId, slideId: editing?.slideId, questionId: editing?.questionId };
      await (editing ? put('notes/' + editing.id, body) : post('notes', body));
      navigate('notes');
    });
  };
  root.onclick = e => {
    const b = e.target.closest('[data-edit],[data-del]');
    if (!b) return;
    if (b.dataset.edit) {
      editing = notes.find(n => n.id === b.dataset.edit);
      form.title.value = editing.title;
      form.body.value = editing.body;
      return form.scrollIntoView({ behavior: 'smooth' });
    }
    busy(b, async () => { await del('notes/' + b.dataset.del); navigate('notes'); });
  };
};

views.planner = async root => {
  const from = localDate(new Date(Date.now() - 7 * 864e5)), to = localDate(new Date(Date.now() + 60 * 864e5));
  const [tasks, lectures] = await Promise.all([api(`plan?from=${from}&to=${to}`), api('lectures')]);
  root.innerHTML = heading(t('navPlanner')) +
    card(`<form data-add class="flex flex-wrap gap-2"><input name="title" required maxlength="200" placeholder="${L('Task', 'المهمة')}" class="${INPUT} sm:!w-64"><select name="kind" class="${INPUT} !w-auto">${['Study', 'Review', 'Exam', 'Assignment'].map(k => `<option>${k}</option>`).join('')}</select><input name="date" type="date" required value="${localDate()}" class="${INPUT} !w-auto"><button class="${BTN}">${L('Add', 'أضف')}</button></form>`) +
    card(`<h3 class="font-bold mb-2">${L('Build a study plan up to the exam', 'اعمل خطة مذاكرة لحد الامتحان')}</h3><form data-gen class="space-y-2">
      <div class="max-h-40 overflow-y-auto">${lectures.map(l => `<label class="flex gap-2 text-sm"><input type="checkbox" value="${l.id}">${esc(l.title)}</label>`).join('')}</div>
      <div class="flex flex-wrap gap-2 items-center"><label class="${MUTED}">${L('Exam date', 'ميعاد الامتحان')}</label><input name="exam" type="date" required class="${INPUT} !w-auto"><button class="${BTN}">${L('Generate plan', 'اعمل الخطة')}</button></div></form>`) +
    card(tasks.map(x => `<div class="flex items-center gap-2 py-2 border-b border-slate-100 dark:border-slate-800"><input type="checkbox" data-done="${x.id}" ${x.doneAt ? 'checked' : ''}><span class="flex-1 text-sm ${x.doneAt ? 'line-through text-slate-400' : ''}" dir="auto">${esc(x.title)}</span><span class="${MUTED}">${esc(x.dueDate)}</span><button data-del="${x.id}" class="text-rose-500"><i class="fa-solid fa-trash text-xs"></i></button></div>`).join('') || `<p class="${MUTED}">${L('No tasks yet.', 'مفيش مهام لسه.')}</p>`);
  const add = root.querySelector('[data-add]'), gen = root.querySelector('[data-gen]');
  add.onsubmit = e => {
    e.preventDefault();
    busy(add.querySelector('button'), async () => { await post('plan', { title: add.title.value, kind: add.kind.value, dueDate: add.date.value }); navigate('planner'); });
  };
  gen.onsubmit = e => {
    e.preventDefault();
    const ids = [...gen.querySelectorAll('[type=checkbox]:checked')].map(x => x.value);
    if (!ids.length) return showToast(L('Pick at least one lecture.', 'اختار محاضرة على الأقل.'), 'error');
    busy(gen.querySelector('button'), async () => { await post('plan/generate', { lectureIds: ids, startDate: localDate(), examDate: gen.exam.value }); navigate('planner'); });
  };
  root.onclick = e => {
    const b = e.target.closest('[data-del]');
    if (b) busy(b, async () => { await del('plan/' + b.dataset.del); navigate('planner'); });
  };
  root.onchange = e => {
    const task = tasks.find(x => x.id === e.target.dataset.done);
    if (task) busy(e.target, async () => { await put('plan/' + task.id, { title: task.title, kind: task.kind, dueDate: task.dueDate, lectureId: task.lectureId, done: e.target.checked }); navigate('planner'); });
  };
};

views.groups = async root => {
  const groups = await api('groups');
  root.innerHTML = heading(t('navGroups')) + card(`<div class="grid sm:grid-cols-2 gap-3">
      <form data-create class="flex gap-2"><input required maxlength="100" placeholder="${L('New group name', 'اسم جروب جديد')}" class="${INPUT}"><button class="${BTN}">${L('Create', 'إنشاء')}</button></form>
      <form data-join class="flex gap-2"><input required maxlength="20" placeholder="${L('Invite code', 'كود الدعوة')}" class="${INPUT}"><button class="${BTN2}">${L('Join', 'انضم')}</button></form></div>`) +
    `<div class="flex flex-wrap gap-2">${groups.map(g => `<button class="${BTN2}" data-group="${g.id}">${esc(g.name)} · ${g.members}</button>`).join('')}</div><div data-chat></div>`;
  for (const [selector, path, key] of [['[data-create]', 'groups', 'name'], ['[data-join]', 'groups/join', 'code']]) {
    const form = root.querySelector(selector);
    form.onsubmit = e => {
      e.preventDefault();
      busy(form.querySelector('button'), async () => { await post(path, { [key]: form.querySelector('input').value.trim() }); navigate('groups'); });
    };
  }
  root.querySelectorAll('[data-group]').forEach(b => b.onclick = () => busy(b, async () => {
    const group = groups.find(g => g.id === b.dataset.group), area = root.querySelector('[data-chat]');
    area.innerHTML = `<p class="${MUTED} mb-2">${L('Invite code', 'كود الدعوة')}: <b class="select-all">${esc(group.inviteCode)}</b></p>` + chatBox();
    const log = area.querySelector('[data-log]'), form = area.querySelector('form');
    const load = async () => {
      const messages = await api(`groups/${group.id}/messages`);
      if (!log.isConnected) return;
      log.innerHTML = messages.map(m => bubble(m.mine, m.mine ? null : m.author, m.text)).join('');
      log.scrollTop = log.scrollHeight;
    };
    form.onsubmit = e => {
      e.preventDefault();
      const input = form.querySelector('input');
      busy(form.querySelector('button'), async () => { await post(`groups/${group.id}/messages`, { text: input.value }); input.value = ''; await load(); });
    };
    clearInterval(state.timer);
    state.timer = setInterval(() => load().catch(() => {}), 5000);
    await load();
  }));
};
