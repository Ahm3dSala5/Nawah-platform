// Upload and library. Lectures are organised in folders; there are no courses.
const UPLOAD_TYPES = ['pdf', 'pptx', 'ppt', 'odp', 'docx', 'doc', 'odt', 'rtf', 'txt', 'png', 'jpg', 'jpeg'];
const UPLOAD_LIMIT = 50 * 2 ** 20;
const extension = name => name.split('.').pop().toLowerCase();
const fileIcon = name => ['png', 'jpg', 'jpeg'].includes(extension(name)) ? 'image' : 'file';
const lectureStatus = status => ({
  Ready: badge(L('Ready', 'جاهزة'), 'ok', 'done'), Processing: badge(L('Processing', 'بتتجهز'), 'warn', 'clock'),
  Failed: badge(L('Failed', 'فشلت'), 'bad', 'alert')
}[status] || badge(L('Uploaded', 'اترفعت'), 'plain', 'upload'));

const lectureTile = l => `
  <button type="button" onclick="openStudio('${l.id}')" class="w-full text-start flex gap-3 p-3 rounded-xl border border-slate-200 dark:border-slate-800 hover:border-brand transition min-w-0">
    <span class="ds-stat">${ic(fileIcon(l.fileName))}</span>
    <span class="min-w-0 flex-1 space-y-1.5"><span class="block text-sm font-bold truncate" dir="auto">${esc(l.title)}</span>
      <span class="flex flex-wrap items-center gap-1.5">${badge(extension(l.fileName).toUpperCase())}${lectureStatus(l.status)}</span>
      <span class="block ${MUTED}">${l.slideCount} ${L('slides', 'شريحة')} · ${niceDate(l.createdAt)}</span></span>
  </button>`;

function openStudio(lectureId, slideNumber) {
  state.lectureId = lectureId;
  state.slideNumber = slideNumber || 1;
  navigate('studio');
}

function fileProblem(file) {
  if (!file) return L('Choose a file first.', 'اختار ملف الأول.');
  if (!UPLOAD_TYPES.includes(extension(file.name))) return L('This file type is not supported.', 'نوع الملف ده مش مدعوم.');
  if (file.size > UPLOAD_LIMIT) return L('The file is larger than 50 MB.', 'الملف أكبر من 50 ميجا.');
  return '';
}

