# Samaroh — Event Management System

Enterprise Event Management System for **Events Management Pvt Ltd** (Wipro COE .NET Full Stack Capstone).

## Business Problem
Events Management Pvt Ltd runs conferences, trainings, workshops, webinars, hackathons, and cultural events. Manual coordination via Excel, email, and Teams led to duplicate registrations, seat over-allocation, lack of role-based security, and manual reporting. **Samaroh** centralizes event lifecycle management, automated seat & FIFO waitlist handling, notifications, and analytics.

## Tech Stack
- **Backend**: ASP.NET Core 8 Web API, Clean Architecture (`Domain`, `Application`, `Infrastructure`, `API`), Repository + Unit of Work, FluentValidation, Global Exception Middleware, Swagger + JWT
- **Auth**: ASP.NET Core Identity + JWT Bearer + Refresh Token rotation (`Admin`, `Organiser`, `Participant`)
- **Data**: EF Core 8 + SQL Server (SQL Server Express locally, Azure SQL in cloud), migrations + `DbInitializer`
- **Frontend**: React 18 + TypeScript (Vite), React Router v6, Axios JWT interceptor, White & Green UI theme
- **Testing**: xUnit + Moq + FluentAssertions (`tests/EventManagement.UnitTests`)
- **CI/CD & Cloud**: GitHub Actions (`ci.yml`, `deploy.yml`), Azure App Service + Azure SQL + Azure Static Web Apps

## Architecture & ER Diagram

See [docs/architecture.md](docs/architecture.md) for detailed architecture notes.

```mermaid
flowchart LR
    SPA["React + TS SPA (White & Green UI)"] -->|HTTPS + JWT| API["EventManagement.API"]
    API --> APP["EventManagement.Application (Services & Validators)"]
    APP --> DOM["EventManagement.Domain (Entities & Enums)"]
    APP --> INFRA["EventManagement.Infrastructure (EF Core, Identity, JWT, Notifications)"]
    INFRA --> DB[("SQL Server / Azure SQL")]
```

```mermaid
erDiagram
    ApplicationUser ||--o{ Event : "organises"
    ApplicationUser ||--o{ Booking : "makes"
    ApplicationUser ||--o{ Notification : "receives"
    EventCategory ||--o{ Event : "categorises"
    Event ||--o{ Booking : "has"
    Event ||--o{ Notification : "triggers"

    ApplicationUser {
        string Id PK
        string FullName
        string Email
        string Department
        datetime CreatedAt
    }
    EventCategory {
        int Id PK
        string Name
        string Description
    }
    Event {
        int Id PK
        string Title
        string Description
        string Location
        datetime StartDate
        datetime EndDate
        int Capacity
        string Status
        int CategoryId FK
        string OrganiserId FK
    }
    Booking {
        int Id PK
        int EventId FK
        string UserId FK
        string Status
        int WaitlistPosition
        datetime BookedAt
        datetime CancelledAt
    }
    Notification {
        int Id PK
        string UserId FK
        int EventId FK
        string Type
        string Subject
        string Message
        bool IsRead
        datetime CreatedAt
    }
```

## Setup & Run Locally

### 1. Backend API
```bash
dotnet restore EventManagement.sln
dotnet test EventManagement.sln
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5050 dotnet run --project src/EventManagement.API
```
- Swagger UI: `http://localhost:5050/swagger`
- Health Check: `http://localhost:5050/health`

### 2. Frontend SPA
```bash
cd frontend
npm install
npm run dev
```
- App URL: `http://localhost:5173`

## Demo Credentials (Seeded via `DbInitializer`)
| Role | Email | Password |
| :--- | :--- | :--- |
| Super Admin (`Admin`) | `admin@samaroh.com` | `Admin@123!` |
| Event Organiser (`Organiser`) | `organiser@samaroh.com` | `Organiser@123!` |
| Participant (`Participant`) | `participant@samaroh.com` | `Participant@123!` |

## API Endpoints Summary
| Area | Endpoints | Access |
| :--- | :--- | :--- |
| **Health** | `GET /health` | Public |
| **Auth** | `POST /api/auth/register`, `login`, `refresh`, `forgot-password`, `reset-password` | Public |
| **Profile** | `GET /api/auth/profile`, `PUT /api/auth/profile` | Authenticated |
| **Events** | `GET /api/events`, `GET /api/events/{id}`, `GET /api/events/categories` | Authenticated |
| **Event Mgmt** | `POST/PUT/DELETE /api/events`, `POST /publish`, `/cancel`, `/complete`, `/remind`, `GET /{id}/bookings` | `Admin`, `Organiser` (owner) |
| **Bookings** | `POST /api/bookings`, `POST /api/bookings/{id}/cancel`, `GET /api/bookings/my` | Authenticated |
| **Notifications** | `GET /api/notifications/my`, `PATCH /api/notifications/{id}/read` | Authenticated |
| **Reports** | `GET /api/reports/dashboard`, `GET /api/reports/attendance` | `Admin`, `Organiser` |
| **Admin** | `GET /api/admin/users`, `PUT /api/admin/users/{id}/role` | `Admin` |
