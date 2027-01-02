// Assistant, flashcards, notes, planner and study groups.
const bubble = (mine, author, text) => `<div class="bubble ${mine ? 'mine' : ''}">${author ? `<small>${esc(author)}</small>` : ''}<div class="prose-ai">${formatText(text)}</div></div>`;

const chatBox = () => card(`<div data-log class="chat-log" role="log" aria-live="polite"></div>
  <form class="flex gap-2 mt-3 items-end"><textarea required rows="1" maxlength="2000" dir="auto" class="${INPUT} resize-none max-h-40" aria-label="${L('Message', 'الرسالة')}" placeholder="${L('Write a message…', 'اكتب رسالة…')}"></textarea>
  <button class="${BTN} ds-btn-icon" aria-label="${L('Send', 'ابعت')}">${ic('send', 'flip')}</button></form>
  <p class="${MUTED} mt-1.5">${L('Enter sends, Shift+Enter adds a line.', 'Enter للإرسال، وShift+Enter لسطر جديد.')}</p>`);

// Enter sends; the box grows with the message.
function wireComposer(form) {
  const input = form.querySelector('textarea');
  input.onkeydown = e => { if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) { e.preventDefault(); form.requestSubmit(); } };
  input.oninput = () => { input.style.height = 'auto'; input.style.height = input.scrollHeight + 2 + 'px'; };
  return input;
}
const toBottom = log => log.scrollTop = log.scrollHeight;

views.assistant = async root => {
  const lectures = await api('lectures');
  root.innerHTML = heading(t('navAssistant'), L('Ask about your own lectures.', 'اسأل عن محاضراتك إنت.')) +
    `<label class="ds-field">${L('Answer from', 'يجاوب من')}<select class="${INPUT}"><option value="">${L('All my lectures', 'كل محاضراتي')}</option>${options(lectures, null, l => l.title)}</select></label>` + chatBox();
  const select = root.querySelector('select'), log = root.querySelector('[data-log]'), form = root.querySelector('form');
  const input = wireComposer(form);
  const add = m => { log.insertAdjacentHTML('beforeend', bubble(m.role.toLowerCase() === 'user', null, m.content)); return log.lastElementChild; };
  const intro = () => emptyState('bot', L('Start a conversation', 'ابدأ محادثة'), L('Ask for an explanation, a summary or an example from your lectures.', 'اطلب شرح أو ملخص أو مثال من محاضراتك.'));
  const load = async () => {
    const history = await api('assistant/messages' + (select.value ? '?lectureId=' + select.value : ''));
    log.innerHTML = history.length ? '' : intro();
    history.forEach(add);
    setTimeout(() => toBottom(log));
  };
  select.onchange = () => busy(null, load);
  form.onsubmit = e => {
    e.preventDefault();
    const message = input.value.trim(), button = form.querySelector('button');
    if (!message || button.disabled) return;
    busy(button, async () => {
      log.querySelector('.ds-empty')?.remove();
      log.querySelector('[data-failed]')?.remove();
      const mine = add({ role: 'user', content: message });
      log.insertAdjacentHTML('beforeend', `<div class="bubble typing" role="status"><span class="sr-only">${L('The assistant is writing', 'المساعد بيكتب')}</span><i></i><i></i><i></i></div>`);
      const waiting = log.lastElementChild;
      input.value = '';
      input.style.height = 'auto';
      toBottom(log);
      try {
        add(await post('assistant/messages', { message, lectureId: select.value || null }));
        toBottom(log);
      } catch (error) {
        // The message goes back into the box so it can be sent again.
        mine.remove();
        input.value = message;
        log.insertAdjacentHTML('beforeend', `<div class="bubble failed" data-failed>${ic('alert')} ${L('The message was not sent.', 'الرسالة ما اتبعتتش.')}</div>`);
        toBottom(log);
        throw error;
      } finally {
        waiting.remove();
      }
    });
  };
  await load();
};

