# ShifaBook

Clinic Appointment Booking System with Live Slot Updates and an AI Symptom Guide.

## Tech Stack
- **.NET 10** (C#, ASP.NET Core Web API, Blazor WebAssembly PWA, Razor Class Library, .NET MAUI Blazor Hybrid)
- **Database**: PostgreSQL on Supabase (EF Core Code-First with Npgsql) + SQLite / localStorage on device
- **Auth**: ASP.NET Core Identity + JWT Bearer Tokens (`Patient`, `Doctor`, `Admin`)
- **Real-time**: SignalR (`/hubs/appointments`) with 5-second polling fallback
- **Queue**: `Channel<ReminderJob>` + `ReminderWorker : BackgroundService` (outbox + 3 retries)
- **Cache**: `CacheService` over `IMemoryCache` (60s expiry + invalidation)
- **AI**: Semantic Kernel + Google Gemini (`Microsoft.SemanticKernel.Connectors.Google`) with RAG cosine similarity and keyword fallback
- **Container**: Multi-stage `Dockerfile` for `ShifaBook.Api`
- **Tests**: xUnit + `WebApplicationFactory` (SQLite in-memory)

## Environment Variables & Secrets
Never commit real secrets. Set these via environment variables or `dotnet user-secrets` for `ShifaBook.Api`:

- `ConnectionStrings__Default`: PostgreSQL connection string (Supabase)
- `Jwt__Key`: JWT signing key (minimum 32 characters)
- `Jwt__Issuer`: `ShifaBook` (default)
- `Jwt__Audience`: `ShifaBook.Clients` (default)
- `Gemini__ApiKey`: Google Gemini API key (optional; falls back to keyword matching if omitted)
- `Cors__AllowedOrigins__0`: Public URL of the Blazor PWA

## Database Migration & Seeding
```powershell
dotnet ef database update --project ShifaBook.Infrastructure --startup-project ShifaBook.Api
dotnet run --project ShifaBook.Api -- --seed
```
*(In `Development` mode, `ShifaBook.Api` automatically seeds on startup if `ConnectionStrings__Default` is set.)*

## Running Locally
### API
```powershell
dotnet run --project ShifaBook.Api
```
Health check: `GET /health`

### Blazor WebAssembly PWA (Admin Dashboard & Patient/Doctor Web)
Set the API URL in `ShifaBook.Web/wwwroot/appsettings.json` (`ApiBaseUrl`), then run:
```powershell
dotnet run --project ShifaBook.Web
```

### .NET MAUI Blazor Hybrid (Windows & Android)
Install the MAUI workload first:
```powershell
dotnet workload install maui
```
Then create/wire the MAUI project referencing `ShifaBook.Shared.UI` with `sqlite-net-pcl` implementing `ILocalStore` and `Preferences`/`SecureStorage` implementing `ITokenStore`.

## Docker Build & Run (API)
```powershell
docker build -f ShifaBook.Api/Dockerfile -t shifabook-api .
docker run -p 8080:8080 \
  -e PORT=8080 \
  -e ConnectionStrings__Default="<supabase-conn-string>" \
  -e Jwt__Key="<32-char-secret>" \
  -e Gemini__ApiKey="<gemini-key>" \
  shifabook-api
```

## Public Deployment Options (Free Tiers)
1. **API Container**: **Render** (free Docker Web Service) or **Railway** (free trial).
   - Connect your repo, set Dockerfile path to `ShifaBook.Api/Dockerfile`, add `ConnectionStrings__Default`, `Jwt__Key`, `Gemini__ApiKey`, and `Cors__AllowedOrigins__0` in Environment settings.
2. **Blazor PWA**: **Cloudflare Pages** or **Netlify**.
   - Build static output: `dotnet publish ShifaBook.Web/ShifaBook.Web.csproj -c Release -o dist`
   - Deploy `dist/wwwroot` (e.g. `npx wrangler pages deploy dist/wwwroot --project-name shifabook`).

## Running Tests
```powershell
dotnet test ShifaBook.slnx
```

## Demo Accounts
All seeded demo accounts use the development password: `ShifaBook123!`

| Role    | Email                      |
|---------|----------------------------|
| Admin   | `admin@shifabook.test`     |
| Doctor  | `doctor1@shifabook.test`   |
| Patient | `patient1@shifabook.test`  |
