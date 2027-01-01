// Practice on one lecture, or a timed exam across several lectures or a whole year of slides.
views.practice = async root => {
  const [lectures, exams] = await Promise.all([api('lectures'), api('exams')]);
  if (!lectures.length) { root.innerHTML = empty(L('Upload a lecture first.', 'ارفع محاضرة الأول.')); return; }
  root.innerHTML = heading(t('navPractice')) +
    card(`<h3 class="font-bold mb-3">${L('Practice one lecture', 'تدريب على محاضرة')}</h3><div class="flex flex-wrap gap-2"><select data-lecture class="${INPUT} sm:!w-80">${options(lectures, state.lectureId, l => l.title)}</select><button data-practice class="${BTN}">${L('Start practice', 'ابدأ التدريب')}</button></div>`) +
    card(`<h3 class="font-bold mb-3">${L('New exam', 'امتحان جديد')}</h3><form data-exam class="space-y-3">
      <input name="title" required maxlength="200" placeholder="${L('Exam title', 'اسم الامتحان')}" class="${INPUT}">
      <div class="max-h-48 overflow-y-auto grid sm:grid-cols-2 gap-1">${lectures.map(l => `<label class="text-sm flex gap-2"><input type="checkbox" name="lecture" value="${l.id}"><span class="truncate">${esc(l.title)}</span></label>`).join('')}</div>
      <p class="${MUTED}">${L('Select none to cover everything you uploaded.', 'لو ماخترتش حاجة الامتحان هيبقى على كل اللي رفعته.')}</p>
      <div class="grid grid-cols-3 gap-2">
        <label class="${MUTED}">${L('Questions', 'عدد الأسئلة')}<input type="number" name="count" min="1" max="100" value="20" class="${INPUT}"></label>
        <label class="${MUTED}">${L('Minutes', 'الدقايق')}<input type="number" name="minutes" min="1" max="300" value="30" class="${INPUT}"></label>
        <label class="${MUTED}">${L('Difficulty', 'الصعوبة')}<select name="difficulty" class="${INPUT}">${['Mixed', 'Easy', 'Medium', 'Hard'].map(x => `<option>${x}</option>`).join('')}</select></label>
      </div><button class="${BTN}">${L('Create exam', 'اعمل الامتحان')}</button></form>`) +
    card(`<h3 class="font-bold mb-3">${L('My exams', 'امتحاناتي')}</h3>${exams.map(e => `<div class="flex justify-between items-center gap-2 py-2 border-b border-slate-100 dark:border-slate-800"><div><div class="text-sm font-semibold">${esc(e.title)}</div><div class="${MUTED}">${esc(e.status)}</div></div>
      ${['Ready', 'InProgress', 'Submitted'].includes(e.status) ? `<button class="${BTN2}" data-open="${e.id}" data-status="${e.status}">${e.status === 'Submitted' ? L('Result', 'النتيجة') : L('Start', 'ابدأ')}</button>` : ''}</div>`).join('') || `<p class="${MUTED}">—</p>`}`);

  root.querySelector('[data-practice]').onclick = e => busy(e.target, async () => {
    state.lectureId = root.querySelector('[data-lecture]').value;
    await showPractice(root);
  });
  root.querySelectorAll('[data-open]').forEach(b => b.onclick = () => busy(b, () =>
    b.dataset.status === 'Submitted' ? showResult(root, b.dataset.open) : runExam(root, b.dataset.open)));
  const form = root.querySelector('[data-exam]');
  form.onsubmit = e => {
    e.preventDefault();
    const button = form.querySelector('button');
    busy(button, async () => {
      const ids = [...form.querySelectorAll('[name=lecture]:checked')].map(x => x.value);
      const { examId, jobId } = await post('exams', {
        title: form.title.value.trim(), lectureIds: ids.length ? ids : null, difficulty: form.difficulty.value,
        language: state.profile.questionLanguage, count: Number(form.count.value), durationMinutes: Number(form.minutes.value) || null
      });
      await waitForJob(jobId, j => button.textContent = `${L('Preparing', 'جاري التجهيز')} ${j.done}/${j.total || '…'}`);
      if (root.isConnected) await runExam(root, examId);
    });
  };
};

