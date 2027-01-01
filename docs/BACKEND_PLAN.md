# خطة تنفيذ الباك إند — FinalQ

**الفكرة الأساسية:** الطالب يرفع محاضرة ← تتقسم لسلايدز ← أسئلة AI تحت كل سلايد. ويقدر يعمل امتحان من كذا محاضرة أو من محاضرات السنة كلها.
المنصة **لا تقدم كورسات**. التنظيم بالفولدرات فقط.

## المعمارية (Clean Architecture)
- `FinalQ.Domain`: الكيانات والـ enums، ملف لكل نوع
- `FinalQ.Application`: `Features/<Feature>` (Service, Dtos, Validators بـ FluentValidation) و`Abstractions`
- `FinalQ.Infrastructure`: `Persistence/Configurations` (IEntityTypeConfiguration)، الأمان، التخزين، الذكاء الاصطناعي، المهام الخلفية
- `FinalQ.API`: Controllers وMiddleware وFilters، والواجهة في `wwwroot`

## مكتوب
- الحسابات والجلسات، التهيئة، الدول والجامعات والكليات والأقسام
- رفع المحاضرات (PDF, PPTX, DOCX, TXT, صور)، فولدرات، Tags، مفضلة، أرشفة، بحث
- استخراج السلايدز وتوليد الأسئلة لكل سلايد (في الخلفية)
- التدريب مع الشرح، الإبلاغ عن سؤال، الامتحانات
- Flashcards ومراجعة متباعدة، ملخصات وMind Maps وجداول وStudy Guide
- المساعد الذكي، الملاحظات، المؤقت، خطة المذاكرة، Dashboard ونقاط الضعف
- تصدير البيانات وحذف الحساب
- اختيار الجامعة والكلية عند التسجيل (قائمة بحث بجامعات مصر)
- تسجيل Google، الاشتراكات وحدود الاستخدام، مجموعات المذاكرة
- الواجهة (عربي/إنجليزي، فاتح/داكن) مربوطة بالـ API

## متبقي
- بوابة دفع إلكتروني (الاشتراك حاليًا بمراجعة يدوية)
- OCR لملفات PDF الممسوحة ضوئيًا، وقراءة الصور داخل السلايدز
- Spotting، أسئلة Matching والحسابية والرسومات
- الإشعارات، التقارير، المراجع والواجبات، مزامنة العمل دون اتصال
- Decks المشتركة، التحديات، النقاش، الألعاب، Explore
- لوحة الإدارة الكاملة، الدعم
- اختبارات آلية

## التشغيل
الواجهة تفتح من نفس عنوان الـ API. في Development قاعدة البيانات تتعمل تلقائيًا (امسح القديمة لو موجودة)، ولينكات التأكيد تظهر في الـ log لو `Smtp:Host` فاضي.
```bash
dotnet restore
dotnet user-secrets --project FinalQ.API set "Jwt:Key" "<random 32+ chars>"
dotnet user-secrets --project FinalQ.API set "Ai:ApiKey" "<Anthropic API key>"
dotnet run --project FinalQ.API
```

لعمل حساب أدمن: اجعل `IsAdmin = 1` للمستخدم في جدول `User`.

قبل الإنتاج: أضف EF migrations، وابنِ Tailwind بدل الـ CDN، واضبط `Smtp` و`Subscription:PaymentInstructions` و`App:BaseUrl`.