views.flashcards = async root => {
  const [cards, lectures] = await Promise.all([api('flashcards?dueOnly=true'), api('lectures')]);
  root.innerHTML = heading(t('navFlashcards'), L(`${cards.length} due now`, `${cards.length} كارت للمراجعة`)) + `<div data-card class="max-w-2xl mx-auto w-full"></div>
    <div class="grid lg:grid-cols-2 gap-4 items-start">` +
    (lectures.length ? card(section('sparkles', L('Generate from a lecture', 'ولّد من محاضرة')) + `<div class="flex gap-2 flex-wrap"><select aria-label="${L('Lecture', 'المحاضرة')}" class="${INPUT} sm:!w-64">${options(lectures, state.lectureId, l => l.title)}</select><button type="button" data-gen class="${BTN}">${L('Generate cards', 'ولّد كروت')}</button></div>`) : '') +
    card(section('plus', L('Add your own card', 'ضيف كارت بنفسك')) + `<form class="space-y-3"><label class="ds-field">${L('Question', 'السؤال')}<input name="front" required maxlength="1000" class="${INPUT}" dir="auto"></label><label class="ds-field">${L('Answer', 'الإجابة')}<input name="back" required maxlength="2000" class="${INPUT}" dir="auto"></label><button class="${BTN2}">${L('Add card', 'أضف كارت')}</button></form>`) + '</div>';
  const area = root.querySelector('[data-card]');
  let i = 0, flipped = false;
  const render = () => {
    const c = cards[i];
    if (!c) return area.innerHTML = emptyState('layers', cards.length ? L('Session complete', 'خلصت المراجعة') : L('Nothing due', 'مفيش كروت للمراجعة'),
      cards.length ? L(`You reviewed ${cards.length} cards.`, `راجعت ${cards.length} كارت.`) : L('Generate or add cards below.', 'ولّد أو ضيف كروت من تحت.'));
    area.innerHTML = `<div class="flex justify-between ${MUTED} mb-2"><span>${L(`Card ${i + 1} of ${cards.length}`, `كارت ${i + 1} من ${cards.length}`)}</span><span>${L('Tap the card to flip it', 'دوس على الكارت علشان تقلبه')}</span></div>
      <div class="ds-bar mb-3"><i style="width:${i / cards.length * 100}%"></i></div>
      <div class="perspective"><button type="button" data-flip class="flashcard">
        <span class="front">${badge(L('Question', 'السؤال'), 'plain')}<span dir="auto">${esc(c.front)}</span></span>
        <span class="back" aria-hidden="true">${badge(L('Answer', 'الإجابة'))}<span dir="auto">${esc(c.back)}</span></span></button></div>
      <div data-grades class="flex gap-2 justify-center mt-3 hidden"><button type="button" data-grade="0" class="${DANGER} flex-1 max-w-48">${ic('x')}${L('Review again', 'راجعه تاني')}</button><button type="button" data-grade="2" class="${BTN} flex-1 max-w-48">${ic('check')}${L('Got it', 'عرفته')}</button></div>`;
  };
  area.onclick = e => {
    const b = e.target.closest('button');
    if (!b) return;
    if (b.dataset.flip !== undefined) {
      // Turning the card in place keeps the animation and the keyboard focus.
      flipped = !flipped;
      b.classList.toggle('flipped', flipped);
      b.querySelector('.front').setAttribute('aria-hidden', String(flipped));
      b.querySelector('.back').setAttribute('aria-hidden', String(!flipped));
      area.querySelector('[data-grades]').classList.toggle('hidden', !flipped);
      return;
    }
    busy(b, async () => { await post(`flashcards/${cards[i].id}/review`, { grade: Number(b.dataset.grade) }); i++; flipped = false; render(); });
  };
  const gen = root.querySelector('[data-gen]');
  if (gen) gen.onclick = () => busy(gen, async () => {
    const { jobId } = await post(`lectures/${gen.previousElementSibling.value}/flashcards?count=20`);
    await waitForJob(jobId);
    showToast(L('Cards are ready.', 'الكروت جاهزة.'), 'success');
    if (root.isConnected) navigate('flashcards');
  });
  const form = root.querySelector('form');
  form.onsubmit = e => {
    e.preventDefault();
    busy(form.querySelector('button'), async () => {
      await post('flashcards', { front: form.front.value, back: form.back.value });
      showToast(L('Card added.', 'الكارت اتضاف.'), 'success');
      navigate('flashcards');
    });
  };
  render();
};