async function showPractice(root) {
  const lectureId = state.lectureId, questions = (await allSlides(lectureId)).flatMap(s => s.questions);
  root.innerHTML = `<button class="${BTN2}" onclick="navigate('practice')">${L('Back', 'رجوع')}</button>${card(generatorForm())}<div class="space-y-3">${questions.map(questionBlock).join('') || empty(L('No questions yet. Generate some.', 'لسه مفيش أسئلة. ولّد شوية.'))}</div>`;
  wireQuestions(root.lastElementChild, questions);
  wireGenerator(root, lectureId, () => ({}), () => showPractice(root));
}

async function runExam(root, examId) {
  const { exam, items } = await post(`exams/${examId}/start`);
  const ends = exam.durationMinutes ? new Date(exam.startedAt.replace(/Z?$/, 'Z')).getTime() + exam.durationMinutes * 60000 : null;
  root.innerHTML = `<div class="${CARD} sticky top-16 z-10 flex justify-between items-center"><b>${esc(exam.title)}</b><span data-timer class="font-mono font-bold text-brand dark:text-ai"></span></div>
    ${items.map((it, i) => `<div data-q="${it.question.id}" class="${CARD} space-y-2"><div class="flex justify-between ${MUTED}"><span>${i + 1}. ${typeName(it.question.type)}</span><label><input type="checkbox" data-flag ${it.isFlagged ? 'checked' : ''}> ${L('Flag', 'علّم')}</label></div>
      <div class="font-semibold text-sm" dir="auto">${esc(it.question.text)}</div>${answerInput(it.question, it.answer || '')}</div>`).join('')}
    <button data-submit class="${BTN} w-full">${L('Submit exam', 'سلّم الامتحان')}</button>`;

  // Saves run one after another so the submit never overtakes an answer.
  let saving = Promise.resolve();
  root.onchange = e => {
    const block = e.target.closest('[data-q]');
    if (!block) return;
    const q = items.find(x => x.question.id === block.dataset.q).question;
    const body = e.target.dataset.flag !== undefined ? { isFlagged: e.target.checked } : { answer: readAnswer(block, q) };
    saving = saving.then(() => put(`exams/${examId}/questions/${q.id}`, body)).catch(err => showToast(err.message, 'error'));
  };
  const submit = button => busy(button, async () => {
    clearInterval(state.timer);
    root.onchange?.({ target: document.activeElement });
    await saving;
    await post(`exams/${examId}/submit`);
    root.onchange = null;
    await showResult(root, examId);
  });
  const button = root.querySelector('[data-submit]');
  button.onclick = () => confirm(L('Submit your answers?', 'تسلّم إجاباتك؟')) && submit(button);
  if (ends) {
    const tick = () => {
      const left = Math.max(0, Math.round((ends - Date.now()) / 1000));
      root.querySelector('[data-timer]').textContent = `${Math.floor(left / 60)}:${String(left % 60).padStart(2, '0')}`;
      if (!left) submit(button);
    };
    clearInterval(state.timer);
    state.timer = setInterval(tick, 1000);
    tick();
  }
}

async function showResult(root, examId) {
  const r = await api(`exams/${examId}/result`);
  root.innerHTML = `<button class="${BTN2}" onclick="navigate('practice')">${L('Back', 'رجوع')}</button>
    ${card(`<h3 class="font-extrabold text-lg">${esc(r.exam.title)}</h3><p class="text-sm">✅ ${r.correct} · ❌ ${r.wrong} · ✍️ ${r.awaitingSelfGrade}</p>${r.weakTopics.length ? `<p class="${MUTED}">${L('Weak topics', 'نقاط الضعف')}: ${r.weakTopics.map(esc).join('، ')}</p>` : ''}`)}
    ${r.items.map((it, i) => card(`<div class="${MUTED}">${i + 1}. ${L('Slide', 'شريحة')} ${it.question.slideNumber}</div><div class="font-semibold text-sm" dir="auto">${esc(it.question.text)}</div><div class="text-sm" dir="auto">${L('Your answer', 'إجابتك')}: ${esc(it.answer || '—')}</div>${verdict(it)}`)).join('')}`;
  wireQuestions(root, r.items.map(x => x.question));
}
