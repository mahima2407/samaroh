using EventManagement.Domain.Entities;

namespace EventManagement.Application.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IRepository<Event> Events { get; }
    IRepository<EventCategory> EventCategories { get; }
    IRepository<Booking> Bookings { get; }
    IRepository<Notification> Notifications { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
