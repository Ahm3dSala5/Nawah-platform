// Subscription, usage, account deletion and the admin approval queue.
const usageBar = (label, used, max, unit = '') => {
  const share = max ? used / max * 100 : 100;
  return `<div class="mb-3"><div class="flex justify-between gap-2 text-sm font-semibold mb-1"><span>${label}</span><span class="flex items-center gap-2">
    ${share >= 100 ? badge(L('Limit reached', 'وصلت للحد'), 'bad', 'alert') : share >= 80 ? badge(L('Almost full', 'قرّب يخلص'), 'warn', 'info') : ''}<span dir="ltr">${used} / ${max} ${unit}</span></span></div>${meter(share)}</div>`;
};

views.account = async root => {
  const s = await api('subscription');
  const pending = state.me.isAdmin ? await api('admin/subscriptions') : [];
  const mb = b => Math.round(b / 2 ** 20), profile = state.profile;
  const info = (label, value) => `<div class="ds-row justify-between text-sm"><span class="${MUTED}">${label}</span><b class="truncate" dir="auto">${esc(value || '—')}</b></div>`;
  const steps = [L('Pay the monthly price using the instructions below.', 'ادفع قيمة الشهر بالتعليمات اللي تحت.'), L('Enter the payment reference number and send it.', 'اكتب رقم العملية وابعته.'), L('Pro starts once an admin confirms the payment.', 'الـ Pro بيبدأ لما الأدمن يأكد الدفع.')];
  root.innerHTML = heading(t('account'), L('Your details, plan and usage.', 'بياناتك وباقتك واستهلاكك.')) +
    `<div class="grid lg:grid-cols-2 gap-4 items-start"><div class="space-y-4">` +
    card(section('user', L('Your details', 'بياناتك')) + info(L('Name', 'الاسم'), state.me.fullName) + info(L('Email', 'الإيميل'), state.me.email) +
      info(L('Department / major', 'القسم / التخصص'), profile.program) + info(L('Academic year', 'السنة الدراسية'), profile.academicYear) +
      `<button type="button" class="${BTN2} mt-3" onclick="openOnboarding()">${L('Edit my university profile', 'عدّل بياناتي الجامعية')}</button>`) +
    card(section('chart', L('Plan and usage', 'الباقة والاستهلاك'), badge(s.isPro ? 'FinalQ Pro' : L('Free plan', 'الباقة المجانية'), s.isPro ? 'ok' : 'plain', s.isPro ? 'done' : 'info')) +
      `<p class="text-sm mb-4">${s.isPro ? L(`Active until ${niceDate(s.endsAt)}. It does not renew by itself.`, `شغالة لحد ${niceDate(s.endsAt)}. مش بتتجدد لوحدها.`) : L('Free limits apply. Your data is kept.', 'حدود الباقة المجانية. بياناتك محفوظة.')}</p>` +
      usageBar(L('Lectures this month', 'محاضرات الشهر'), s.lecturesUsed, s.limits.lecturesPerMonth) +
      usageBar(L('AI questions this month', 'أسئلة الشهر'), s.questionsUsed, s.limits.questionsPerMonth) +
      usageBar(L('Messages today', 'رسائل النهارده'), s.messagesUsed, s.limits.messagesPerDay) +
      usageBar(L('Storage', 'المساحة'), mb(s.storageUsed), mb(s.limits.storageBytes), 'MB') +
      `<p class="${MUTED}">${L('Slides per file', 'شرائح لكل ملف')}: ${s.limits.slidesPerFile}</p>`) +
    '</div><div class="space-y-4">' +
    card(section('card', s.isPro ? L('Renew Pro', 'جدّد الـ Pro') : L('Subscribe to Pro', 'اشترك في Pro')) +
      `<p class="mb-3"><b class="text-2xl font-extrabold" dir="ltr">${s.priceEgp}</b> <span class="${MUTED}">${L('EGP for one month', 'جنيه لمدة شهر')}</span></p>` +
      (s.pendingReview
        ? `<div class="ds-alert warn" role="status">${ic('clock')}<div><b>${L('Your payment is being reviewed', 'الدفع بتاعك قيد المراجعة')}</b><p>${L('You will see Pro here once it is confirmed.', 'هتلاقي الـ Pro هنا لما يتأكد.')}</p></div></div>`
        : `<ol class="space-y-2 mb-3">${steps.map((x, i) => `<li class="flex gap-2 text-sm">${badge(String(i + 1))}<span>${x}</span></li>`).join('')}</ol>
          ${s.paymentInstructions ? `<div class="ds-alert mb-3">${ic('info')}<span class="whitespace-pre-wrap" dir="auto">${esc(s.paymentInstructions)}</span></div>` : ''}
          <form data-pay class="space-y-2"><label class="ds-field">${L('Payment reference number', 'رقم العملية')}<input required maxlength="100" class="${INPUT}" dir="ltr"></label>
          <button class="${BTN}">${ic('send', 'flip')}${L('Send for review', 'ابعت للمراجعة')}</button><div data-pay-error class="ds-alert bad hidden" role="alert"></div></form>`)) +
    (state.me.isAdmin ? card(section('shield', L('Payments to review', 'مدفوعات للمراجعة'), badge(String(pending.length), 'plain')) + (pending.map(p => `<div class="ds-row flex-wrap text-sm"><span class="flex-1 min-w-0 truncate">${esc(p.email)} · <b>${esc(p.paymentReference)}</b></span><button type="button" class="${BTN2}" data-id="${p.id}" data-act="approve">${ic('check')}${L('Approve', 'قبول')}</button><button type="button" class="${DANGER}" data-id="${p.id}" data-act="reject">${ic('x')}${L('Reject', 'رفض')}</button></div>`).join('') || `<p class="${MUTED}">${L('Nothing waiting.', 'مفيش حاجة مستنية.')}</p>`)) : '') +
    card(section('trash', L('Delete account', 'مسح الحساب')) + `<p class="${MUTED} mb-3">${L('Removes your account, lectures and results. This cannot be undone.', 'بيمسح حسابك ومحاضراتك ونتايجك. مفيش رجوع.')}</p>
      <form data-delete class="flex flex-wrap gap-2 items-end"><label class="ds-field flex-1">${t('password')}<input type="password" required autocomplete="current-password" class="${INPUT}" dir="ltr"></label><button class="${DANGER}">${L('Delete', 'امسح')}</button></form>`) +
    '</div></div>';

  const pay = root.querySelector('[data-pay]');
  if (pay) pay.onsubmit = e => {
    e.preventDefault();
    const errorBox = pay.querySelector('[data-pay-error]');
    errorBox.classList.add('hidden');
    busy(pay.querySelector('button'), async () => {
      try { await post('subscription', { paymentReference: pay.querySelector('input').value.trim() }); }
      catch (error) { errorBox.textContent = error.message; errorBox.classList.remove('hidden'); throw error; }
      showToast(L('Payment reference sent for review.', 'رقم العملية اتبعت للمراجعة.'), 'success');
      navigate('account');
    });
  };
  const remove = root.querySelector('[data-delete]');
  remove.onsubmit = async e => {
    e.preventDefault();
    if (!await ask({ title: L('Delete your account?', 'تمسح حسابك؟'), body: L('This removes all your data.', 'ده هيمسح كل بياناتك.'), confirmText: L('Delete account', 'امسح الحساب'), danger: true })) return;
    busy(remove.querySelector('button'), async () => {
      await del('me', { password: remove.querySelector('input').value });
      localStorage.removeItem(RETURNING_KEY);
      signOut();
    });
  };
  root.onclick = e => {
    const b = e.target.closest('[data-act]');
    if (b) busy(b, async () => {
      await post(`admin/subscriptions/${b.dataset.id}/${b.dataset.act}`);
      showToast(L('Saved.', 'اتحفظ.'), 'success');
      navigate('account');
    });
  };
};
