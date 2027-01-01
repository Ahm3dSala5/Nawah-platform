// Dashboard, weak concepts and analytics.
const stat = (value, label) =>
  `<div class="bg-white/15 backdrop-blur rounded-xl p-3.5 text-center min-w-[115px]"><div class="text-2xl font-extrabold">${esc(value)}</div><div class="text-[11px] text-indigo-100">${esc(label)}</div></div>`;

const weekChart = week => {
  const max = Math.max(1, ...week.map(d => d.questions));
  return `<div class="flex items-end gap-2 h-36">${week.map(d => `
    <div class="flex-1 h-full flex flex-col justify-end items-center gap-1" title="${esc(d.date)}">
      <span class="text-[10px] font-bold">${d.questions}</span>
      <div class="w-full rounded-t-lg bg-gradient-to-t from-brand to-ai" style="height:${Math.round(d.questions / max * 100)}px"></div>
      <span class="text-[10px] text-slate-400">${esc(d.date.slice(5))}</span>
    </div>`).join('')}</div>`;
};

views.dashboard = async root => {
  const [d, lectures] = await Promise.all([api('dashboard?today=' + localDate()), api('lectures')]);
  $('weak-badge').textContent = d.weakTopics.length || '';
  const name = state.me.fullName.split(' ')[0];
  root.innerHTML = `
    <div class="rounded-2xl bg-gradient-to-br from-brand via-brand to-ai text-white p-6 sm:p-8 shadow-lg flex flex-col lg:flex-row lg:items-center justify-between gap-6">
      <div class="space-y-3 max-w-2xl">
        <h2 class="text-2xl sm:text-3xl font-extrabold">${esc(L(`Welcome back, ${name}!`, `أهلاً بيك تاني يا ${name}!`))}</h2>
        <p class="text-indigo-100 text-sm">${esc(t('heroSteps'))}</p>
        <div class="flex flex-wrap gap-3 pt-2">
          <button onclick="navigate('upload')" class="px-5 py-2.5 rounded-xl bg-white text-brand font-bold text-sm"><i class="fa-solid fa-cloud-arrow-up me-2"></i>${esc(t('uploadNewLecture'))}</button>
          ${d.continueLectureId ? `<button onclick="openStudio('${d.continueLectureId}')" class="px-5 py-2.5 rounded-xl bg-white/15 border border-white/25 font-semibold text-sm"><i class="fa-solid fa-play me-2"></i>${L('Continue studying', 'كمّل مذاكرة')}</button>` : ''}
        </div>
      </div>
      <div class="grid grid-cols-2 gap-3 shrink-0">
        ${stat(d.lectures, L('Lectures', 'المحاضرات'))}${stat(d.accuracy == null ? '—' : d.accuracy + '%', L('Accuracy', 'الدقة'))}
        ${stat(d.questionsSolved, L('Questions solved', 'أسئلة محلولة'))}${stat(d.streakDays + ' 🔥', L('Day streak', 'أيام متتالية'))}
      </div>
    </div>
    <div class="grid grid-cols-1 lg:grid-cols-3 gap-5">
      ${card(`<div class="flex justify-between mb-3"><h3 class="font-bold">${L('Recent lectures', 'آخر المحاضرات')}</h3><button onclick="navigate('library')" class="text-xs font-semibold text-brand dark:text-ai">${L('View all', 'عرض الكل')}</button></div>
        <div class="grid sm:grid-cols-2 gap-3">${lectures.slice(0, 4).map(lectureTile).join('') || `<p class="${MUTED}">${L('Upload your first lecture to start.', 'ارفع أول محاضرة عشان تبدأ.')}</p>`}</div>`, 'lg:col-span-2')}
      ${card(`<h3 class="font-bold mb-3">${L("Today's plan", 'خطة النهارده')}</h3>
        ${d.today.map(x => `<div class="text-sm py-1.5 ${x.doneAt ? 'line-through text-slate-400' : ''}">• ${esc(x.title)}</div>`).join('') || `<p class="${MUTED}">${L('Nothing planned.', 'مفيش مهام.')}</p>`}
        <p class="${MUTED} mt-3">${L(`${d.dueFlashcards} flashcards due · ${d.studyMinutes} study minutes`, `${d.dueFlashcards} كارت للمراجعة · ${d.studyMinutes} دقيقة مذاكرة`)}</p>`)}
    </div>`;
};

views.revision = async root => {
  const items = await api('progress/weak-concepts');
  $('weak-badge').textContent = items.length || '';
  root.innerHTML = heading(t('navRevision'), L('Built from the questions you missed.', 'مبنية على الأسئلة اللي غلطت فيها.')) +
    (items.map(w => card(`<div class="flex flex-wrap justify-between gap-3">
      <div><div class="font-bold">${esc(w.topic)}</div><div class="${MUTED}">${esc(w.lectureTitle)} · ${L('Slide', 'شريحة')} ${w.slideNumber} · ${L('missed', 'غلطت')} ${w.missed}</div><p class="text-sm mt-2">${esc(w.tip)}</p></div>
      <button class="${BTN} self-start" onclick="openStudio('${w.lectureId}', ${w.slideNumber})">${L('Review slide', 'راجع الشريحة')}</button></div>`)).join('') ||
      empty(L('No weak concepts yet. Solve some questions first.', 'لسه مفيش نقاط ضعف. حل شوية أسئلة الأول.')));
};

views.analytics = async root => {
  const a = await api('progress/analytics');
  const box = (v, l) => card(`<div class="text-2xl font-extrabold text-brand dark:text-ai">${esc(v)}</div><div class="${MUTED}">${l}</div>`, 'text-center');
  root.innerHTML = heading(t('navAnalytics')) + `<div class="grid grid-cols-2 lg:grid-cols-4 gap-3">
    ${box(a.answered, L('Answered', 'إجابات'))}${box(a.accuracy == null ? '—' : a.accuracy + '%', L('Accuracy', 'الدقة'))}
    ${box(a.slides, L('Slides', 'شرائح'))}${box(a.weekStudyHours, L('Hours this week', 'ساعات الأسبوع'))}</div>
    ${card(`<h3 class="font-bold mb-4">${L('Questions in the last week', 'الأسئلة في آخر أسبوع')}</h3>${weekChart(a.week)}`)}
    ${card(`<h3 class="font-bold mb-3">${L('Accuracy by topic', 'الدقة حسب الموضوع')}</h3>${a.topics.map(x => `
      <div class="mb-3"><div class="flex justify-between text-xs font-semibold mb-1"><span>${esc(x.topic)}</span><span>${x.accuracy}% (${x.attempts})</span></div>
      <div class="h-2 rounded-full bg-slate-100 dark:bg-slate-800"><div class="h-2 rounded-full bg-brand" style="width:${x.accuracy}%"></div></div></div>`).join('') || `<p class="${MUTED}">—</p>`}`)}`;
};
