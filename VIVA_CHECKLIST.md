# ShifaBook Viva Checklist & Feature Map

## 1. Live Demo Order
1. **Health & Swagger/API**: `GET /health` returns 200 OK.
2. **Register & Login**: Register a new patient or log in as `patient1@shifabook.test` (JWT issued with `Patient` role).
3. **AI Symptom Guide (RAG)**: Ask `"skin rash"` -> suggests **Dermatology** with `"This is not medical advice."` -> click **Find Dermatology Doctors**. Ask `"chest pain"` -> returns emergency warning without calling Gemini.
4. **Live Slot Booking (SignalR + Cache)**: Open two browser tabs on the same doctor's `SlotPickerPage`. Book a slot in Tab 1 -> slot disappears live in Tab 2. Try booking the same slot again -> HTTP 409 `"Slot just taken"`.
5. **Reminder Queue & Notifications**: Open *Notifications* -> reminder shows `Sent` (processed by `ReminderWorker`).
6. **Doctor View**: Log in as `doctor1@shifabook.test` -> confirm and complete the appointment.
7. **Admin Dashboard (PWA)**: Log in as `admin@shifabook.test` -> show summary cards, filterable table, and live SVG chart.
8. **Automated Tests**: Run `dotnet test ShifaBook.slnx` (9/9 passing).

---

## 2. Mandatory Features -> File Paths
1. **REST APIs (15 endpoints)**: `ShifaBook.Api/Controllers/` (`AuthController.cs`, `DepartmentsController.cs`, `DoctorsController.cs`, `AppointmentsController.cs`, `AdminController.cs`, `SymptomGuideController.cs`, `NotificationsController.cs`); typed clients in `ShifaBook.Shared.UI/Services/ApiClients.cs`.
2. **Data access (EF Core + Repos)**: `ShifaBook.Infrastructure/Data/AppDbContext.cs`, `Migrations/`, `ShifaBook.Infrastructure/Repositories/ClinicRepositories.cs`.
3. **Local Offline Store**: `ShifaBook.Shared.UI/Services/ILocalStore.cs`, `ShifaBook.Web/Services/BrowserStores.cs`, `ShifaBook.Shared.UI/Pages/MyAppointmentsPage.razor`.
4. **Cache**: `ShifaBook.Infrastructure/Caching/CacheService.cs` (60s absolute expiry, hit/miss logging, invalidation in `SlotService.InvalidateSlotsCache`).
5. **Queue (Outbox + Retry)**: `ShifaBook.Api/Workers/ReminderWorker.cs` (`Channel<ReminderJob>`, startup outbox requeue, 3 retries).
6. **Authentication**: `ShifaBook.Infrastructure/Auth/AuthService.cs`, `JwtTokenGenerator.cs`, `ShifaBook.Shared.UI/Services/AuthStateProvider.cs`.
7. **Real-time (SignalR)**: `ShifaBook.Api/Hubs/AppointmentHub.cs`, `ShifaBook.Shared.UI/Services/AppointmentHubClient.cs` (auto-reconnect + 5s polling fallback).
8. **AI Component (Semantic Kernel + RAG)**: `ShifaBook.Infrastructure/AI/SymptomGuideService.cs`.
9. **Containerization**: `ShifaBook.Api/Dockerfile`, `.dockerignore`.
10. **Automated Tests**: `ShifaBook.Tests/` (`SlotServiceTests.cs`, `AppointmentServiceTests.cs`, `SymptomGuideServiceTests.cs`, `AppointmentsApiTests.cs`, `SmokeTests.cs`).

---

## 3. Likely Viva Questions & Short Answers
- **Why Clean Architecture?** Keeps business rules (`Application`, `Domain`) independent of EF Core, PostgreSQL, and UI frameworks; `Shared.UI` never references `Infrastructure`.
- **How do you prevent double booking?** Two layers: server check in `AppointmentService.BookAsync` plus a database filtered unique index on `(doctor_id, slot_start) WHERE status <> 'Cancelled'`, returning HTTP 409 `"Slot just taken"`.
- **How does caching stay fresh?** `CacheService` caches doctor lists and per-doctor/per-date slots for 60s, and `SlotService.InvalidateSlotsCache` evicts the key immediately on booking or cancellation.
- **How does the reminder queue survive restarts?** Outbox pattern: booking writes a `Pending` row to `notifications` in the same DB transaction; on startup `ReminderWorker` re-enqueues all `Pending` rows and retries up to 3 times.
- **How does SignalR handle connection drops?** `AppointmentHubClient` uses `.WithAutomaticReconnect()`, and `SlotPickerPage` falls back to polling `/api/doctors/{id}/slots` every 5 seconds when disconnected.
- **How does RAG work without pgvector?** Embeddings are stored as `double precision[]` in `knowledge_documents`; `SymptomGuideService` computes cosine similarity in C#, picks the top 3 documents, and falls back to keyword matching if the Gemini key is missing or fails.
