// Practice on one lecture, or a timed exam across several lectures or a whole year of slides.
const examStatus = status => ({
  Preparing: badge(L('Preparing', 'بيتجهز'), 'warn', 'clock'),
  Ready: badge(L('Ready', 'جاهز'), '', 'play'), InProgress: badge(L('In progress', 'شغال'), 'warn', 'clock'),
  Submitted: badge(L('Submitted', 'اتسلّم'), 'ok', 'done'), Failed: badge(L('Failed', 'فشل'), 'bad', 'alert')
}[status] || badge(status, 'plain'));
const backToPractice = () => `<button type="button" class="${BTN2}" onclick="navigate('practice')">${ic('back', 'flip')}${L('Back', 'رجوع')}</button>`;

views.practice = async root => {
  const [lectures, exams] = await Promise.all([api('lectures'), api('exams')]);
  if (!lectures.length) {
    root.innerHTML = emptyState('upload', L('Upload a lecture first', 'ارفع محاضرة الأول'), L('Practice and exams are built from your lectures.', 'التدريب والامتحانات بيتعملوا من محاضراتك.'), uploadAction());
    return;
  }
  root.innerHTML = heading(t('navPractice'), L('Practise with instant feedback, or sit a timed exam.', 'اتدرب بتصحيح فوري، أو امتحن بوقت.')) +
    `<div class="grid lg:grid-cols-5 gap-4 items-start">
      <div class="lg:col-span-2 space-y-4">
        ${card(section('clipboard-check', L('Practice one lecture', 'تدريب على محاضرة')) + `<div class="space-y-3"><select data-lecture aria-label="${L('Lecture', 'المحاضرة')}" class="${INPUT}">${options(lectures, state.lectureId, l => l.title)}</select><button type="button" data-practice class="${BTN} ds-btn-block">${ic('play', 'flip')}${L('Start practice', 'ابدأ التدريب')}</button></div>`)}
        ${card(section('file-chart', L('My exams', 'امتحاناتي')) + (exams.map(e => `<div class="ds-row">
          <div class="flex-1 min-w-0"><div class="text-sm font-semibold truncate" dir="auto">${esc(e.title)}</div><div class="flex items-center gap-2 mt-1">${examStatus(e.status)}<span class="${MUTED}">${niceDate(e.createdAt)}</span></div></div>
          ${['Ready', 'InProgress', 'Submitted'].includes(e.status) ? `<button type="button" class="${BTN2}" data-open="${e.id}" data-status="${e.status}">${e.status === 'Submitted' ? L('Result', 'النتيجة') : e.status === 'InProgress' ? L('Continue', 'كمّل') : L('Start', 'ابدأ')}</button>` : ''}</div>`).join('')
          || `<p class="${MUTED}">${L('No exams yet. Create your first one.', 'لسه مفيش امتحانات. اعمل أول واحد.')}</p>`))}
      </div>
      <div class="lg:col-span-3">
        ${card(section('file-question', L('New exam', 'امتحان جديد')) + `<form data-exam class="space-y-3">
          <label class="ds-field">${L('Exam title', 'اسم الامتحان')}<input name="title" required maxlength="200" class="${INPUT}"></label>
          <fieldset><legend class="ds-field">${L('Lectures', 'المحاضرات')}</legend>
            <div class="max-h-52 overflow-y-auto grid sm:grid-cols-2 gap-x-3">${lectures.map(l => `<label class="ds-check min-w-0"><input type="checkbox" name="lecture" value="${l.id}"><span class="truncate" dir="auto">${esc(l.title)}</span></label>`).join('')}</div>
            <p class="${MUTED} mt-1">${L('Select none to cover everything you uploaded.', 'لو ماخترتش حاجة الامتحان هيبقى على كل اللي رفعته.')}</p></fieldset>
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-2">
            <label class="ds-field">${L('Questions', 'عدد الأسئلة')}<input type="number" name="count" min="1" max="100" value="20" class="${INPUT}"></label>
            <label class="ds-field">${L('Minutes', 'الدقايق')}<input type="number" name="minutes" min="1" max="300" value="30" class="${INPUT}"></label>
            <label class="ds-field">${L('Difficulty', 'الصعوبة')}<select name="difficulty" class="${INPUT}">${['Mixed', 'Easy', 'Medium', 'Hard'].map(x => `<option value="${x}">${difficultyName(x)}</option>`).join('')}</select></label>
          </div><button class="${BTN}">${ic('sparkles')}<span>${L('Create exam', 'اعمل الامتحان')}</span></button></form>`)}
      </div></div>`;

  root.querySelector('[data-practice]').onclick = e => busy(e.currentTarget, async () => {
    state.lectureId = root.querySelector('[data-lecture]').value;
    await showPractice(root);
  });
  root.querySelectorAll('[data-open]').forEach(b => b.onclick = () => busy(b, () =>
    b.dataset.status === 'Submitted' ? showResult(root, b.dataset.open) : runExam(root, b.dataset.open)));
  const form = root.querySelector('[data-exam]');
  form.onsubmit = e => {
    e.preventDefault();
    const button = form.querySelector('button'), label = button.querySelector('span');
    busy(button, async () => {
      const ids = [...form.querySelectorAll('[name=lecture]:checked')].map(x => x.value);
      const { examId, jobId } = await post('exams', {
        title: form.title.value.trim(), lectureIds: ids.length ? ids : null, difficulty: form.difficulty.value,
        language: state.profile.questionLanguage, count: Number(form.count.value), durationMinutes: Number(form.minutes.value) || null
      });
      await waitForJob(jobId, j => label.textContent = `${L('Preparing', 'جاري التجهيز')} ${j.done}/${j.total || '…'}`);
      if (root.isConnected) await runExam(root, examId);
    });
  };
};

