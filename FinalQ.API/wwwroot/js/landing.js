// Landing page behaviour: menu, active section, product tour, universities and support links.
const landing = (() => {
  let universityNames = [], showAll = false;

  const menu = open => {
    $('mobile-menu').classList.toggle('hidden', !open);
    $('menu-button').setAttribute('aria-expanded', String(open));
    $('menu-button').querySelector('use').setAttribute('href', open ? '#i-x' : '#i-menu');
  };

  const selectTab = tab => {
    for (const other of tab.parentElement.children) {
      const on = other === tab;
      other.setAttribute('aria-selected', String(on));
      other.tabIndex = on ? 0 : -1;
      $(other.getAttribute('aria-controls')).classList.toggle('hidden', !on);
    }
  };

  function renderUniversities() {
    if (!universityNames.length) return;
    const shown = showAll ? universityNames : universityNames.slice(0, 12);
    $('uni-list').innerHTML = shown.map(u => `<li>${esc(localName(u))}</li>`).join('');
    $('uni-more').textContent = showAll ? L('Show fewer', 'اعرض أقل')
      : L(`Show all ${universityNames.length}`, `اعرض الكل (${universityNames.length})`);
  }

  // Contacts appear only when site-config.js provides them.
  function applyContacts() {
    if (SITE.supportEmail) {
      document.querySelectorAll('[data-needs-support]').forEach(el => el.classList.remove('hidden'));
      document.querySelectorAll('[data-support-link]').forEach(el => {
        el.href = 'mailto:' + SITE.supportEmail;
        if (el.closest('details')) el.textContent = SITE.supportEmail;
      });
    }
    const socials = Object.entries(SITE.socials).filter(([, url]) => url);
    if (!socials.length) return;
    $('social-block').classList.remove('hidden');
    $('social-list').innerHTML = socials.map(([name, url]) =>
      `<li><a href="${esc(url)}" target="_blank" rel="noopener">${esc(name)}</a></li>`).join('');
  }

  function init() {
    $('menu-button').onclick = () => menu($('mobile-menu').classList.contains('hidden'));
    $('mobile-menu').addEventListener('click', e => { if (e.target.closest('a, button')) menu(false); });
    document.addEventListener('keydown', e => {
      if (e.key !== 'Escape') return;
      if (!$('mobile-menu').classList.contains('hidden')) { menu(false); $('menu-button').focus(); }
      else if (!$('auth-overlay').classList.contains('hidden') && $('form-onboarding').classList.contains('hidden')) backToLanding();
    });

    const tabs = document.querySelector('.tabs');
    tabs.addEventListener('click', e => { const tab = e.target.closest('.tab'); if (tab) selectTab(tab); });
    tabs.addEventListener('keydown', e => {
      const step = { ArrowRight: 1, ArrowLeft: -1 }[e.key];
      if (!step) return;
      const all = [...tabs.children];
      const next = all[(all.indexOf(document.activeElement) + (state.lang === 'ar' ? -step : step) + all.length) % all.length];
      selectTab(next);
      next.focus();
    });

    // Marks the navbar link of the section in the middle of the screen.
    const spy = new IntersectionObserver(entries => {
      for (const entry of entries.filter(e => e.isIntersecting))
        document.querySelectorAll('[data-nav-link]').forEach(a => {
          if (a.hash === '#' + entry.target.id) a.setAttribute('aria-current', 'true');
          else a.removeAttribute('aria-current');
        });
    }, { rootMargin: '-45% 0px -50% 0px' });
    document.querySelectorAll('[data-spy]').forEach(s => spy.observe(s));

    $('uni-more').onclick = () => { showAll = !showAll; renderUniversities(); };
    universities().then(list => {
      universityNames = list;
      if (list.length) $('universities').classList.remove('hidden');
      renderUniversities();
    }).catch(() => { /* the section stays hidden */ });

    applyContacts();
    document.querySelectorAll('[data-year]').forEach(el => el.textContent = new Date().getFullYear());
  }

  return { init, refresh: renderUniversities };
})();

function startUpload() {
  sessionStorage.setItem('finalq.next', 'upload');
  openAuthOverlay('register');
}
function startPro() {
  sessionStorage.setItem('finalq.next', 'account');
  openAuthOverlay('register');
}
