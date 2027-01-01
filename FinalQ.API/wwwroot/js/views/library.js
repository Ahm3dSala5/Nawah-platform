// Upload and library. Lectures are organised in folders; there are no courses.
const fileIcon = name => ({ pdf: 'fa-file-pdf', pptx: 'fa-file-powerpoint', docx: 'fa-file-word', txt: 'fa-file-lines' }[name.split('.').pop().toLowerCase()] || 'fa-file-image');

const lectureTile = l => `
  <button onclick="openStudio('${l.id}')" class="text-start flex gap-3 p-3 rounded-xl border border-slate-200 dark:border-slate-800 hover:border-brand transition">
    <i class="fa-solid ${fileIcon(l.fileName)} text-brand dark:text-ai text-lg mt-1"></i>
    <span class="min-w-0"><span class="block text-sm font-bold truncate">${esc(l.title)}</span><span class="${MUTED}">${l.slideCount} ${L('slides', 'شريحة')} · ${esc(l.status)}</span></span>
  </button>`;

function openStudio(lectureId, slideNumber) {
  state.lectureId = lectureId;
  state.slideNumber = slideNumber || 1;
  navigate('studio');
}

views.upload = async root => {
  const folders = await api('folders');
  root.innerHTML = heading(t('uploadLecture'), L('PDF, PPTX, DOCX, TXT or an image, up to 50 MB.', 'PDF أو PPTX أو DOCX أو TXT أو صورة، لحد 50 ميجا.')) +
    card(`<form class="space-y-4">
      <input type="file" name="file" required accept=".pdf,.pptx,.docx,.txt,.png,.jpg,.jpeg" class="${INPUT}">
      <div class="grid sm:grid-cols-2 gap-3">
        <select name="folder" class="${INPUT}"><option value="">${L('No folder', 'بدون مجلد')}</option>${options(folders)}</select>
        <input name="newFolder" maxlength="100" placeholder="${L('…or a new folder name', '…أو اسم مجلد جديد')}" class="${INPUT}">
      </div>
      <button class="${BTN}">${L('Upload and analyse', 'ارفع وحلّل')}</button>
      <div class="hidden"><div class="h-2 rounded-full bg-slate-100 dark:bg-slate-800"><div class="h-2 rounded-full bg-brand transition-all" style="width:0"></div></div><p class="${MUTED} mt-2"></p></div>
    </form>`);
  const form = root.querySelector('form');
  form.onsubmit = event => {
    event.preventDefault();
    busy(form.querySelector('button'), async () => {
      const progress = form.lastElementChild, bar = progress.querySelector('div div'), text = progress.querySelector('p');
      const data = new FormData();
      data.append('file', form.file.files[0]);
      let folderId = form.folder.value;
      if (form.newFolder.value.trim()) folderId = (await post('folders', { name: form.newFolder.value.trim() })).id;
      if (folderId) data.append('folderId', folderId);
      progress.classList.remove('hidden');
      text.textContent = L('Uploading…', 'جاري الرفع…');
      bar.style.width = '30%';
      const { lecture, jobId } = await api('lectures', { method: 'POST', body: data });
      text.textContent = L('Reading the slides…', 'جاري قراءة الشرائح…');
      bar.style.width = '65%';
      await waitForJob(jobId);
      bar.style.width = '100%';
      showToast(L('Lecture is ready.', 'المحاضرة جاهزة.'), 'success');
      if (state.view === 'upload') openStudio(lecture.id);
    });
  };
};

views.library = async root => {
  const folders = await api('folders');
  root.innerHTML = heading(t('navLibrary')) + `<div class="flex flex-wrap gap-2">
      <input data-f="search" placeholder="${L('Search…', 'بحث…')}" class="${INPUT} sm:!w-64">
      <select data-f="folder" class="${INPUT} sm:!w-48"><option value="">${L('All folders', 'كل المجلدات')}</option>${options(folders)}</select>
      <label class="flex items-center gap-2 text-xs font-semibold"><input type="checkbox" data-f="favorites">${L('Favourites', 'المفضلة')}</label>
      <button data-f="deleteFolder" class="${BTN2} hidden">${L('Delete folder', 'امسح المجلد')}</button>
    </div><div class="grid md:grid-cols-2 xl:grid-cols-3 gap-3"></div>`;
  const grid = root.lastElementChild, f = k => root.querySelector(`[data-f=${k}]`);
  let latest = 0;
  const load = async () => {
    const id = ++latest;
    const q = new URLSearchParams({ search: f('search').value, favorites: f('favorites').checked });
    if (f('folder').value) q.set('folderId', f('folder').value);
    const list = await api('lectures?' + q);
    if (id !== latest) return;
    grid.innerHTML = list.map(l => card(`${lectureTile(l)}<div class="flex gap-2 mt-3">
      <button class="${BTN2}" data-fav="${l.id}" data-on="${l.isFavorite}"><i class="${l.isFavorite ? 'fa-solid text-amber-500' : 'fa-regular'} fa-star"></i></button>
      <button class="${BTN2} text-rose-600" data-del="${l.id}"><i class="fa-solid fa-trash"></i></button></div>`)).join('') || empty(L('No lectures found.', 'مفيش محاضرات.'));
  };
  f('search').oninput = () => { clearTimeout(state.search); state.search = setTimeout(() => busy(null, load), 300); };
  f('favorites').onchange = () => busy(null, load);
  f('folder').onchange = () => { f('deleteFolder').classList.toggle('hidden', !f('folder').value); busy(null, load); };
  f('deleteFolder').onclick = e => busy(e.target, async () => {
    if (!confirm(L('Delete this folder?', 'تمسح المجلد ده؟'))) return;
    await del('folders/' + f('folder').value);
    navigate('library');
  });
  grid.onclick = e => {
    const button = e.target.closest('[data-fav],[data-del]');
    if (!button) return;
    busy(button, async () => {
      if (button.dataset.fav) await patch('lectures/' + button.dataset.fav, { isFavorite: button.dataset.on !== 'true' });
      else if (confirm(L('Delete this lecture and everything generated from it?', 'تمسح المحاضرة وكل اللي اتولّد منها؟'))) await del('lectures/' + button.dataset.del);
      await load();
    });
  };
  await load();
};
