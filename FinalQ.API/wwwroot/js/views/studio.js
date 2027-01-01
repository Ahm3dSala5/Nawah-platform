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
  if (choices) return choices.map(([v, label]) => `<label class="flex gap-2 p-2.5 rounded-xl border border-slate-200 dark:border-slate-700 text-sm cursor-pointer"><input type="radio" name="a-${q.id}" value="${esc(v)}" ${v === value ? 'checked' : ''}><span dir="auto">${esc(label)}</span></label>`).join('');
  return `<textarea name="a-${q.id}" rows="${q.type === 'Essay' ? 5 : 2}" maxlength="4000" dir="auto" class="${INPUT}">${esc(value)}</textarea>`;
}
const readAnswer = (scope, q) => {
  const input = isWritten(q.type) || q.type === 'FillBlank'
    ? scope.querySelector(`[name="a-${q.id}"]`) : scope.querySelector(`[name="a-${q.id}"]:checked`);
  return input?.value.trim() || '';
};

const verdict = r => `<div class="mt-2 p-3 rounded-xl text-sm ${r.isCorrect === true ? 'bg-emerald-50 dark:bg-emerald-950/30' : r.isCorrect === false ? 'bg-rose-50 dark:bg-rose-950/30' : 'bg-amber-50 dark:bg-amber-950/30'}">
  <div class="font-bold">${r.isCorrect === true ? L('Correct', 'إجابة صحيحة') : r.isCorrect === false ? L('Not correct', 'إجابة غلط') : L('Compare with the model answer', 'قارن بالإجابة النموذجية')}</div>
  <div dir="auto"><b>${L('Answer', 'الإجابة')}:</b> ${esc(r.correctAnswer)}</div><div dir="auto">${esc(r.explanation)}</div>
  ${r.feedback ? `<div dir="auto" class="mt-1">${esc(r.feedback)}</div>` : ''}
  ${(r.options || []).filter(o => o.why).map(o => `<div dir="auto" class="${MUTED}">• ${esc(o.text)}: ${esc(o.why)}</div>`).join('')}
  ${r.isCorrect == null && r.attemptId ? `<div class="flex gap-2 mt-2" data-attempt="${r.attemptId}"><button class="${BTN2}" data-grade="true">${L('I got it', 'إجابتي صح')}</button><button class="${BTN2}" data-grade="false">${L('I missed it', 'إجابتي غلط')}</button></div>` : ''}</div>`;

// Answer, self-grade and report buttons work the same wherever a question is listed.
function wireQuestions(container, questions) {
  container.onclick = e => {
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
      busy(button, async () => block.querySelector('[data-result]').innerHTML = verdict(await post(`questions/${q.id}/answer`, { answer })));
    }
    if (button.dataset.act === 'report') {
      const reason = prompt(L('What is wrong with this question?', 'إيه المشكلة في السؤال؟'));
      if (reason?.trim()) busy(button, async () => { await post(`questions/${q.id}/report`, { reason }); showToast(L('Thanks, reported.', 'شكراً، اتسجل البلاغ.'), 'success'); });
    }
  };
}

const questionBlock = (q, i) => `<div data-q="${q.id}" class="${CARD} space-y-2">
  <div class="flex justify-between ${MUTED}"><span>${i + 1}. ${typeName(q.type)} · ${esc(q.difficulty)} · ${L('Slide', 'شريحة')} ${q.slideNumber}</span><button data-act="report" title="report"><i class="fa-regular fa-flag"></i></button></div>
  <div class="font-semibold text-sm" dir="auto">${esc(q.text)}</div>${answerInput(q)}
  <button class="${BTN}" data-act="answer">${L('Check', 'صحّح')}</button><div data-result></div></div>`;

