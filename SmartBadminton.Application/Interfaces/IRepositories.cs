using SmartBadminton.Domain.Entities;

namespace SmartBadminton.Application.Interfaces;

public interface ICourtRepository
{
    Task<List<Court>> GetAllAsync(CancellationToken ct = default);
    Task<Court?> GetByIdAsync(int id, CancellationToken ct = default);
}

public interface IUserRepository
{
    Task<List<User>> GetAllAsync(CancellationToken ct = default);
    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);
}

public interface IBookingRepository
{
    Task<Booking?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default);
    Task<List<Booking>> GetByDateWithDetailsAsync(DateOnly date, CancellationToken ct = default);
    Task<List<Booking>> GetOpenMatchmakingAsync(DateOnly? date, CancellationToken ct = default);
    Task<bool> HasOverlappingBookingAsync(int courtId, DateOnly date, TimeOnly startTime, TimeOnly endTime, CancellationToken ct = default);
    Task AddAsync(Booking booking, CancellationToken ct = default);
}

public interface IMatchParticipantRepository
{
    Task<MatchParticipant?> GetByIdAsync(int id, CancellationToken ct = default);
    Task AddAsync(MatchParticipant participant, CancellationToken ct = default);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    /// <summary>
    /// Executes an action inside a database transaction (with UPDLOCK/HOLDLOCK on SQL Server when applicable).
    /// </summary>
    Task<TResult> ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> action, CancellationToken ct = default);

    /// <summary>
    /// Acquires a row/range lock on Bookings for a specific court & date when running on SQL Server.
    /// </summary>
    Task AcquireCourtDateLockAsync(int courtId, DateOnly date, CancellationToken ct = default);
}

public interface IRealtimeNotifier
{
    Task NotifyScheduleUpdatedAsync(DateOnly date, int bookingId, string eventType, string message);
}
