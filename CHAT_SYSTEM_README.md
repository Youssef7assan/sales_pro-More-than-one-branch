# نظام الدردشة - Pharaonic Chat System

## نظرة عامة
تم تطوير نظام دردشة متكامل مع حالة الرسائل (Message Status) باستخدام SignalR و ASP.NET Core. يدعم النظام المحادثات الخاصة والجماعية مع إمكانية إرسال الملفات والصور.

## الميزات الرئيسية

### 🔄 الدردشة المباشرة
- اتصال مباشر باستخدام SignalR
- إرسال واستقبال الرسائل في الوقت الفعلي
- مؤشرات الكتابة (Typing Indicators)
- حالة الاتصال (Online/Offline Status)

### 📱 أنواع المحادثات
- **محادثات خاصة**: بين مستخدمين اثنين
- **محادثات جماعية**: مع إمكانية إدارة المشاركين
- **أدوار المشاركين**: مالك، مدير، عضو

### 📊 حالة الرسائل
- **مرسل** (✓): تم إرسال الرسالة
- **وصل** (✓✓): تم تسليم الرسالة للمستقبل
- **مقروء** (✓✓): تم قراءة الرسالة (باللون الأزرق)

### 📎 المرفقات
- رفع الصور والملفات
- دعم أنواع ملفات متعددة
- عرض حجم الملف ونوعه

## هيكل قاعدة البيانات

### الجداول الرئيسية

#### 1. Conversations
```sql
- Id (PK)
- Title (nullable, للمحادثات الجماعية)
- IsGroup (bit)
- CreatedBy (FK -> AspNetUsers)
- CreatedAt (datetime)
```

#### 2. ConversationParticipants
```sql
- Id (PK)
- ConversationId (FK -> Conversations)
- UserId (FK -> AspNetUsers)
- Role (owner, admin, member)
- JoinedAt (datetime)
- IsMuted (bit)
```

#### 3. Messages
```sql
- Id (PK)
- ConversationId (FK -> Conversations)
- SenderId (FK -> AspNetUsers)
- Body (text, nullable)
- MessageType (text, image, voice, file)
- SentAt (datetime)
- EditedAt (datetime, nullable)
- DeletedAt (datetime, nullable)
```

#### 4. MessageAttachments
```sql
- Id (PK)
- MessageId (FK -> Messages)
- FileUrl (string)
- FileName (string)
- FileSize (long)
- ContentType (string)
```

#### 5. MessageStatuses
```sql
- Id (PK)
- MessageId (FK -> Messages)
- UserId (FK -> AspNetUsers)
- Status (sent, delivered, read)
- StatusAt (datetime)
```

## الملفات المضافة

### Backend Files
```
Sales_pro/
├── Models/
│   ├── Conversation.cs
│   ├── ConversationParticipant.cs
│   ├── Message.cs
│   ├── MessageAttachment.cs
│   ├── MessageStatus.cs
│   └── ViewModels/
│       └── ChatViewModels.cs
├── Services/
│   ├── IChatService.cs
│   └── ChatService.cs
├── Hubs/
│   └── ChatHub.cs
├── Controllers/
│   ├── ChatController.cs
│   └── Api/
│       └── ChatController.cs
└── Migrations/
    └── 20241220000000_AddChatSystem.cs
```

### Frontend Files
```
Sales_pro/
├── Views/
│   └── Chat/
│       ├── Index.cshtml
│       └── Conversation.cshtml
└── wwwroot/
    └── js/
        └── chat.js
```

## API Endpoints

### Conversations
- `POST /api/chat/conversations` - إنشاء محادثة جديدة
- `GET /api/chat/conversations` - الحصول على محادثات المستخدم
- `GET /api/chat/conversations/{id}` - الحصول على محادثة محددة
- `GET /api/chat/conversations/{id}/participants` - الحصول على المشاركين

### Messages
- `GET /api/chat/conversations/{id}/messages` - الحصول على الرسائل
- `POST /api/chat/conversations/{id}/messages` - إرسال رسالة
- `POST /api/chat/messages/{id}/read` - تحديد الرسالة كمقروءة
- `POST /api/chat/messages/{id}/delivered` - تحديد الرسالة كمسلمة

### Attachments
- `POST /api/chat/messages/{id}/attachments` - رفع مرفقات

## SignalR Hub Events

