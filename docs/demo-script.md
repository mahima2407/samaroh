# Samaroh — 5–10 Minute Demo Script & Final QA Checklist

## Part A: Demo Video Script (Target: ~8 Minutes)

### 0:00 – 1:00 | Introduction & Architecture
- Introduce **Samaroh** for **Events Management Pvt Ltd**, solving manual Excel/email/Teams registration issues (duplicates, seat over-allocation, no RBAC, manual reporting).
- Show repository structure (`/src` Clean Architecture, `/tests`, `/frontend`, `/docs`, `/.github/workflows`) and the Mermaid ER diagram in `README.md`.

### 1:00 – 2:30 | Participant Registration, Login & Browse
1. Open the React SPA (White & Green UI) and click **Create an account** (`/register`).
2. Register a new Participant (e.g., `ananya@samaroh.com`) and land on `/events`.
3. Demonstrate **search**, **category filter** (e.g., Workshop / Conference), and **seat availability progress bars**.

### 2:30 – 4:30 | Booking, Duplicate Prevention, Waitlist & Auto-Promotion
1. Book a seat on an event -> toast confirms **Confirmed**.
2. Click **Book Seat** again -> API returns `409 Conflict` ("You already have an active booking for this event").
3. Switch to a **capacity = 1** event (or fill capacity):
   - User A books -> **Confirmed**
   - User B books -> **Waitlisted (#1)**
4. User A goes to **My Bookings** and clicks **Cancel**.
5. Log in as User B -> check **My Bookings** (now **Confirmed**) and **Alerts** bell (`WaitlistPromoted` notification).

### 4:30 – 6:30 | Organiser Flow
1. Log in as `organiser@samaroh.com` -> open **Organiser Hub** (`/organiser`).
2. Click **+ Create Event** -> creates event as **Draft**.
3. Click **Publish** -> transitions `Draft -> Published` (now visible to Participants).
4. Click **Participants** to inspect confirmed & waitlisted attendees and capacity.
5. Click **Remind** to dispatch `EventReminder` notifications.

### 6:30 – 7:30 | Super Admin Flow
1. Log in as `admin@samaroh.com` -> open **Admin Console** (`/admin`).
2. Walk through **Attendance & Occupancy Report** (Capacity, Confirmed, Waitlist, Cancelled, Occupancy %).
3. Demonstrate **User & Role Management** (promote a Participant to `Organiser`).

### 7:30 – 8:30 | CI/CD & Live Azure Verification
1. Show GitHub Actions **CI** (Release build + 13/13 xUnit tests + coverage artifact) and **CD** (`deploy.yml`).
2. Open live Azure Static Web App URL, live API `/health` (`Healthy`), and `/swagger` (if enabled in Dev/staging).

---

## Part B: Final QA Checklist (Mapped to Evaluation Weights)

### 1. Functionality (30%)
- [x] Register, Login, Refresh Token, Forgot/Reset Password, Profile Get/Update
- [x] 3 Roles enforced (`Admin`, `Organiser`, `Participant`)
- [x] Event CRUD + 6 categories + lifecycle (`Draft -> Published -> Cancelled/Completed`)
- [x] Booking capacity guard, duplicate prevention (`409` + DB unique index), FIFO waitlist auto-promotion
- [x] `INotificationService` stub + `/api/notifications/my` + read toggle
- [x] Dashboard KPIs & Attendance/Occupancy Reports

### 2. Architecture & Code (25%)
- [x] 4-layer Clean Architecture (`Domain`, `Application`, `Infrastructure`, `API`)
- [x] Generic `IRepository<T>` + `IUnitOfWork` with transactions
- [x] FluentValidation + `GlobalExceptionMiddleware` + `ApiResponse<T>`
- [x] Global `FallbackPolicy` (`RequireAuthenticatedUser`) + `[Authorize(Roles = ...)]` + organiser ownership checks
- [x] 13 xUnit + Moq + FluentAssertions unit tests passing

### 3. GitHub Practice (15%)
- [x] `.gitignore` excludes secrets (`appsettings.Development.json`), `bin/`, `obj/`, `node_modules/`
- [x] `.github/pull_request_template.md`
- [x] Conventional Commits (`feat:`, `docs:`, `ci:`, `test:`) & `main` / `develop` / `feature/*` workflow
- [x] Complete `README.md` with Mermaid ER diagram

### 4. CI/CD (15%)
- [x] `.github/workflows/ci.yml` (restore -> Release build -> test -> coverage -> publish artifact + frontend build)
- [x] `.github/workflows/deploy.yml` (deploy API to Azure App Service + SPA to Azure Static Web Apps)

### 5. Azure Deployment (15%)
- [x] `/health` endpoint with EF Core `DbContext` check
- [x] `ApplicationInsights` telemetry & structured console logging wired in `Program.cs`
- [x] `docs/azure-deployment.md` with CLI/Portal steps, App Settings, CORS, migration strategy, secrets table, and screenshot checklist
