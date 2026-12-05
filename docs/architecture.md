# Samaroh — Architecture Notes

## Clean Architecture Layers
1. **Domain (`EventManagement.Domain`)**:
   - Entities: `ApplicationUser`, `EventCategory`, `Event`, `Booking`, `Notification`
   - Enums: `EventStatus` (`Draft`, `Published`, `Cancelled`, `Completed`), `BookingStatus` (`Confirmed`, `Waitlisted`, `Cancelled`), `NotificationType`
   - Constants: `AppRoles` (`Admin`, `Organiser`, `Participant`)
2. **Application (`EventManagement.Application`)**:
   - Services: `EventService`, `BookingService`, `ReportService`
   - Interfaces: `IRepository<T>`, `IUnitOfWork`, `IAuthService`, `ITokenService`, `INotificationService`, `IUserLookupService`
   - FluentValidation validators & `ApiResponse<T>` envelope
3. **Infrastructure (`EventManagement.Infrastructure`)**:
   - EF Core `AppDbContext` with SQL Server provider and unique `(EventId, UserId)` index on `Bookings`
   - `UnitOfWork` with explicit transaction boundaries for atomic seat allocation and FIFO waitlist promotion
   - ASP.NET Identity + JWT Bearer + Refresh Token rotation (`TokenService`, `AuthService`)
   - `NotificationService` (persists in-app notifications + structured email/alert logging stub)
   - `DbInitializer` (auto-migrations + idempotent seed data)
4. **API (`EventManagement.API`)**:
   - `GlobalExceptionMiddleware`
   - Global `FallbackPolicy` (`RequireAuthenticatedUser`) so no endpoint is accidentally left open
   - Swagger/OpenAPI with JWT Bearer authentication
   - `/health` endpoint with EF Core `DbContext` check

## Waitlist & Concurrency Design
- A unique composite index on `Bookings (EventId, UserId)` prevents duplicate bookings at the database layer.
- When a `Confirmed` booking is cancelled inside a transaction, `BookingService` selects the earliest `Waitlisted` booking ordered by `(WaitlistPosition, BookedAt)`, promotes it to `Confirmed`, re-indexes remaining waitlist positions `1..N`, and dispatches `WaitlistPromoted` notifications.
- Re-booking after a prior cancellation reactivates the existing row while respecting capacity and waitlist rules.
