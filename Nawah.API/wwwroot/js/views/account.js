// Subscription, usage, account deletion and the admin approval queue.
views.account = async root => {
  const s = await api('subscription');
  const pending = state.me.isAdmin ? await api('admin/subscriptions') : [];
  const mb = b => Math.round(b / 2 ** 20);
  const bar = (label, used, max) => `<div class="mb-3"><div class="flex justify-between text-xs font-semibold mb-1"><span>${label}</span><span>${used} / ${max}</span></div><div class="h-2 rounded-full bg-slate-100 dark:bg-slate-800"><div class="h-2 rounded-full bg-brand" style="width:${Math.min(100, used / max * 100)}%"></div></div></div>`;
  root.innerHTML = heading(t('account'), `${state.me.fullName} · ${state.me.email}`) +
    card(`<div class="flex justify-between mb-4"><b>${s.isPro ? 'EduSphere AI Pro' : L('Free plan', 'الباقة المجانية')}</b><span class="${MUTED}">${s.isPro ? L('Until', 'لحد') + ' ' + esc(s.endsAt.slice(0, 10)) : ''}</span></div>
      ${bar(L('Lectures this month', 'محاضرات الشهر'), s.lecturesUsed, s.limits.lecturesPerMonth)}
      ${bar(L('AI questions this month', 'أسئلة الشهر'), s.questionsUsed, s.limits.questionsPerMonth)}
      ${bar(L('Messages today', 'رسائل النهارده'), s.messagesUsed, s.limits.messagesPerDay)}
      ${bar(L('Storage (MB)', 'المساحة (ميجا)'), mb(s.storageUsed), mb(s.limits.storageBytes))}
      <button class="${BTN2}" onclick="openOnboarding()">${L('Edit my university profile', 'عدّل بياناتي الجامعية')}</button>`) +
    card(s.pendingReview ? `<p class="text-sm font-semibold text-amber-600">${L('Your payment is being reviewed.', 'الدفع بتاعك قيد المراجعة.')}</p>`
      : `<h3 class="font-bold mb-1">${s.isPro ? L('Renew', 'جدّد') : L('Subscribe', 'اشترك')} · ${s.priceEgp} ${L('EGP / month', 'جنيه شهرياً')}</h3><p class="text-sm mb-3" dir="auto">${esc(s.paymentInstructions)}</p>
        <form data-pay class="flex gap-2"><input required maxlength="100" placeholder="${L('Payment reference number', 'رقم العملية')}" class="${INPUT}"><button class="${BTN}">${L('Send', 'ابعت')}</button></form>`) +
    (state.me.isAdmin ? card(`<h3 class="font-bold mb-2">${L('Payments to review', 'مدفوعات للمراجعة')}</h3>${pending.map(p => `<div class="flex flex-wrap gap-2 items-center py-2 text-sm"><span class="flex-1">${esc(p.email)} · <b>${esc(p.paymentReference)}</b></span><button class="${BTN2}" data-id="${p.id}" data-act="approve">${L('Approve', 'قبول')}</button><button class="${BTN2}" data-id="${p.id}" data-act="reject">${L('Reject', 'رفض')}</button></div>`).join('') || `<p class="${MUTED}">—</p>`}`) : '') +
    card(`<h3 class="font-bold text-rose-600 mb-2">${L('Delete account', 'مسح الحساب')}</h3><form data-delete class="flex gap-2"><input type="password" required autocomplete="current-password" placeholder="${t('password')}" class="${INPUT}"><button class="${BTN2} text-rose-600">${L('Delete', 'امسح')}</button></form>`);
  const pay = root.querySelector('[data-pay]');
  if (pay) pay.onsubmit = e => {
    e.preventDefault();
    busy(pay.querySelector('button'), async () => { await post('subscription', { paymentReference: pay.querySelector('input').value.trim() }); navigate('account'); });
  };
  const remove = root.querySelector('[data-delete]');
  remove.onsubmit = e => {
    e.preventDefault();
    if (!confirm(L('This removes all your data. Continue?', 'ده هيمسح كل بياناتك. تكمّل؟'))) return;
    busy(remove.querySelector('button'), async () => {
      await del('me', { password: remove.querySelector('input').value });
      localStorage.removeItem(RETURNING_KEY);
      signOut();
    });
  };
  root.onclick = e => {
    const b = e.target.closest('[data-act]');
    if (b) busy(b, async () => { await post(`admin/subscriptions/${b.dataset.id}/${b.dataset.act}`); navigate('account'); });
  };
};
