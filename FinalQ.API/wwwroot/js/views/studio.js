// Lecture studio: one slide at a time, with its explanation, highlights and questions under it.
const HL = { definition: 'hl-ai-def', def: 'hl-ai-def', concept: 'hl-ai-key', key: 'hl-ai-key', formula: 'hl-ai-formula', exam: 'hl-ai-exam' };

async function allSlides(lectureId) {
  const slides = [];
  for (let page = 1; ; page++) {
    const batch = await api(`lectures/${lectureId}/slides?page=${page}&pageSize=50`);
    slides.push(...batch);
    if (batch.length < 50) return slides;
  }
}

const isWritten = type => type === 'ShortAnswer' || type === 'Essay';
const typeName = type => ({ MultipleChoice: L('Multiple choice', 'اختيار من متعدد'), TrueFalse: L('True / False', 'صح / خطأ'), FillBlank: L('Fill the blank', 'أكمل'), ShortAnswer: L('Short answer', 'إجابة قصيرة'), Essay: L('Essay', 'مقالي') }[type] || type);

function answerInput(q, value = '') {
  const choices = q.type === 'MultipleChoice' ? q.options.map(o => [o, o])
    : q.type === 'TrueFalse' ? [['true', L('True', 'صح')], ['false', L('False', 'خطأ')]] : null;
  if (choices) return `<div class="space-y-2" role="radiogroup">${choices.map(([v, label]) => `<label class="q-option"><input type="radio" name="a-${q.id}" value="${esc(v)}" ${v === value ? 'checked' : ''}><span dir="auto">${esc(label)}</span></label>`).join('')}</div>`;
  return `<textarea name="a-${q.id}" rows="${q.type === 'Essay' ? 5 : 2}" maxlength="4000" dir="auto" aria-label="${L('Your answer', 'إجابتك')}" placeholder="${L('Write your answer…', 'اكتب إجابتك…')}" class="${INPUT}">${esc(value)}</textarea>`;
}
const readAnswer = (scope, q) => {
  const input = isWritten(q.type) || q.type === 'FillBlank'
    ? scope.querySelector(`[name="a-${q.id}"]`) : scope.querySelector(`[name="a-${q.id}"]:checked`);
  return input?.value.trim() || '';
};

// Marks the right choice and a wrong pick with an icon as well as a colour.
function markOptions(block, correct) {
  block.querySelectorAll('.q-option').forEach(option => {
    const input = option.querySelector('input'), right = input.value.toLowerCase() === String(correct).toLowerCase();
    option.querySelector('.ic')?.remove();
    option.classList.toggle('is-right', right);
    option.classList.toggle('is-wrong', !right && input.checked);
    if (right || input.checked) option.insertAdjacentHTML('beforeend', ic(right ? 'done' : 'x'));
  });
}

const verdict = r => `<div class="ds-alert mt-3 ${r.isCorrect === true ? 'ok' : r.isCorrect === false ? 'bad' : 'warn'}">
  ${ic(r.isCorrect === true ? 'done' : r.isCorrect === false ? 'x' : 'info')}<div class="min-w-0 space-y-1">
  <div class="font-bold">${r.isCorrect === true ? L('Correct', 'إجابة صحيحة') : r.isCorrect === false ? L('Not correct', 'إجابة غلط') : L('Compare with the model answer', 'قارن بالإجابة النموذجية')}</div>
  <div dir="auto"><b>${L('Answer', 'الإجابة')}:</b> ${esc(r.correctAnswer)}</div><div class="prose-ai">${formatText(r.explanation)}</div>
  ${r.feedback ? `<div class="prose-ai">${formatText(r.feedback)}</div>` : ''}
  ${(r.options || []).filter(o => o.why).map(o => `<div dir="auto" class="${MUTED}">• ${esc(o.text)}: ${esc(o.why)}</div>`).join('')}
  ${r.isCorrect == null && r.attemptId ? `<div class="flex flex-wrap gap-2 pt-1" data-attempt="${r.attemptId}"><button type="button" class="${BTN2}" data-grade="true">${ic('check')}${L('I got it', 'إجابتي صح')}</button><button type="button" class="${BTN2}" data-grade="false">${ic('x')}${L('I missed it', 'إجابتي غلط')}</button></div>` : ''}</div></div>`;