views.upload = async root => {
  const [folders, lectures] = await Promise.all([api('folders'), api('lectures')]);
  const stages = [L('Choose', 'اختيار'), L('Upload', 'رفع'), L('Process', 'معالجة'), L('Ready', 'اكتمال')];
  root.innerHTML = heading(t('uploadLecture'), L('We split the file into slides, then you can study it.', 'بنقسم الملف لشرائح، وبعدها تقدر تذاكره.')) +
    card(`<form class="space-y-4" novalidate>
      <ol class="stages" aria-label="${L('Upload steps', 'مراحل الرفع')}">${stages.map(s => `<li>${s}</li>`).join('')}</ol>
      <label class="dropzone">${ic('upload')}<b>${L('Drag a file here, or click to choose', 'اسحب الملف هنا، أو دوس علشان تختار')}</b>
        <span class="${MUTED}">PDF · PowerPoint · Word · ODT/ODP · RTF · TXT · PNG · JPG — ${L('up to 50 MB', 'لحد 50 ميجا')}</span>
        <span data-chosen class="ds-badge hidden" dir="auto"></span>
        <input type="file" name="file" class="sr-only" accept="${UPLOAD_TYPES.map(x => '.' + x).join(',')}"></label>
      <div class="grid sm:grid-cols-2 gap-3">
        <label class="ds-field">${L('Folder', 'المجلد')}<select name="folder" class="${INPUT}"><option value="">${L('No folder', 'بدون مجلد')}</option>${options(folders)}</select></label>
        <label class="ds-field">${L('Or a new folder', 'أو مجلد جديد')}<input name="newFolder" maxlength="100" class="${INPUT}"></label>
      </div>
      <div data-progress class="hidden" aria-live="polite"><div class="ds-bar"><i style="width:0"></i></div><p class="${MUTED} mt-2"></p></div>
      <div data-error class="ds-alert bad hidden" role="alert"></div>
      <button class="${BTN}">${ic('upload')}<span>${L('Upload and analyse', 'ارفع وحلّل')}</span></button>
    </form>`) +
    (lectures.length ? card(section('folder', L('Uploaded lectures', 'المحاضرات المرفوعة'), `<button type="button" class="ds-btn ds-btn-ghost" onclick="navigate('library')">${L('Open library', 'افتح المكتبة')}</button>`) +
      `<div class="ds-grid">${lectures.slice(0, 6).map(lectureTile).join('')}</div>`) : '');

  const form = root.querySelector('form'), zone = form.querySelector('.dropzone'), chosen = form.querySelector('[data-chosen]');
  const progress = form.querySelector('[data-progress]'), bar = progress.querySelector('.ds-bar'), fill = bar.firstElementChild, text = progress.querySelector('p');
  const errorBox = form.querySelector('[data-error]');
  let stage = 0;
  const show = (index, failed = false) => {
    stage = index;
    form.querySelectorAll('.stages li').forEach((li, i) => li.className = i < index ? 'done' : i === index ? (failed ? 'failed' : 'now') : '');
  };
  const fail = message => { errorBox.textContent = message; errorBox.classList.toggle('hidden', !message); };
  const choose = () => {
    const file = form.file.files[0], problem = file ? fileProblem(file) : '';
    chosen.textContent = file ? `${file.name} · ${niceSize(file.size)}` : '';
    chosen.classList.toggle('hidden', !file);
    progress.classList.add('hidden');
    fail(problem);
    show(file && !problem ? 1 : 0);
  };
  show(0);
  form.file.onchange = choose;
  zone.ondragover = e => { e.preventDefault(); zone.classList.add('over'); };
  zone.ondragleave = () => zone.classList.remove('over');
  zone.ondrop = e => {
    e.preventDefault();
    zone.classList.remove('over');
    if (!e.dataTransfer.files.length) return;
    form.file.files = e.dataTransfer.files;
    choose();
  };

  form.onsubmit = event => {
    event.preventDefault();
    const file = form.file.files[0], problem = fileProblem(file);
    if (problem) return fail(problem);
    busy(form.querySelector('button'), async () => {
      fail('');
      form.file.disabled = true;
      try {
        let folderId = form.folder.value;
        const newName = form.newFolder.value.trim();
        if (newName) {
          folderId = (await post('folders', { name: newName })).id;
          form.folder.add(new Option(newName, folderId, true, true));
          form.newFolder.value = '';
        }
        const data = new FormData();
        data.append('file', file);
        if (folderId) data.append('folderId', folderId);
        progress.classList.remove('hidden');
        show(1);
        bar.classList.add('busy');
        text.textContent = L('Uploading the file…', 'جاري رفع الملف…');
        const { lecture, jobId } = await api('lectures', { method: 'POST', body: data });
        show(2);
        text.textContent = L('The file is uploaded. Reading the slides…', 'الملف اترفع. جاري قراءة الشرائح…');
        await waitForJob(jobId, job => {
          if (!job.total) return;
          bar.classList.remove('busy');
          fill.style.width = `${Math.round(job.done / job.total * 100)}%`;
          text.textContent = L(`Reading slide ${job.done} of ${job.total}…`, `جاري قراءة ${job.done} من ${job.total}…`);
        });
        bar.classList.remove('busy');
        fill.style.width = '100%';
        show(4);
        text.textContent = L('The lecture is ready.', 'المحاضرة جاهزة.');
        showToast(L('Lecture is ready.', 'المحاضرة جاهزة.'), 'success');
        if (state.view === 'upload') openStudio(lecture.id);
      } catch (e) {
        bar.classList.remove('busy');
        progress.classList.add('hidden');
        show(stage, true);
        fail(e.message);
        throw e;
      } finally {
        form.file.disabled = false;
      }
    });
  };
};