async function showPractice(root) {
  const lectureId = state.lectureId, questions = (await allSlides(lectureId)).flatMap(s => s.questions);
  root.innerHTML = heading(L('Practice', 'التدريب'), L(`${questions.length} questions`, `${questions.length} سؤال`), backToPractice()) +
    card(section('sparkles', L('Generate more questions', 'ولّد أسئلة أكتر')) + generatorForm()) +
    `<div class="space-y-3">${questions.map(questionBlock).join('') || emptyState('file-question', L('No questions yet', 'لسه مفيش أسئلة'), L('Generate some above.', 'ولّد شوية من فوق.'))}</div>`;
  wireQuestions(root.lastElementChild, questions);
  wireGenerator(root, lectureId, () => ({}), () => showPractice(root));
}

// One question on screen at a time. All of them stay in the page, so saving works as before.
async function runExam(root, examId) {
  const { exam, items } = await post(`exams/${examId}/start`);
  const ends = exam.durationMinutes ? new Date(exam.startedAt.replace(/Z?$/, 'Z')).getTime() + exam.durationMinutes * 60000 : null;
  let current = 0;
  root.innerHTML = `<div class="${CARD} sticky top-16 z-10 !py-3"><div class="flex justify-between items-center gap-3">
      <div class="min-w-0"><b class="block truncate" dir="auto">${esc(exam.title)}</b><span data-count class="${MUTED}" aria-live="polite"></span></div>
      <span class="ds-badge ${ends ? '' : 'plain'} !text-base">${ic('clock')}<span data-timer dir="ltr">${ends ? '' : L('No limit', 'من غير وقت')}</span></span></div>
      <div class="ds-bar mt-2"><i data-answered></i></div></div>
    ${items.map((it, i) => `<div data-q="${it.question.id}" class="${CARD} space-y-3 hidden">
      <div class="flex justify-between items-center gap-2"><div class="flex flex-wrap gap-1.5">${badge(`${L('Question', 'سؤال')} ${i + 1}`)}${badge(typeName(it.question.type), 'plain')}</div>
        <label class="ds-check">${ic('flag')}<input type="checkbox" data-flag ${it.isFlagged ? 'checked' : ''}>${L('Review later', 'أرجعله')}</label></div>
      <div class="font-semibold text-base" dir="auto">${esc(it.question.text)}</div>${answerInput(it.question, it.answer || '')}</div>`).join('')}
    <div class="flex justify-between gap-2"><button type="button" data-step="-1" class="${BTN2}">${ic('prev', 'flip')}${L('Previous', 'السابق')}</button>
      <button type="button" data-step="1" class="${BTN2}">${L('Next', 'التالي')}${ic('next', 'flip')}</button></div>
    ${card(`<div class="q-map">${items.map((_, i) => `<button type="button" class="q-dot" data-go="${i}">${i + 1}</button>`).join('')}</div>
      <p class="${MUTED} mt-2">${L('Filled: answered. Orange dot: marked for review.', 'الملوّن: اتجاوب. النقطة البرتقاني: معلّم للمراجعة.')}</p>
      <button type="button" data-submit class="${BTN} ds-btn-block mt-3">${ic('check')}${L('Submit exam', 'سلّم الامتحان')}</button>`)}`;

  const blocks = [...root.querySelectorAll('[data-q]')], dots = [...root.querySelectorAll('[data-go]')];
  const isAnswered = i => !!readAnswer(blocks[i], items[i].question);
  const refresh = () => {
    const answered = items.filter((_, i) => isAnswered(i)).length;
    root.querySelector('[data-count]').textContent = L(`Question ${current + 1} of ${items.length} · ${answered} answered`, `سؤال ${current + 1} من ${items.length} · اتجاوب ${answered}`);
    root.querySelector('[data-answered]').style.width = `${answered / items.length * 100}%`;
    dots.forEach((dot, i) => {
      const flagged = blocks[i].querySelector('[data-flag]').checked;
      dot.classList.toggle('answered', isAnswered(i));
      dot.classList.toggle('flagged', flagged);
      dot.setAttribute('aria-label', `${L('Question', 'سؤال')} ${i + 1}${isAnswered(i) ? ', ' + L('answered', 'اتجاوب') : ''}${flagged ? ', ' + L('marked for review', 'معلّم للمراجعة') : ''}`);
      if (i === current) dot.setAttribute('aria-current', 'step'); else dot.removeAttribute('aria-current');
    });
  };
  const show = i => {
    current = Math.max(0, Math.min(items.length - 1, i));
    blocks.forEach((b, n) => b.classList.toggle('hidden', n !== current));
    root.querySelector('[data-step="-1"]').disabled = current === 0;
    root.querySelector('[data-step="1"]').disabled = current === items.length - 1;
    refresh();
  };
  root.onclick = e => {
    const b = e.target.closest('[data-step],[data-go]');
    if (b) show(b.dataset.go !== undefined ? Number(b.dataset.go) : current + Number(b.dataset.step));
  };
  root.oninput = refresh;

  // Saves run one after another so the submit never overtakes an answer.
  let saving = Promise.resolve();
  root.onchange = e => {
    const block = e.target.closest('[data-q]');
    if (!block) return;
    const q = items.find(x => x.question.id === block.dataset.q).question;
    const body = e.target.dataset.flag !== undefined ? { isFlagged: e.target.checked } : { answer: readAnswer(block, q) };
    saving = saving.then(() => put(`exams/${examId}/questions/${q.id}`, body)).catch(err => showToast(err.message, 'error'));
    refresh();
  };
  const submit = button => busy(button, async () => {
    clearInterval(state.timer);
    root.onchange?.({ target: document.activeElement });
    await saving;
    await post(`exams/${examId}/submit`);
    root.onchange = root.oninput = root.onclick = null;
    document.querySelectorAll('dialog').forEach(d => d.close('cancel'));
    await showResult(root, examId);
  });
  const button = root.querySelector('[data-submit]');
  button.onclick = async () => {
    const left = items.filter((_, i) => !isAnswered(i)).length;
    if (await ask({ title: L('Submit your answers?', 'تسلّم إجاباتك؟'), confirmText: L('Submit', 'سلّم'),
      body: left ? L(`${left} questions are still unanswered.`, `لسه ${left} سؤال من غير إجابة.`) : L('All questions are answered.', 'كل الأسئلة متجاوبة.') }) && button.isConnected)
      submit(button);
  };
  show(0);
  if (ends) {
    const tick = () => {
      const left = Math.max(0, Math.round((ends - Date.now()) / 1000));
      root.querySelector('[data-timer]').textContent = `${Math.floor(left / 60)}:${String(left % 60).padStart(2, '0')}`;
      if (!left) { clearInterval(state.timer); submit(button); }
    };
    clearInterval(state.timer);
    state.timer = setInterval(tick, 1000);
    tick();
  }
}

