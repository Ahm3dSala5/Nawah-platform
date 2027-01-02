// Dashboard, weak concepts and analytics. Every number shown here comes from the API.
const statCard = (icon, value, label) =>
  card(`<div class="ds-stat">${ic(icon)}<div><b dir="ltr">${esc(value)}</b><span>${esc(label)}</span></div></div>`);
const percent = value => value == null ? '—' : value + '%';
const meter = value => `<div class="ds-bar" role="presentation"><i style="width:${Math.max(0, Math.min(100, value))}%"></i></div>`;
const level = accuracy => accuracy < 50 ? badge(L('Needs work', 'محتاج شغل'), 'bad', 'alert')
  : accuracy < 75 ? badge(L('Getting there', 'بيتحسن'), 'warn', 'clock') : badge(L('Good', 'كويس'), 'ok', 'done');

const topicRow = x => `<div class="py-2"><div class="flex justify-between gap-2 text-sm font-semibold mb-1.5"><span dir="auto" class="min-w-0 truncate">${esc(x.topic)}</span>
  <span class="flex items-center gap-2 shrink-0">${level(x.accuracy)}<span dir="ltr">${x.accuracy}%</span></span></div>${meter(x.accuracy)}
  <div class="${MUTED} mt-1">${L(`${x.attempts} answers`, `${x.attempts} إجابة`)}</div></div>`;

views.dashboard = async root => {
  const [d, lectures] = await Promise.all([api('dashboard?today=' + localDate()), api('lectures')]);
  $('weak-badge').textContent = d.weakTopics.length || '';
  const name = state.me.fullName.split(' ')[0];
  const quick = (view, icon, label) => `<button type="button" class="${BTN2}" onclick="navigate('${view}')">${ic(icon)}${esc(label)}</button>`;
  root.innerHTML =
    heading(L(`Welcome back, ${name}`, `أهلاً بيك تاني يا ${name}`),
      L(`${d.dueFlashcards} flashcards due · ${d.studyMinutes} study minutes`, `${d.dueFlashcards} كارت للمراجعة · ${d.studyMinutes} دقيقة مذاكرة`),
      d.continueLectureId ? `<button type="button" class="${BTN}" onclick="openStudio('${d.continueLectureId}')">${ic('play', 'flip')}${L('Continue studying', 'كمّل مذاكرة')}</button>`
        : `<button type="button" class="${BTN}" onclick="navigate('upload')">${ic('upload')}${esc(t('uploadNewLecture'))}</button>`) +
    `<div class="ds-stats">${statCard('book-open-text', d.lectures, L('Lectures', 'المحاضرات'))}${statCard('target', percent(d.accuracy), L('Accuracy', 'الدقة'))}
      ${statCard('file-question', d.questionsSolved, L('Questions solved', 'أسئلة محلولة'))}${statCard('flame', d.streakDays, L('Day streak', 'أيام متتالية'))}</div>
    <div class="flex flex-wrap gap-2">${quick('practice', 'clipboard-check', L('Take an exam', 'امتحن نفسك'))}${quick('flashcards', 'layers', L('Review cards', 'راجع الكروت'))}${quick('assistant', 'bot', L('Ask the assistant', 'اسأل المساعد'))}</div>
    <div class="grid grid-cols-1 lg:grid-cols-3 gap-4 items-start">
      <div class="lg:col-span-2 space-y-4">
        ${lectures.length
          ? card(section('folder', L('Recent lectures', 'آخر المحاضرات'), `<button type="button" class="ds-btn ds-btn-ghost" onclick="navigate('library')">${L('View all', 'عرض الكل')}</button>`) +
              `<div class="grid sm:grid-cols-2 gap-3">${lectures.slice(0, 4).map(lectureTile).join('')}</div>`)
          : emptyState('upload', L('No lectures yet', 'لسه مفيش محاضرات'), L('Upload your first lecture to get explanations and questions.', 'ارفع أول محاضرة علشان يطلعلك الشرح والأسئلة.'), uploadAction())}
        ${d.weakTopics.length ? card(section('target', L('Topics to revise', 'مواضيع تراجعها'), `<button type="button" class="ds-btn ds-btn-ghost" onclick="navigate('revision')">${L('Review', 'راجع')}</button>`) + d.weakTopics.slice(0, 4).map(topicRow).join('')) : ''}
      </div>
      ${card(section('calendar', L("Today's plan", 'خطة النهارده'), `<button type="button" class="ds-btn ds-btn-ghost" onclick="navigate('planner')">${L('Open', 'افتح')}</button>`) +
        (d.today.map(x => `<div class="ds-row text-sm">${ic(x.doneAt ? 'done' : 'clock')}<span class="flex-1 ${x.doneAt ? 'line-through' : ''}" dir="auto">${esc(x.title)}</span>${x.doneAt ? badge(L('Done', 'خلص'), 'ok') : ''}</div>`).join('')
          || `<p class="${MUTED}">${L('Nothing planned for today.', 'مفيش مهام النهارده.')}</p>`))}
    </div>`;
};