// Answer, self-grade and report buttons work the same wherever a question is listed.
function wireQuestions(container, questions) {
  container.onclick = async e => {
    const button = e.target.closest('button');
    if (!button) return;
    const block = button.closest('[data-q]');
    if (button.dataset.grade) return busy(button, async () => {
      await put(`attempts/${button.parentElement.dataset.attempt}/grade`, { isCorrect: button.dataset.grade === 'true' });
      button.parentElement.textContent = L('Saved.', 'اتسجلت.');
    });
    if (!block) return;
    const q = questions.find(x => x.id === block.dataset.q);
    if (button.dataset.act === 'answer') {
      const answer = readAnswer(block, q);
      if (!answer) return showToast(L('Write an answer first.', 'اكتب إجابة الأول.'), 'error');
      busy(button, async () => {
        const result = await post(`questions/${q.id}/answer`, { answer });
        markOptions(block, result.correctAnswer);
        block.querySelector('[data-result]').innerHTML = verdict(result);
      });
    }
    if (button.dataset.act === 'report') {
      const reason = await ask({ title: L('Report this question', 'بلّغ عن السؤال'), confirmText: L('Send', 'ابعت'),
        input: { label: L('What is wrong with it?', 'إيه المشكلة فيه؟') } });
      if (reason) busy(button, async () => { await post(`questions/${q.id}/report`, { reason }); showToast(L('Thanks, reported.', 'شكراً، اتسجل البلاغ.'), 'success'); });
    }
  };
}

const difficultyName = d => ({ Easy: L('Easy', 'سهل'), Medium: L('Medium', 'متوسط'), Hard: L('Hard', 'صعب'), Mixed: L('Mixed', 'متنوع') }[d] || d);

const questionBlock = (q, i) => `<div data-q="${q.id}" class="${CARD} space-y-3">
  <div class="flex items-center gap-2"><div class="flex flex-wrap gap-1.5 flex-1">${badge(`${L('Question', 'سؤال')} ${i + 1}`)}${badge(typeName(q.type), 'plain')}${badge(difficultyName(q.difficulty), 'plain')}${badge(`${L('Slide', 'شريحة')} ${q.slideNumber}`, 'plain', 'book-open-text')}</div>
    <button type="button" class="ds-btn ds-btn-ghost ds-btn-icon" data-act="report" aria-label="${L('Report a problem', 'بلّغ عن مشكلة')}" data-tip="${L('Report', 'بلّغ')}">${ic('flag')}</button></div>
  <div class="font-semibold" dir="auto">${esc(q.text)}</div>${answerInput(q)}
  <button type="button" class="${BTN}" data-act="answer">${L('Check answer', 'صحّح الإجابة')}</button><div data-result aria-live="polite"></div></div>`;

const generatorForm = () => `<form data-generate class="flex flex-wrap gap-2 items-end">
  <select name="type" aria-label="${L('Question type', 'نوع السؤال')}" class="${INPUT} !w-auto"><option value="">${L('All types', 'كل الأنواع')}</option>${['MultipleChoice', 'TrueFalse', 'FillBlank', 'ShortAnswer', 'Essay'].map(x => `<option value="${x}">${typeName(x)}</option>`).join('')}</select>
  <select name="difficulty" aria-label="${L('Difficulty', 'الصعوبة')}" class="${INPUT} !w-auto">${['Mixed', 'Easy', 'Medium', 'Hard'].map(x => `<option value="${x}">${difficultyName(x)}</option>`).join('')}</select>
  <select name="perSlide" aria-label="${L('Questions per slide', 'عدد الأسئلة لكل شريحة')}" class="${INPUT} !w-auto">${[1, 2, 3, 5].map(n => `<option value="${n}" ${n === 3 ? 'selected' : ''}>${n} / ${L('slide', 'شريحة')}</option>`).join('')}</select>
  <button class="${BTN}">${ic('sparkles')}${L('Generate questions', 'ولّد الأسئلة')}</button></form>`;