async function showResult(root, examId) {
  const r = await api(`exams/${examId}/result`);
  const graded = r.correct + r.wrong, score = graded ? Math.round(r.correct / graded * 100) : 0;
  const kind = it => it.isCorrect === true ? 'right' : it.isCorrect === false ? 'wrong' : 'self';
  root.innerHTML = heading(L('Result', 'النتيجة'), r.exam.title, backToPractice()) +
    card(`<div class="flex flex-wrap items-center gap-6"><div class="score-ring" style="--p:${score}" role="img" aria-label="${score}%"><span dir="ltr">${graded ? score + '%' : '—'}</span></div>
      <div class="space-y-2 min-w-[14rem] flex-1"><div class="flex flex-wrap gap-2">${badge(L(`${r.correct} correct`, `${r.correct} صح`), 'ok', 'done')}${badge(L(`${r.wrong} wrong`, `${r.wrong} غلط`), 'bad', 'x')}${r.awaitingSelfGrade ? badge(L(`${r.awaitingSelfGrade} to grade yourself`, `${r.awaitingSelfGrade} محتاج تقييمك`), 'warn', 'info') : ''}</div>
      <p class="${MUTED}">${L('The percentage covers graded questions.', 'النسبة على الأسئلة المتصححة.')}</p>
      ${r.weakTopics.length ? `<div><b class="text-sm">${L('Topics to revise', 'مواضيع تراجعها')}</b><div class="flex flex-wrap gap-1.5 mt-1">${r.weakTopics.map(x => badge(x, 'warn', 'target')).join('')}</div></div>`
        : r.wrong ? '' : `<p class="text-sm font-semibold">${L('No weak topics in this exam.', 'مفيش نقاط ضعف في الامتحان ده.')}</p>`}</div></div>`) +
    `<div class="ds-tabs" role="tablist">${[['all', L('All', 'الكل')], ['right', L('Correct', 'الصح')], ['wrong', L('Wrong', 'الغلط')], ['self', L('To grade', 'للتقييم')]].map(([k, v], i) => `<button type="button" role="tab" class="ds-tab" data-show="${k}" aria-selected="${!i}">${v}</button>`).join('')}</div>
    <div class="space-y-3">${r.items.map((it, i) => `<div class="${CARD} space-y-2" data-q="${it.question.id}" data-kind="${kind(it)}">
      <div class="flex flex-wrap gap-1.5">${badge(`${L('Question', 'سؤال')} ${i + 1}`)}${badge(`${L('Slide', 'شريحة')} ${it.question.slideNumber}`, 'plain', 'book-open-text')}</div>
      <div class="font-semibold" dir="auto">${esc(it.question.text)}</div><div class="text-sm" dir="auto"><b>${L('Your answer', 'إجابتك')}:</b> ${esc(it.answer || L('No answer', 'من غير إجابة'))}</div>${verdict(it)}</div>`).join('')}</div>`;
  const list = root.lastElementChild, tabs = list.previousElementSibling;
  tabs.onclick = e => {
    const tab = e.target.closest('[data-show]');
    if (!tab) return;
    e.stopPropagation();
    for (const other of tabs.children) other.setAttribute('aria-selected', String(other === tab));
    for (const item of list.children) item.classList.toggle('hidden', tab.dataset.show !== 'all' && item.dataset.kind !== tab.dataset.show);
  };
  wireQuestions(list, r.items.map(x => x.question));
  window.scrollTo(0, 0);
}