### Client to Server
- `JoinConversation(conversationId)` - الانضمام لمحادثة
- `LeaveConversation(conversationId)` - مغادرة محادثة
- `SendMessage(conversationId, body, messageType)` - إرسال رسالة
- `MarkAsRead(messageId)` - تحديد كمقروءة
- `MarkAsDelivered(messageId)` - تحديد كمسلمة
- `StartTyping(conversationId)` - بدء الكتابة
- `StopTyping(conversationId)` - توقف الكتابة

### Server to Client
- `ReceiveMessage(message)` - استقبال رسالة جديدة
- `UserTyping(userId, conversationId)` - مستخدم يكتب
- `UserStoppedTyping(userId, conversationId)` - توقف المستخدم عن الكتابة
- `MessageDelivered(messageId, userId)` - تم تسليم الرسالة
- `MessageRead(messageId, userId)` - تم قراءة الرسالة
- `UserOnline(userId)` - مستخدم متصل
- `UserOffline(userId)` - مستخدم غير متصل

## التثبيت والتشغيل

### 1. تشغيل Migration
```bash
dotnet ef database update
```

### 2. التأكد من إضافة SignalR
تم إضافة SignalR في `Program.cs`:
```csharp
builder.Services.AddSignalR();
app.MapHub<ChatHub>("/chathub");
```

### 3. إضافة Chat Service
تم تسجيل الخدمة في `Program.cs`:
```csharp
builder.Services.AddScoped<IChatService, ChatService>();
```

### 4. إضافة رابط الدردشة
تم إضافة رابط الدردشة في القائمة الجانبية في `_Layout.cshtml`

## الاستخدام

### 1. الوصول للدردشة
- اضغط على "الدردشة" في القائمة الجانبية
- أو اذهب مباشرة إلى `/Chat`

### 2. إنشاء محادثة جديدة
- اضغط على "محادثة جديدة"
- اختر نوع المحادثة (خاصة أو جماعية)
- أضف المشاركين
- اضغط "إنشاء المحادثة"

### 3. إرسال الرسائل
- اختر محادثة من القائمة
- اكتب رسالتك في المربع السفلي
- اضغط Enter أو زر الإرسال

### 4. رفع الملفات
- اضغط على أيقونة المرفق (📎)
- اختر نوع الملف (صور أو ملفات)
- اختر الملفات المطلوبة

## الأمان

### 1. المصادقة
- جميع العمليات تتطلب تسجيل دخول
- استخدام ASP.NET Core Identity

### 2. التفويض
- التحقق من مشاركة المستخدم في المحادثة
- منع الوصول للمحادثات غير المصرح بها

### 3. التحقق من البيانات
- التحقق من صحة البيانات المدخلة
- تحديد حجم الملفات المسموح بها
- تنظيف HTML في الرسائل

## الأداء

### 1. تحسين قاعدة البيانات
- فهارس على الأعمدة المستخدمة بكثرة
- Pagination للرسائل القديمة
- حذف منطقي للرسائل

### 2. تحسين SignalR
- إعادة الاتصال التلقائي
- معالجة الأخطاء
- إدارة الاتصالات

### 3. تحسين الواجهة
- تحميل تدريجي للرسائل
- تحديث الحالة في الوقت الفعلي
- واجهة مستخدم سريعة الاستجابة

## استكشاف الأخطاء

### 1. مشاكل الاتصال
- تحقق من إعدادات SignalR
- تأكد من تشغيل الخادم
- تحقق من إعدادات الشبكة

### 2. مشاكل قاعدة البيانات
- تحقق من Migration
- تأكد من صحة الاتصال
- تحقق من الصلاحيات

### 3. مشاكل الواجهة
- تحقق من ملفات JavaScript
- تأكد من تحميل SignalR
- تحقق من console للأخطاء

## التطوير المستقبلي

### 1. ميزات إضافية
- إشعارات الدفع
- البحث في الرسائل
- النسخ الاحتياطي
- التشفير

### 2. تحسينات الأداء
- Redis للتخزين المؤقت
- CDN للملفات
- ضغط البيانات

### 3. ميزات متقدمة
- المكالمات الصوتية
- المكالمات المرئية
- مشاركة الشاشة
- البوتات

## الدعم

للحصول على الدعم أو الإبلاغ عن مشاكل:
1. تحقق من ملفات السجل
2. راجع هذا الدليل
3. اتصل بفريق التطوير

---

**تم تطوير نظام الدردشة بواسطة فريق Pharaonic Pro** 🚀