const generatorForm = () => `<form data-generate class="flex flex-wrap gap-2 items-end">
  <select name="type" class="${INPUT} !w-auto"><option value="">${L('All types', 'كل الأنواع')}</option>${['MultipleChoice', 'TrueFalse', 'FillBlank', 'ShortAnswer', 'Essay'].map(x => `<option value="${x}">${typeName(x)}</option>`).join('')}</select>
  <select name="difficulty" class="${INPUT} !w-auto">${['Mixed', 'Easy', 'Medium', 'Hard'].map(x => `<option>${x}</option>`).join('')}</select>
  <select name="perSlide" class="${INPUT} !w-auto">${[1, 2, 3, 5].map(n => `<option value="${n}" ${n === 3 ? 'selected' : ''}>${n} / ${L('slide', 'شريحة')}</option>`).join('')}</select>
  <button class="${BTN}"><i class="fa-solid fa-wand-magic-sparkles me-2"></i>${L('Generate questions', 'ولّد الأسئلة')}</button></form>`;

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
  if (!lectures.length) { root.innerHTML = empty(L('Upload a lecture first.', 'ارفع محاضرة الأول.')); return null; }
  if (!lectures.some(l => l.id === state.lectureId)) { state.lectureId = lectures[0].id; state.slideNumber = 1; }
  root.innerHTML = `<select class="${INPUT}">${options(lectures, state.lectureId, l => l.title)}</select><div></div>`;
  root.firstElementChild.onchange = e => { state.lectureId = e.target.value; state.slideNumber = 1; navigate(view); };
  return { lecture: lectures.find(l => l.id === state.lectureId), body: root.lastElementChild };
}