views.revision = async root => {
  const items = await api('progress/weak-concepts');
  $('weak-badge').textContent = items.length || '';
  const groups = Object.values(items.reduce((all, w) => ((all[w.lectureId] ??= []).push(w), all), {}));
  const most = Math.max(1, ...items.map(w => w.missed));
  root.innerHTML = heading(t('navRevision'), L('Built from the questions you missed, grouped by lecture.', 'مبنية على الأسئلة اللي غلطت فيها، ومترتبة حسب المحاضرة.')) +
    (groups.map(list => card(section('book-open-text', list[0].lectureTitle, badge(L(`${list.length} concepts`, `${list.length} مفهوم`), 'plain')) +
      list.sort((a, b) => b.missed - a.missed).map(w => `<div class="ds-row flex-wrap">
        <div class="flex-1 min-w-[14rem]"><div class="flex flex-wrap items-center gap-2"><b dir="auto">${esc(w.topic)}</b>
          ${badge(L(`Missed ${w.missed}×`, `غلطت ${w.missed} مرة`), w.missed === most && most > 1 ? 'bad' : 'warn', 'alert')}
          ${badge(`${L('Slide', 'شريحة')} ${w.slideNumber}`, 'plain')}</div><p class="text-sm mt-1.5" dir="auto">${esc(w.tip)}</p></div>
        <button type="button" class="${BTN2}" onclick="openStudio('${w.lectureId}', ${w.slideNumber})">${L('Review slide', 'راجع الشريحة')}${ic('arrow', 'flip')}</button></div>`).join(''))).join('') ||
      emptyState('target', L('No weak concepts yet', 'لسه مفيش نقاط ضعف'), L('Solve some questions and the ones you miss will show up here.', 'حل شوية أسئلة، واللي تغلط فيه هيظهر هنا.'),
        `<button type="button" class="${BTN} mt-2" onclick="navigate('practice')">${L('Start practising', 'ابدأ تدريب')}</button>`));
};

// A labelled bar chart: questions answered per day.
const weekChart = week => {
  const max = Math.max(1, ...week.map(d => d.questions));
  return `<figure dir="ltr"><div class="chart"><div class="chart-y" aria-hidden="true"><span>${max}</span><span>${Math.round(max / 2)}</span><span>0</span></div>
    <div class="chart-plot">${week.map(d => `<div title="${esc(d.date)}: ${d.questions}"><span>${d.questions}</span><i style="height:${Math.round(d.questions / max * 85)}%"></i></div>`).join('')}</div>
    <div class="chart-x">${week.map(d => `<span>${esc(d.date.slice(5))}</span>`).join('')}</div></div>
    <figcaption class="${MUTED} mt-2" dir="auto">${L('Vertical: questions answered. Horizontal: day (month-day).', 'الرأسي: عدد الأسئلة المجابة. الأفقي: اليوم (شهر-يوم).')}</figcaption></figure>`;
};

views.analytics = async root => {
  const a = await api('progress/analytics');
  root.innerHTML = heading(t('navAnalytics'), L('Based on your own answers and study sessions.', 'مبنية على إجاباتك وجلسات مذاكرتك.')) +
    `<div class="ds-stats">${statCard('file-question', a.answered, L('Answered', 'إجابات'))}${statCard('target', percent(a.accuracy), L('Accuracy', 'الدقة'))}
      ${statCard('book-open-text', a.slides, L('Slides', 'شرائح'))}${statCard('clock', a.weekStudyHours, L('Hours this week', 'ساعات الأسبوع'))}</div>` +
    (a.answered ? `<div class="grid lg:grid-cols-2 gap-4 items-start">
      ${card(section('chart', L('Questions in the last week', 'الأسئلة في آخر أسبوع')) + weekChart(a.week))}
      ${card(section('target', L('Accuracy by topic', 'الدقة حسب الموضوع')) + (a.topics.map(topicRow).join('') || `<p class="${MUTED}">—</p>`))}</div>`
      : emptyState('chart', L('No data yet', 'لسه مفيش بيانات'), L('Charts appear after you answer your first questions.', 'الرسوم هتظهر بعد ما تجاوب أول أسئلة.')));
};