views.notes = async root => {
  const [notes, lectures] = await Promise.all([api('notes'), api('lectures')]);
  const lectureOf = n => lectures.find(l => l.id === n.lectureId);
  root.innerHTML = heading(t('navNotes'), L(`${notes.length} notes`, `${notes.length} ملاحظة`)) +
    card(`<form class="space-y-3"><div data-form-title>${section('note', L('New note', 'ملاحظة جديدة'))}</div>
      <label class="ds-field">${L('Title', 'العنوان')}<input name="title" required maxlength="200" class="${INPUT}" dir="auto"></label>
      <label class="ds-field">${L('Note', 'الملاحظة')}<textarea name="body" rows="4" maxlength="20000" class="${INPUT}" dir="auto"></textarea></label>
      <div class="flex gap-2"><button class="${BTN}">${ic('check')}${L('Save note', 'احفظ الملاحظة')}</button><button type="button" data-cancel class="${BTN2} hidden">${L('Cancel edit', 'إلغاء التعديل')}</button></div></form>`) +
    (notes.length ? `<div class="ds-grid">${notes.map(n => card(`<div class="flex flex-col h-full"><b dir="auto">${esc(n.title)}</b><div class="prose-ai mt-1 flex-1 max-h-56 overflow-y-auto">${formatText(n.body)}</div>
      <div class="${MUTED} mt-2">${niceDate(n.updatedAt || n.createdAt)}</div>
      <div class="flex flex-wrap gap-2 mt-2">${lectureOf(n) ? `<button type="button" class="${BTN2}" data-lecture="${n.lectureId}">${ic('book-open-text')}${L('Open lecture', 'افتح المحاضرة')}</button>` : ''}
      <button type="button" class="${BTN2}" data-edit="${n.id}">${L('Edit', 'تعديل')}</button><button type="button" class="${DANGER}" data-del="${n.id}">${L('Delete', 'مسح')}</button></div></div>`)).join('')}</div>`
      : emptyState('note', L('No notes yet', 'لسه مفيش ملاحظات'), L('Write your first note above.', 'اكتب أول ملاحظة من فوق.')));
  const form = root.querySelector('form'), cancel = form.querySelector('[data-cancel]');
  let editing = null;
  const edit = note => {
    editing = note;
    form.title.value = note?.title || '';
    form.body.value = note?.body || '';
    cancel.classList.toggle('hidden', !note);
    form.querySelector('[data-form-title]').innerHTML = section('note', note ? L('Edit note', 'تعديل الملاحظة') : L('New note', 'ملاحظة جديدة'));
  };
  cancel.onclick = () => edit(null);
  form.onsubmit = e => {
    e.preventDefault();
    busy(form.querySelector('button'), async () => {
      const body = { title: form.title.value, body: form.body.value, lectureId: editing?.lectureId, slideId: editing?.slideId, questionId: editing?.questionId };
      await (editing ? put('notes/' + editing.id, body) : post('notes', body));
      showToast(L('Note saved.', 'الملاحظة اتحفظت.'), 'success');
      navigate('notes');
    });
  };
  root.onclick = async e => {
    const b = e.target.closest('[data-edit],[data-del],[data-lecture]');
    if (!b) return;
    if (b.dataset.lecture) return openStudio(b.dataset.lecture);
    if (b.dataset.edit) {
      edit(notes.find(n => n.id === b.dataset.edit));
      form.scrollIntoView({ behavior: 'smooth', block: 'center' });
      return form.title.focus({ preventScroll: true });
    }
    if (!await ask({ title: L('Delete this note?', 'تمسح الملاحظة؟'), confirmText: L('Delete', 'امسح'), danger: true })) return;
    busy(b, async () => { await del('notes/' + b.dataset.del); showToast(L('Note deleted.', 'الملاحظة اتمسحت.'), 'success'); navigate('notes'); });
  };
};

const kindName = kind => ({ Study: L('Study', 'مذاكرة'), Review: L('Review', 'مراجعة'), Exam: L('Exam', 'امتحان'), Assignment: L('Assignment', 'تكليف') }[kind] || kind);

