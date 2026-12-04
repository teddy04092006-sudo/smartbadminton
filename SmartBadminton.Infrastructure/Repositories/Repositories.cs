using System.Data;
using Microsoft.EntityFrameworkCore;
using SmartBadminton.Application.Interfaces;
using SmartBadminton.Domain.Entities;
using SmartBadminton.Domain.Enums;
using SmartBadminton.Infrastructure.Data;

namespace SmartBadminton.Infrastructure.Repositories;

public class CourtRepository : ICourtRepository
{
    private readonly AppDbContext _context;

    public CourtRepository(AppDbContext context) => _context = context;

    public Task<List<Court>> GetAllAsync(CancellationToken ct = default) =>
        _context.Courts.AsNoTracking().OrderBy(c => c.Id).ToListAsync(ct);

    public Task<Court?> GetByIdAsync(int id, CancellationToken ct = default) =>
        _context.Courts.FirstOrDefaultAsync(c => c.Id == id, ct);
}

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context) => _context = context;

    public Task<List<User>> GetAllAsync(CancellationToken ct = default) =>
        _context.Users.AsNoTracking().OrderBy(u => u.Id).ToListAsync(ct);

    public Task<User?> GetByIdAsync(int id, CancellationToken ct = default) =>
        _context.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
}

public class BookingRepository : IBookingRepository
{
    private readonly AppDbContext _context;

    public BookingRepository(AppDbContext context) => _context = context;

    public Task<Booking?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default) =>
        _context.Bookings
            .Include(b => b.Court)
            .Include(b => b.User)
            .Include(b => b.MatchParticipants)
                .ThenInclude(mp => mp.User)
            .FirstOrDefaultAsync(b => b.Id == id, ct);

    public Task<List<Booking>> GetByDateWithDetailsAsync(DateOnly date, CancellationToken ct = default) =>
        _context.Bookings
            .AsNoTracking()
            .Include(b => b.Court)
            .Include(b => b.User)
            .Include(b => b.MatchParticipants)
                .ThenInclude(mp => mp.User)
            .Where(b => b.BookingDate == date && b.Status != BookingStatus.Cancelled)
            .OrderBy(b => b.StartTime)
            .ToListAsync(ct);

    public Task<List<Booking>> GetOpenMatchmakingAsync(DateOnly? date, CancellationToken ct = default)
    {
        var query = _context.Bookings
            .AsNoTracking()
            .Include(b => b.Court)
            .Include(b => b.User)
            .Include(b => b.MatchParticipants)
                .ThenInclude(mp => mp.User)
            .Where(b => b.IsOpenForMatchmaking
                     && b.NeededPlayersCount > 0
                     && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed));

        if (date.HasValue)
        {
            query = query.Where(b => b.BookingDate == date.Value);
        }
        else
        {
            var today = DateOnly.FromDateTime(DateTime.Now);
            query = query.Where(b => b.BookingDate >= today);
        }

        return query.OrderBy(b => b.BookingDate).ThenBy(b => b.StartTime).ToListAsync(ct);
    }

    public Task<bool> HasOverlappingBookingAsync(
        int courtId,
        DateOnly date,
        TimeOnly startTime,
        TimeOnly endTime,
        CancellationToken ct = default) =>
        _context.Bookings.AnyAsync(
            b => b.CourtId == courtId
              && b.BookingDate == date
              && b.Status != BookingStatus.Cancelled
              && b.StartTime < endTime
              && b.EndTime > startTime,
            ct);

    public async Task AddAsync(Booking booking, CancellationToken ct = default) =>
        await _context.Bookings.AddAsync(booking, ct);
}

public class MatchParticipantRepository : IMatchParticipantRepository
{
    private readonly AppDbContext _context;

    public MatchParticipantRepository(AppDbContext context) => _context = context;

    public Task<MatchParticipant?> GetByIdAsync(int id, CancellationToken ct = default) =>
        _context.MatchParticipants.Include(mp => mp.User).FirstOrDefaultAsync(mp => mp.Id == id, ct);

    public async Task AddAsync(MatchParticipant participant, CancellationToken ct = default) =>
        await _context.MatchParticipants.AddAsync(participant, ct);
}

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    public UnitOfWork(AppDbContext context) => _context = context;

    public Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        _context.SaveChangesAsync(ct);

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<Task<TResult>> action,
        CancellationToken ct = default)
    {
        if (!_context.Database.IsRelational())
        {
            return await action();
        }

        var isolation = _context.Database.IsSqlServer()
            ? IsolationLevel.Serializable
            : IsolationLevel.ReadCommitted;

        await using var transaction = await _context.Database.BeginTransactionAsync(isolation, ct);
        try
        {
            var result = await action();
            await transaction.CommitAsync(ct);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task AcquireCourtDateLockAsync(int courtId, DateOnly date, CancellationToken ct = default)
    {
        if (_context.Database.IsSqlServer())
        {
            await _context.Database.ExecuteSqlRawAsync(
                "SELECT 1 FROM Bookings WITH (UPDLOCK, HOLDLOCK) WHERE CourtId = {0} AND BookingDate = {1}",
                new object[] { courtId, date.ToDateTime(TimeOnly.MinValue) },
                ct);
        }
    }
}