views.library = async root => {
  const folders = await api('folders');
  root.innerHTML = heading(t('navLibrary'), L('All your lectures in one place.', 'كل محاضراتك في مكان واحد.'),
    `<button type="button" class="${BTN}" onclick="navigate('upload')">${ic('upload')}${esc(t('uploadNewLecture'))}</button>`) +
    card(`<div class="flex flex-wrap gap-2 items-center">
      <input data-f="search" type="search" aria-label="${L('Search lectures', 'بحث في المحاضرات')}" placeholder="${L('Search…', 'بحث…')}" class="${INPUT} sm:!w-72">
      <select data-f="folder" aria-label="${L('Folder', 'المجلد')}" class="${INPUT} sm:!w-52"><option value="">${L('All folders', 'كل المجلدات')}</option>${options(folders)}</select>
      <label class="ds-check"><input type="checkbox" data-f="favorites">${L('Favourites only', 'المفضلة بس')}</label>
      <button type="button" data-f="deleteFolder" class="${DANGER} hidden">${ic('trash')}${L('Delete folder', 'امسح المجلد')}</button>
      <span data-f="count" class="${MUTED} ms-auto"></span>
    </div>`) + '<div class="ds-grid"></div>';
  const grid = root.lastElementChild, f = k => root.querySelector(`[data-f=${k}]`);
  let latest = 0;
  const load = async () => {
    const id = ++latest;
    const q = new URLSearchParams({ search: f('search').value, favorites: f('favorites').checked });
    if (f('folder').value) q.set('folderId', f('folder').value);
    const list = await api('lectures?' + q);
    if (id !== latest) return;
    const filtered = f('search').value || f('folder').value || f('favorites').checked;
    f('count').textContent = L(`${list.length} lectures`, `${list.length} محاضرة`);
    grid.className = list.length ? 'ds-grid' : '';
    grid.innerHTML = list.map(l => {
      const folder = folders.find(x => x.id === l.folderId);
      const star = l.isFavorite ? L('Remove from favourites', 'شيل من المفضلة') : L('Add to favourites', 'ضيف للمفضلة');
      return card(`${lectureTile(l)}<div class="flex items-center gap-1 mt-2">
        <span class="${MUTED} flex-1 truncate">${folder ? `${ic('folder')} ${esc(folder.name)} · ` : ''}${niceSize(l.sizeBytes)}</span>
        <button type="button" class="ds-btn ds-btn-ghost ds-btn-icon" data-fav="${l.id}" data-on="${l.isFavorite}" aria-pressed="${l.isFavorite}" aria-label="${star}" data-tip="${star}">${ic('star', l.isFavorite ? '!fill-amber-400 text-amber-500' : '')}</button>
        <button type="button" class="ds-btn ds-btn-ghost ds-btn-icon" data-del="${l.id}" aria-label="${L('Delete', 'مسح')}" data-tip="${L('Delete', 'مسح')}">${ic('trash')}</button></div>`);
    }).join('') || (filtered ? emptyState('search', L('No lectures match', 'مفيش محاضرات مطابقة'), L('Try other words or clear the filters.', 'جرّب كلمات تانية أو شيل الفلاتر.'))
      : emptyState('folder', L('Your library is empty', 'مكتبتك فاضية'), L('Upload a lecture to see it here.', 'ارفع محاضرة علشان تظهر هنا.'), uploadAction()));
  };
  f('search').oninput = () => { clearTimeout(state.search); state.search = setTimeout(() => busy(null, load), 300); };
  f('favorites').onchange = () => busy(null, load);
  f('folder').onchange = () => { f('deleteFolder').classList.toggle('hidden', !f('folder').value); busy(null, load); };
  f('deleteFolder').onclick = async () => {
    if (!await ask({ title: L('Delete this folder?', 'تمسح المجلد ده؟'), confirmText: L('Delete', 'امسح'), danger: true })) return;
    busy(f('deleteFolder'), async () => { await del('folders/' + f('folder').value); navigate('library'); });
  };
  grid.onclick = async e => {
    const button = e.target.closest('[data-fav],[data-del]');
    if (!button) return;
    if (button.dataset.del && !await ask({ title: L('Delete this lecture?', 'تمسح المحاضرة؟'),
      body: L('Everything generated from it is deleted too.', 'كل اللي اتولّد منها هيتمسح كمان.'), confirmText: L('Delete', 'امسح'), danger: true })) return;
    busy(button, async () => {
      if (button.dataset.fav) await patch('lectures/' + button.dataset.fav, { isFavorite: button.dataset.on !== 'true' });
      else { await del('lectures/' + button.dataset.del); showToast(L('Lecture deleted.', 'المحاضرة اتمسحت.'), 'success'); }
      await load();
    });
  };
  await load();
};