views.planner = async root => {
  const from = localDate(new Date(Date.now() - 7 * 864e5)), to = localDate(new Date(Date.now() + 60 * 864e5));
  const [tasks, lectures] = await Promise.all([api(`plan?from=${from}&to=${to}`), api('lectures')]);
  const today = localDate(), done = tasks.filter(x => x.doneAt).length;
  const stateOf = x => x.doneAt ? ['ok', 'done', L('Done', 'خلص')] : x.dueDate < today ? ['bad', 'alert', L('Overdue', 'متأخر')]
    : x.dueDate === today ? ['warn', 'clock', L('Today', 'النهارده')] : ['plain', 'calendar', L('Upcoming', 'جاي')];
  const days = Object.entries(tasks.reduce((all, x) => ((all[x.dueDate] ??= []).push(x), all), {})).sort(([a], [b]) => a.localeCompare(b));
  const row = x => {
    const [tone, icon, label] = stateOf(x);
    return `<div class="ds-row"><label class="ds-check flex-1 min-w-0"><input type="checkbox" data-done="${x.id}" ${x.doneAt ? 'checked' : ''}><span class="min-w-0 ${x.doneAt ? 'line-through' : ''}" dir="auto">${esc(x.title)}</span></label>
      <span class="hidden sm:inline">${badge(kindName(x.kind), '')}</span>${badge(label, tone, icon)}<button type="button" data-del="${x.id}" class="ds-btn ds-btn-ghost ds-btn-icon" aria-label="${L('Delete task', 'امسح المهمة')}">${ic('trash')}</button></div>`;
  };
  root.innerHTML = heading(t('navPlanner'), L('The last week and the next two months.', 'آخر أسبوع والشهرين الجايين.')) +
    (tasks.length ? card(`<div class="flex justify-between text-sm font-bold mb-2"><span>${L('Progress', 'التقدم')}</span><span>${L(`${done} of ${tasks.length} done`, `خلص ${done} من ${tasks.length}`)}</span></div>${meter(done / tasks.length * 100)}`) : '') +
    `<div class="grid lg:grid-cols-5 gap-4 items-start">
      <div class="lg:col-span-3 space-y-3">${days.map(([day, list]) => card(section('calendar', niceDate(day + 'T12:00:00')) + list.map(row).join(''))).join('') ||
        emptyState('calendar', L('No tasks yet', 'مفيش مهام لسه'), L('Add a task or generate a plan up to your exam.', 'ضيف مهمة أو اعمل خطة لحد الامتحان.'))}</div>
      <div class="lg:col-span-2 space-y-4">` +
    card(section('plus', L('Add a task', 'ضيف مهمة')) + `<form data-add class="space-y-3"><label class="ds-field">${L('Task', 'المهمة')}<input name="title" required maxlength="200" class="${INPUT}" dir="auto"></label>
      <div class="grid grid-cols-1 xl:grid-cols-2 gap-2"><label class="ds-field">${L('Type', 'النوع')}<select name="kind" class="${INPUT}">${['Study', 'Review', 'Exam', 'Assignment'].map(k => `<option value="${k}">${kindName(k)}</option>`).join('')}</select></label>
      <label class="ds-field">${L('Date', 'التاريخ')}<input name="date" type="date" required value="${today}" class="${INPUT}"></label></div><button class="${BTN}">${L('Add', 'أضف')}</button></form>`) +
    card(section('sparkles', L('Plan up to the exam', 'خطة لحد الامتحان')) + `<form data-gen class="space-y-3">
      <div class="max-h-40 overflow-y-auto">${lectures.map(l => `<label class="ds-check"><input type="checkbox" value="${l.id}"><span class="truncate" dir="auto">${esc(l.title)}</span></label>`).join('') || `<p class="${MUTED}">${L('Upload a lecture first.', 'ارفع محاضرة الأول.')}</p>`}</div>
      <label class="ds-field">${L('Exam date', 'ميعاد الامتحان')}<input name="exam" type="date" required min="${today}" class="${INPUT}"></label><button class="${BTN2}">${L('Generate plan', 'اعمل الخطة')}</button></form>`) + '</div></div>';
  const add = root.querySelector('[data-add]'), gen = root.querySelector('[data-gen]');
  add.onsubmit = e => {
    e.preventDefault();
    busy(add.querySelector('button'), async () => { await post('plan', { title: add.title.value, kind: add.kind.value, dueDate: add.date.value }); navigate('planner'); });
  };
  gen.onsubmit = e => {
    e.preventDefault();
    const ids = [...gen.querySelectorAll('[type=checkbox]:checked')].map(x => x.value);
    if (!ids.length) return showToast(L('Pick at least one lecture.', 'اختار محاضرة على الأقل.'), 'error');
    busy(gen.querySelector('button'), async () => { await post('plan/generate', { lectureIds: ids, startDate: today, examDate: gen.exam.value }); navigate('planner'); });
  };
  root.onclick = async e => {
    const b = e.target.closest('[data-del]');
    if (!b || !await ask({ title: L('Delete this task?', 'تمسح المهمة؟'), confirmText: L('Delete', 'امسح'), danger: true })) return;
    busy(b, async () => { await del('plan/' + b.dataset.del); navigate('planner'); });
  };
  root.onchange = e => {
    const task = tasks.find(x => x.id === e.target.dataset.done);
    if (task) busy(e.target, async () => { await put('plan/' + task.id, { title: task.title, kind: task.kind, dueDate: task.dueDate, lectureId: task.lectureId, done: e.target.checked }); navigate('planner'); });
  };
};

