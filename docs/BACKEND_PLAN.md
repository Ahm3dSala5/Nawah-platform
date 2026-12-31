# خطة تنفيذ الباك إند — Nawah

**الفكرة الأساسية:** الطالب يرفع محاضرة ← تتقسم لسلايدز ← أسئلة AI تحت كل سلايد. ويقدر يعمل امتحان من كذا محاضرة أو من محاضرات السنة كلها.
المنصة **لا تقدم كورسات**. التنظيم بالفولدرات فقط.

## مكتوب (لم يُختبر تشغيليًا)
- الحسابات والجلسات، التهيئة، الدول والجامعات والكليات والأقسام
- رفع المحاضرات (PDF, PPTX, DOCX, TXT, صور)، فولدرات، Tags، مفضلة، أرشفة، بحث
- استخراج السلايدز وتوليد الأسئلة لكل سلايد (في الخلفية)
- التدريب مع الشرح، الإبلاغ عن سؤال، الامتحانات
- Flashcards ومراجعة متباعدة، ملخصات وMind Maps وجداول وStudy Guide
- المساعد الذكي، الملاحظات، المؤقت، خطة المذاكرة، Dashboard ونقاط الضعف
- تصدير البيانات وحذف الحساب

## متبقي
- تسجيل Google، إرسال بريد حقيقي
- OCR لملفات PDF الممسوحة ضوئيًا، وقراءة الصور داخل السلايدز
- Spotting، أسئلة Matching والحسابية والرسومات
- الإشعارات، التقارير، المراجع والواجبات، مزامنة العمل دون اتصال
- المجموعات، Decks المشتركة، التحديات، النقاش، الألعاب، Explore
- الاشتراكات، لوحة الإدارة الكاملة، الدعم
- اختبارات آلية

## التشغيل
```bash
dotnet restore
dotnet user-secrets --project Nawah.API set "Jwt:Key" "<random 32+ chars>"
dotnet user-secrets --project Nawah.API set "Ai:ApiKey" "<Anthropic API key>"
dotnet tool install --global dotnet-ef
dotnet ef migrations add Initial -p Nawah.Infrastructure -s Nawah.API
dotnet ef database update -p Nawah.Infrastructure -s Nawah.API
dotnet run --project Nawah.API
```

لعمل حساب أدمن: اجعل `IsAdmin = 1` للمستخدم في جدول `User`.