function wireGenerator(root, lectureId, range, done) {
  const form = root.querySelector('[data-generate]');
  form.onsubmit = e => {
    e.preventDefault();
    const button = form.querySelector('button'), label = button.innerHTML;
    busy(button, async () => {
      const { jobId } = await post(`lectures/${lectureId}/questions`, {
        types: form.type.value ? [form.type.value] : null, difficulty: form.difficulty.value,
        language: state.profile.questionLanguage, perSlide: Number(form.perSlide.value), ...range()
      });
      try { await waitForJob(jobId, j => button.textContent = `${j.done}/${j.total || '…'}`); }
      finally { button.innerHTML = label; }
      await done();
    });
  };
}

async function lecturePicker(root, view) {
  const lectures = await api('lectures');
  if (!lectures.length) { root.innerHTML = emptyState('upload', L('Upload a lecture first', 'ارفع محاضرة الأول'), L('The studio opens one of your lectures.', 'الاستوديو بيفتح محاضرة من محاضراتك.'), uploadAction()); return null; }
  if (!lectures.some(l => l.id === state.lectureId)) { state.lectureId = lectures[0].id; state.slideNumber = 1; }
  root.innerHTML = `<label class="ds-field">${L('Lecture', 'المحاضرة')}<select class="${INPUT}">${options(lectures, state.lectureId, l => l.title)}</select></label><div></div>`;
  root.querySelector('select').onchange = e => { state.lectureId = e.target.value; state.slideNumber = 1; navigate(view); };
  return { lecture: lectures.find(l => l.id === state.lectureId), body: root.lastElementChild };
}

// Explanations already fetched in this visit, so moving between slides never asks twice.
const insights = new Map();

