using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SmartBadminton.Application.Common;
using SmartBadminton.Application.DTOs;
using SmartBadminton.Application.Interfaces;
using SmartBadminton.Application.Services;
using SmartBadminton.Domain.Entities;
using SmartBadminton.Domain.Enums;
using SmartBadminton.Infrastructure.Data;
using SmartBadminton.Infrastructure.Repositories;

namespace SmartBadminton.Tests;

public class CoreServicesTests
{
    private class NoOpRealtimeNotifier : IRealtimeNotifier
    {
        public Task NotifyScheduleUpdatedAsync(DateOnly date, int bookingId, string eventType, string message) =>
            Task.CompletedTask;
    }

    private static AppDbContext CreateSqliteDbContext(out SqliteConnection connection)
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new AppDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    [Fact]
    public void CalculateCourtPrice_ShouldSplitBaseAndPeakHoursAccurately()
    {
        var court = new Court
        {
            Id = 1,
            Name = "Sân 1",
            BasePricePerHour = 80000m,
            PeakHourPrice = 140000m
        };

        using var db = CreateSqliteDbContext(out var conn);
        using var _ = conn;
        var service = new BookingService(
            new BookingRepository(db),
            new CourtRepository(db),
            new UserRepository(db),
            new UnitOfWork(db),
            new NoOpRealtimeNotifier());

        // 16:00 - 18:00: 1h base (80k) + 1h peak (140k) = 220k
        var price = service.CalculateCourtPrice(court, new TimeOnly(16, 0), new TimeOnly(18, 0));
        Assert.Equal(220000m, price);
    }

    [Fact]
    public async Task CreateBookingAsync_ConcurrentSameSlot_OnlyOneSucceeds()
    {
        // Use shared in-memory SQLite file URI so multiple DbContext instances share the same DB
        var dbName = $"Data Source=file:memdb_{Guid.NewGuid():N}?mode=memory&cache=shared";
        using var keepAliveConn = new SqliteConnection(dbName);
        keepAliveConn.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(dbName)
            .Options;

        using (var setupDb = new AppDbContext(options))
        {
            setupDb.Database.EnsureCreated();
            await DbSeeder.SeedAsync(setupDb);
        }

        var targetDate = DateOnly.FromDateTime(DateTime.Now).AddDays(5);

        // Simulate 5 concurrent requests at the exact same millisecond
        var tasks = Enumerable.Range(2, 5).Select(async userId =>
        {
            using var db = new AppDbContext(options);
            var bookingService = new BookingService(
                new BookingRepository(db),
                new CourtRepository(db),
                new UserRepository(db),
                new UnitOfWork(db),
                new NoOpRealtimeNotifier());

            return await bookingService.CreateBookingAsync(new CreateBookingRequest
            {
                CourtId = 1,
                UserId = userId,
                BookingDate = targetDate,
                StartTime = new TimeOnly(18, 0),
                EndTime = new TimeOnly(19, 0),
                IsOpenForMatchmaking = false,
                NeededPlayersCount = 0
            });
        }).ToList();

        var results = new List<BookingDto>();
        var conflicts = new List<ConflictException>();

        foreach (var task in tasks)
        {
            try
            {
                results.Add(await task);
            }
            catch (ConflictException ex)
            {
                conflicts.Add(ex);
            }
        }

        Assert.Single(results);
        Assert.Equal(4, conflicts.Count);
    }

    [Fact]
    public async Task Matchmaking_GetSuggestions_ShouldPrioritizeEloWithin150()
    {
        using var db = CreateSqliteDbContext(out var conn);
        using var _ = conn;
        await DbSeeder.SeedAsync(db);

        var matchmaking = new MatchmakingService(
            new BookingRepository(db),
            new UserRepository(db),
            new MatchParticipantRepository(db),
            new UnitOfWork(db),
            new NoOpRealtimeNotifier());

        // User 10 (Đỗ Khánh Linh, Elo 1000) -> should recommend Booking on Sân 2 (avg ~1050, diff 50 <= 150)
        var suggestions = await matchmaking.GetSuggestionsAsync(10);

        Assert.NotEmpty(suggestions);
        Assert.True(suggestions.First().IsRecommended);
        Assert.True(suggestions.First().EloDifference <= 150);
    }

    [Fact]
    public async Task CompleteMatchAndBillAsync_ShouldUpdateEloSplitBillAndGenerateVietQr()
    {
        using var db = CreateSqliteDbContext(out var conn);
        using var _ = conn;
        await DbSeeder.SeedAsync(db);

        var matchmaking = new MatchmakingService(
            new BookingRepository(db),
            new UserRepository(db),
            new MatchParticipantRepository(db),
            new UnitOfWork(db),
            new NoOpRealtimeNotifier());

        var billing = new BillingService(
            new BookingRepository(db),
            new MatchParticipantRepository(db),
            matchmaking,
            new UnitOfWork(db),
            new NoOpRealtimeNotifier());

        // Booking 2 has TotalCourtPrice = 260,000 and 2 participants (Team A vs Team B)
        var summary = await billing.CompleteMatchAndBillAsync(2, new CompleteMatchRequest
        {
            WinningTeam = MatchTeam.A,
            ShuttlecockUsedCount = 4,
            ShuttlecockUnitPrice = 25000m
        });

        // Total = 260,000 + 4 * 25,000 = 360,000 -> 180,000 per person
        Assert.Equal(360000m, summary.GrandTotal);
        Assert.Equal(2, summary.ParticipantBills.Count);
        Assert.All(summary.ParticipantBills, bill =>
        {
            Assert.Equal(180000m, bill.AmountToPay);
            Assert.StartsWith("https://img.vietqr.io/image/MB-0123456789-compact2.png?amount=180000&addInfo=", bill.VietQrUrl);
        });

        // Team A won -> positive EloDelta, Team B lost -> negative EloDelta
        var teamAChange = summary.EloChanges.First(e => e.Team == MatchTeam.A);
        var teamBChange = summary.EloChanges.First(e => e.Team == MatchTeam.B);
        Assert.True(teamAChange.EloDelta > 0);
        Assert.True(teamBChange.EloDelta < 0);
    }
}