views.studio = async root => {
  const picked = await lecturePicker(root, 'studio');
  if (!picked) return;
  const { lecture, body } = picked;
  let slides = await allSlides(lecture.id);
  if (!slides.length) { body.innerHTML = empty(L('This lecture is still being processed.', 'المحاضرة لسه بتتجهز.')); return; }
  let index = Math.max(0, slides.findIndex(s => s.number === state.slideNumber)), tab = 'questions', image = null;
  if (/\.(png|jpe?g)$/i.test(lecture.fileName)) image = URL.createObjectURL(await apiBlob(`lectures/${lecture.id}/file`));

  body.innerHTML = `<div class="grid grid-cols-1 xl:grid-cols-12 gap-5 items-start">
    <div class="xl:col-span-7 space-y-3">
      <div class="${CARD} !p-0 overflow-hidden"><div class="px-4 py-2.5 bg-slate-50 dark:bg-slate-800/60 flex justify-between items-center text-xs">
        <button class="${BTN2}" data-move="-1"><i class="fa-solid fa-chevron-left"></i></button><span data-counter class="font-bold text-brand dark:text-ai"></span><button class="${BTN2}" data-move="1"><i class="fa-solid fa-chevron-right"></i></button></div>
        <div data-slide class="p-5 min-h-[260px] text-sm leading-7 whitespace-pre-wrap" dir="auto"></div></div>
      <div data-thumbs class="flex gap-2 overflow-x-auto pb-1"></div>
    </div>
    <div class="xl:col-span-5 space-y-3">
      <div class="flex gap-1 p-1 rounded-xl bg-slate-100 dark:bg-slate-800 text-xs font-bold">
        ${[['questions', L('Questions', 'الأسئلة')], ['explain', L('Explain', 'الشرح')], ['highlights', L('Highlights', 'التظليل')]].map(([k, v]) => `<button data-tab="${k}" class="flex-1 py-2 rounded-lg">${v}</button>`).join('')}</div>
      <div data-panel class="space-y-3"></div>
    </div></div>
    <div class="${CARD} mt-5">${generatorForm()}<p class="${MUTED} mt-2">${L('Questions appear under each slide.', 'الأسئلة بتظهر تحت كل شريحة.')}</p></div>`;
  const q = s => body.querySelector(s), panel = q('[data-panel]');

  const renderPanel = async () => {
    const slide = slides[index];
    body.querySelectorAll('[data-tab]').forEach(b => b.classList.toggle('bg-white', b.dataset.tab === tab));
    body.querySelectorAll('[data-tab]').forEach(b => b.classList.toggle('dark:bg-slate-900', b.dataset.tab === tab));
    panel.onclick = null;
    if (tab === 'questions') {
      panel.innerHTML = slide.questions.map(questionBlock).join('') || empty(L('No questions for this slide yet. Use Generate below.', 'لسه مفيش أسئلة للشريحة دي. استخدم زرار التوليد تحت.'));
      return wireQuestions(panel, slide.questions);
    }
    const mine = tab === 'highlights' ? card(`<h4 class="font-bold text-sm mb-2">${L('My highlight', 'التظليل بتاعي')}</h4><textarea rows="3" maxlength="4000" dir="auto" class="${INPUT}">${esc(slide.studentHighlight)}</textarea><button data-save class="${BTN} mt-2">${L('Save', 'حفظ')}</button>`) : '';
    panel.innerHTML = mine + card(`<button data-load class="${BTN}"><i class="fa-solid fa-sparkles me-2"></i>${tab === 'explain' ? L('Explain this slide', 'اشرح الشريحة') : L('Show AI highlights', 'تظليل الذكاء الاصطناعي')}</button>`);
    panel.onclick = e => {
      const button = e.target.closest('button');
      if (!button) return;
      if (button.dataset.save !== undefined) return busy(button, async () => {
        slide.studentHighlight = panel.querySelector('textarea').value;
        await put(`slides/${slide.id}/highlight`, { text: slide.studentHighlight });
        showToast(L('Saved.', 'اتحفظ.'), 'success');
        renderSlide(false);
      });
      if (button.dataset.load === undefined) return;
      busy(button, async () => {
        const language = state.profile.explanationLanguage || state.lang;
        const x = await api(`slides/${slide.id}/insight?language=${language}`);
        const box = button.parentElement;
        box.innerHTML = tab === 'explain'
          ? [[L('Simply', 'ببساطة'), x.simple], [L('In detail', 'بالتفصيل'), x.detailed], [L('Example', 'مثال'), x.example]].map(([h, v]) => `<h4 class="font-bold text-sm mt-2">${h}</h4><p class="text-sm whitespace-pre-wrap" dir="auto">${esc(v)}</p>`).join('')
          : x.highlights.map(h => `<div class="text-sm mb-3" dir="auto"><span class="${HL[h.type?.toLowerCase()] || 'hl-ai-key'}">${esc(h.text)}</span><div class="${MUTED}">${esc(h.why)}</div></div>`).join('') || '—';
      });
    };
  };

  const renderSlide = (withPanel = true) => {
    const slide = slides[index];
    state.slideNumber = slide.number;
    q('[data-counter]').textContent = `${L('Slide', 'شريحة')} ${slide.number} / ${slides.length}`;
    let html = esc(slide.text);
    const mine = esc(slide.studentHighlight?.trim());
    if (mine) html = html.includes(mine) ? html.replace(mine, `<span class="hl-student">${mine}</span>`) : html;
    q('[data-slide]').innerHTML = (image ? `<img src="${image}" alt="" class="max-w-full rounded-xl mb-3">` : '') + html;
    q('[data-thumbs]').innerHTML = slides.map((s, i) => `<button data-go="${i}" class="shrink-0 w-14 h-10 rounded-lg border text-xs font-bold ${i === index ? 'border-brand bg-brand/10 text-brand' : 'border-slate-200 dark:border-slate-700'}">${s.number}${s.questions.length ? ' •' : ''}</button>`).join('');
    if (withPanel) renderPanel();
  };

  body.addEventListener('click', e => {
    const b = e.target.closest('[data-move],[data-go],[data-tab]');
    if (!b) return;
    if (b.dataset.tab) { tab = b.dataset.tab; return renderPanel(); }
    index = b.dataset.go !== undefined ? Number(b.dataset.go) : Math.min(slides.length - 1, Math.max(0, index + Number(b.dataset.move)));
    renderSlide();
  });
  wireGenerator(body, lecture.id, () => ({}), async () => { slides = await allSlides(lecture.id); tab = 'questions'; renderSlide(); });
  renderSlide();
};