views.studio = async root => {
  const picked = await lecturePicker(root, 'studio');
  if (!picked) return;
  const { lecture, body } = picked;
  let slides = await allSlides(lecture.id);
  if (!slides.length) {
    body.innerHTML = emptyState('clock', L('This lecture is still being processed', 'المحاضرة لسه بتتجهز'), L('Its slides appear here when processing finishes.', 'الشرائح هتظهر هنا لما المعالجة تخلص.'),
      `<button type="button" class="${BTN2} mt-2" onclick="navigate('studio')">${L('Check again', 'اتأكد تاني')}</button>`);
    return;
  }
  let index = Math.max(0, slides.findIndex(s => s.number === state.slideNumber)), tab = 'explain', view = hasOriginal(lecture) ? 'original' : 'text';
  const language = state.profile.explanationLanguage || state.lang;
  const insightOf = slide => insights.get(`${slide.id}:${language}`);

  body.innerHTML = `<div class="studio">
    <section class="studio-slide" aria-label="${L('Slide', 'الشريحة')}">
      <div class="${CARD} !p-0 overflow-hidden">
        <div class="slide-bar">
          <button type="button" class="${BTN2}" data-move="-1">${ic('prev', 'flip')}<span class="hidden sm:inline">${L('Previous', 'السابقة')}</span></button>
          <div class="text-center"><div data-counter class="font-bold text-sm" aria-live="polite"></div><div data-status></div></div>
          <button type="button" class="${BTN2}" data-move="1"><span class="hidden sm:inline">${L('Next', 'التالية')}</span>${ic('next', 'flip')}</button></div>
        <div class="ds-bar !rounded-none !h-1"><i data-position></i></div>
        ${hasOriginal(lecture) ? `<div class="ds-tabs m-2" role="tablist" aria-label="${L('Slide view', 'طريقة العرض')}">${[['original', L('Original slide', 'الشكل الأصلي')], ['text', L('Text', 'النص')]].map(([k, v]) => `<button type="button" role="tab" class="ds-tab" data-view="${k}">${v}</button>`).join('')}</div>` : ''}
        <div data-original class="slide-original" aria-live="polite"></div>
        <div data-slide class="slide-page" dir="auto" tabindex="0"></div></div>
      <div data-thumbs class="thumbs"></div>
    </section>
    <section class="studio-side space-y-3" aria-label="${L('Study material', 'المادة التعليمية')}">
      <div class="ds-tabs" role="tablist">${[['explain', L('Explanation', 'الشرح')], ['highlights', L('Key points', 'النقط المهمة')], ['mine', L('My highlight', 'تظليلي')]].map(([k, v]) => `<button type="button" role="tab" class="ds-tab" data-tab="${k}">${v}</button>`).join('')}</div>
      <div data-panel class="space-y-3" aria-live="polite"></div>
    </section>
    <section class="studio-questions space-y-3">
      <div data-questions-head></div><div data-questions class="space-y-3"></div>
      <div class="${CARD}">${section('sparkles', L('Generate more questions', 'ولّد أسئلة أكتر'))}${generatorForm()}<p class="${MUTED} mt-2">${L('This generates for the whole lecture; each question appears under its slide.', 'التوليد للمحاضرة كلها، وكل سؤال بيظهر تحت شريحته.')}</p></div>
    </section></div>`;
  const q = s => body.querySelector(s), panel = q('[data-panel]');

  const statusBadge = slide => {
    const x = insightOf(slide);
    return !x ? badge(L('Not analysed yet', 'لسه ما اتحللتش'), 'plain')
      : x.state === 'loading' ? badge(L('Analysing…', 'جاري التحليل…'), 'warn', 'clock')
      : x.state === 'failed' ? badge(L('Analysis failed', 'التحليل فشل'), 'bad', 'alert')
      : badge(L('Analysed', 'اتحللت'), 'ok', 'done');
  };

  const renderStatus = () => {
    q('[data-status]').innerHTML = statusBadge(slides[index]);
    q('[data-thumbs]').innerHTML = slides.map((s, i) => {
      const done = insightOf(s)?.state === 'ready';
      return `<button type="button" class="thumb" data-go="${i}" aria-current="${i === index}" aria-label="${L('Slide', 'شريحة')} ${s.number}">
        <span>${s.number}${done ? ' ✓' : ''}</span><small>${s.questions.length ? `${s.questions.length} ${L('Q', 'س')}` : '—'}</small></button>`;
    }).join('');
    const strip = q('[data-thumbs]'), current = strip.children[index];
    strip.scrollLeft += current.getBoundingClientRect().left - strip.getBoundingClientRect().left - strip.clientWidth / 2 + current.clientWidth / 2;
  };

  const analyse = async slide => {
    const key = `${slide.id}:${language}`;
    insights.set(key, { state: 'loading' });
    const refresh = () => { if (body.isConnected) { renderStatus(); if (slides[index].id === slide.id) renderPanel(); } };
    refresh();
    try { insights.set(key, { state: 'ready', data: await api(`slides/${slide.id}/insight?language=${language}`) }); }
    catch (e) {
      insights.set(key, { state: 'failed', error: e.message });
      if (e.code === 'quota') { showToast(e.message, 'error'); insights.delete(key); return navigate('account'); }
    }
    refresh();
  };

  const renderPanel = () => {
    const slide = slides[index], x = insightOf(slide);
    body.querySelectorAll('[data-tab]').forEach(b => b.setAttribute('aria-selected', String(b.dataset.tab === tab)));
    if (tab === 'mine') {
      panel.innerHTML = card(`<label class="ds-field">${L('Text from this slide you want to mark', 'النص اللي عايز تعلّم عليه من الشريحة')}<textarea rows="4" maxlength="4000" dir="auto" class="${INPUT}">${esc(slide.studentHighlight)}</textarea></label>
        <button type="button" data-save class="${BTN} mt-3">${L('Save', 'حفظ')}</button>`);
      return;
    }
    if (x?.state === 'loading') { panel.innerHTML = card(`<p class="${MUTED} mb-3">${L('Analysing this slide…', 'جاري تحليل الشريحة…')}</p><div class="ds-skeleton"></div>`); return; }
    if (x?.state !== 'ready') {
      panel.innerHTML = (x ? `<div class="ds-alert bad" role="alert">${ic('alert')}<span>${esc(x.error)}</span></div>` : '') +
        emptyState('sparkles', L('Explain this slide', 'اشرح الشريحة دي'), L('Get an explanation and the key points of this slide.', 'هات شرح الشريحة ونقطها المهمة.'),
          `<button type="button" data-load class="${BTN} mt-2">${ic('sparkles')}${x ? L('Try again', 'حاول تاني') : L('Explain', 'اشرح')}</button>`);
      return;
    }
    const data = x.data;
    panel.innerHTML = tab === 'explain'
      ? [['info', L('In short', 'باختصار'), data.simple], ['book-open-text', L('In detail', 'بالتفصيل'), data.detailed], ['sparkles', L('Example', 'مثال'), data.example]]
          .filter(([, , v]) => v).map(([i, h, v]) => card(section(i, h) + `<div class="prose-ai">${formatText(v)}</div>`)).join('')
      : card(section('target', L('Key points', 'النقط المهمة')) + (data.highlights.map(h => `<div class="ds-row !block"><span class="${HL[h.type?.toLowerCase()] || 'hl-ai-key'}" dir="auto">${esc(h.text)}</span><p class="${MUTED} mt-1.5" dir="auto">${esc(h.why)}</p></div>`).join('') || `<p class="${MUTED}">${L('No key points for this slide.', 'مفيش نقط مهمة للشريحة دي.')}</p>`));
  };

  panel.onclick = e => {
    const button = e.target.closest('button'), slide = slides[index];
    if (!button) return;
    if (button.dataset.load !== undefined) return analyse(slide);
    if (button.dataset.save !== undefined) busy(button, async () => {
      slide.studentHighlight = panel.querySelector('textarea').value;
      await put(`slides/${slide.id}/highlight`, { text: slide.studentHighlight });
      showToast(L('Saved.', 'اتحفظ.'), 'success');
      renderText();
    });
  };

  const renderText = () => {
    const slide = slides[index];
    let html = esc(slide.text);
    const mine = esc(slide.studentHighlight?.trim());
    if (mine) html = html.includes(mine) ? html.replace(mine, () => `<span class="hl-student">${mine}</span>`) : html;
    q('[data-slide]').innerHTML = html || `<span class="${MUTED}">${L('This slide has no text.', 'الشريحة دي مفيهاش نص.')}</span>`;
  };

  // The newest request wins, so fast paging never shows a slide that was left behind.
  let drawing = 0;
  const renderOriginal = async () => {
    const box = q('[data-original]'), number = slides[index].number, turn = ++drawing;
    body.querySelectorAll('[data-view]').forEach(b => b.setAttribute('aria-selected', String(b.dataset.view === view)));
    box.classList.toggle('hidden', view !== 'original');
    q('[data-slide]').classList.toggle('hidden', view === 'original');
    if (view !== 'original') return;
    box.classList.toggle('all-pages', box.dataset.all === 'true');
    if (!box.firstChild) box.innerHTML = `<div class="slide-wait"><div class="ds-skeleton"></div><p class="${MUTED}">${L('Preparing the slide…', 'بنجهز الشريحة…')}</p></div>`;
    try {
      const source = await openOriginal(lecture);
      // Documents uploaded before pages were slides have a different count, so all their pages are listed.
      if (isTextDocument(lecture) && source.count !== slides.length) {
        if (box.dataset.all === 'true') return;
        const pages = [];
        for (let n = 1; n <= Math.min(source.count, 60) && turn === drawing; n++) pages.push(await source.page(n));
        if (turn !== drawing) return;
        box.dataset.all = 'true';
        box.classList.add('all-pages');
        return box.replaceChildren(...pages);
      }
      const picture = await source.page(number);
      if (turn === drawing) box.replaceChildren(picture);
    } catch (e) {
      if (turn !== drawing) return;
      const missing = e.code === 'preview_unavailable';
      box.innerHTML = emptyState('alert', L('The original slide cannot be shown', 'مش قادرين نعرض الشريحة بشكلها الأصلي'),
        missing ? L('This server cannot render this file type yet. The slide text is still available.', 'السيرفر ده لسه مش بيعرض نوع الملف ده. نص الشريحة متاح.')
          : L('Check your connection and try again. The slide text is still available.', 'اتأكد من النت وحاول تاني. نص الشريحة متاح.'),
        `<div class="flex flex-wrap justify-center gap-2 mt-2"><button type="button" class="${BTN2}" data-view="text">${L('Show the text', 'اعرض النص')}</button>${missing ? '' : `<button type="button" class="${BTN}" data-view="original">${L('Try again', 'حاول تاني')}</button>`}</div>`);
    }
  };

  const renderSlide = () => {
    const slide = slides[index];
    state.slideNumber = slide.number;
    q('[data-counter]').textContent = L(`Slide ${slide.number} of ${slides.length}`, `شريحة ${slide.number} من ${slides.length}`);
    q('[data-position]').style.width = `${(index + 1) / slides.length * 100}%`;
    q('[data-move="-1"]').disabled = index === 0;
    q('[data-move="1"]').disabled = index === slides.length - 1;
    renderText();
    q('[data-slide]').scrollTop = 0;
    renderOriginal();
    renderStatus();
    renderPanel();
    q('[data-questions-head]').innerHTML = heading(L(`Questions on slide ${slide.number}`, `أسئلة الشريحة ${slide.number}`));
    const list = q('[data-questions]');
    list.innerHTML = slide.questions.map(questionBlock).join('') ||
      emptyState('file-question', L('No questions for this slide yet', 'لسه مفيش أسئلة للشريحة دي'), L('Use the generator below.', 'استخدم التوليد اللي تحت.'));
    wireQuestions(list, slide.questions);
  };

  const move = to => {
    const next = Math.min(slides.length - 1, Math.max(0, to));
    if (next !== index) { index = next; renderSlide(); }
  };
  body.addEventListener('click', e => {
    const b = e.target.closest('[data-move],[data-go],[data-tab],[data-view]');
    if (!b) return;
    if (b.dataset.view) {
      view = b.dataset.view;
      if (b.closest('[data-original]')) q('[data-original]').replaceChildren();
      return renderOriginal();
    }
    if (b.dataset.tab) {
      tab = b.dataset.tab;
      // A highlight is marked on the text, so show it.
      if (tab === 'mine' && view !== 'text') { view = 'text'; renderOriginal(); }
      return renderPanel();
    }
    move(b.dataset.go !== undefined ? Number(b.dataset.go) : index + Number(b.dataset.move));
  });
  document.onkeydown = e => {
    if (e.target.closest('input, textarea, select, dialog') || e.altKey || e.ctrlKey || e.metaKey) return;
    const step = { ArrowRight: 1, ArrowLeft: -1 }[e.key];
    if (step) move(index + (state.lang === 'ar' ? -step : step));
  };
  wireGenerator(body, lecture.id, () => ({}), async () => { slides = await allSlides(lecture.id); renderSlide(); });
  renderSlide();
  // The strip is only measurable once the page is on screen.
  setTimeout(() => body.isConnected && renderStatus());
};