views.groups = async root => {
  const groups = await api('groups');
  root.innerHTML = heading(t('navGroups'), L('Study together with an invite code.', 'ذاكروا سوا بكود دعوة.')) + card(`<div class="grid sm:grid-cols-2 gap-3">
      <form data-create class="flex gap-2 items-end"><label class="ds-field flex-1">${L('New group', 'جروب جديد')}<input required maxlength="100" class="${INPUT}" dir="auto"></label><button class="${BTN}">${L('Create', 'إنشاء')}</button></form>
      <form data-join class="flex gap-2 items-end"><label class="ds-field flex-1">${L('Invite code', 'كود الدعوة')}<input required maxlength="20" class="${INPUT}" dir="ltr"></label><button class="${BTN2}">${L('Join', 'انضم')}</button></form></div>`) +
    (groups.length ? `<div class="ds-tabs" role="tablist">${groups.map(g => `<button type="button" role="tab" class="ds-tab" aria-selected="false" data-group="${g.id}">${ic('users')} ${esc(g.name)} · ${g.members}</button>`).join('')}</div>` : '') +
    `<div data-chat class="space-y-3">${groups.length ? emptyState('message', L('Choose a group', 'اختار جروب'), L('Pick one above to open its chat.', 'اختار من فوق علشان تفتح المحادثة.'))
      : emptyState('users', L('No groups yet', 'لسه مفيش جروبات'), L('Create one or join with a code.', 'اعمل واحد أو انضم بكود.'))}</div>`;
  for (const [selector, path, key] of [['[data-create]', 'groups', 'name'], ['[data-join]', 'groups/join', 'code']]) {
    const form = root.querySelector(selector);
    form.onsubmit = e => {
      e.preventDefault();
      busy(form.querySelector('button'), async () => { await post(path, { [key]: form.querySelector('input').value.trim() }); navigate('groups'); });
    };
  }
  root.querySelectorAll('[data-group]').forEach(b => b.onclick = () => busy(b, async () => {
    const group = groups.find(g => g.id === b.dataset.group), area = root.querySelector('[data-chat]');
    root.querySelectorAll('[data-group]').forEach(x => x.setAttribute('aria-selected', String(x === b)));
    area.innerHTML = `<div class="flex flex-wrap items-center gap-2"><span class="${MUTED}">${L('Invite code', 'كود الدعوة')}:</span> <b class="select-all" dir="ltr">${esc(group.inviteCode)}</b>
      <button type="button" data-copy class="${BTN2}">${ic('copy')}${L('Copy', 'انسخ')}</button></div>` + chatBox();
    area.querySelector('[data-copy]').onclick = () => navigator.clipboard?.writeText(group.inviteCode)
      .then(() => showToast(L('Code copied.', 'الكود اتنسخ.'), 'success'), () => {});
    const log = area.querySelector('[data-log]'), form = area.querySelector('form'), input = wireComposer(form);
    let shown = '';
    const load = async () => {
      const messages = await api(`groups/${group.id}/messages`);
      if (!log.isConnected) return;
      const html = messages.map(m => bubble(m.mine, m.mine ? null : m.author, m.text)).join('') || `<p class="${MUTED}">${L('No messages yet.', 'لسه مفيش رسايل.')}</p>`;
      if (html === shown) return;
      // Stay where the reader is, unless they were already at the newest message.
      const atEnd = !shown || log.scrollHeight - log.scrollTop - log.clientHeight < 60;
      log.innerHTML = shown = html;
      if (atEnd) toBottom(log);
    };
    form.onsubmit = e => {
      e.preventDefault();
      if (!input.value.trim()) return;
      busy(form.querySelector('button'), async () => { await post(`groups/${group.id}/messages`, { text: input.value }); input.value = ''; await load(); toBottom(log); });
    };
    clearInterval(state.timer);
    state.timer = setInterval(() => load().catch(() => {}), 5000);
    await load();
  }));
};
