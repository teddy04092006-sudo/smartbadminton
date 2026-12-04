using System.Collections.Concurrent;
using SmartBadminton.Application.Common;
using SmartBadminton.Application.DTOs;
using SmartBadminton.Application.Interfaces;
using SmartBadminton.Domain.Entities;
using SmartBadminton.Domain.Enums;

namespace SmartBadminton.Application.Services;

public class MatchmakingService : IMatchmakingService
{
    private const int RecommendedEloThreshold = 150;
    private const double EloKFactor = 32.0;
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> BookingLocks = new();

    private readonly IBookingRepository _bookingRepository;
    private readonly IUserRepository _userRepository;
    private readonly IMatchParticipantRepository _participantRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRealtimeNotifier _realtimeNotifier;

    public MatchmakingService(
        IBookingRepository bookingRepository,
        IUserRepository userRepository,
        IMatchParticipantRepository participantRepository,
        IUnitOfWork unitOfWork,
        IRealtimeNotifier realtimeNotifier)
    {
        _bookingRepository = bookingRepository;
        _userRepository = userRepository;
        _participantRepository = participantRepository;
        _unitOfWork = unitOfWork;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<List<MatchmakingSuggestionDto>> GetSuggestionsAsync(
        int userId,
        DateOnly? date = null,
        CancellationToken ct = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException($"Không tìm thấy người chơi với Id = {userId}.");

        var openBookings = await _bookingRepository.GetOpenMatchmakingAsync(date, ct);

        var suggestions = openBookings
            .Where(b => b.MatchParticipants.All(mp => mp.UserId != userId))
            .Select(b =>
            {
                var avgElo = b.MatchParticipants.Any()
                    ? b.MatchParticipants.Average(mp => mp.User?.EloRating ?? 1000)
                    : b.User?.EloRating ?? 1000;

                var eloDiff = Math.Abs((int)Math.Round(avgElo) - user.EloRating);
                var projectedPlayers = Math.Max(1, b.MatchParticipants.Count + b.NeededPlayersCount);

                return new MatchmakingSuggestionDto
                {
                    BookingId = b.Id,
                    CourtId = b.CourtId,
                    CourtName = b.Court?.Name ?? string.Empty,
                    BookingDate = b.BookingDate,
                    StartTime = b.StartTime,
                    EndTime = b.EndTime,
                    HostName = b.User?.FullName ?? string.Empty,
                    AverageMatchElo = Math.Round(avgElo, 0),
                    EloDifference = eloDiff,
                    IsRecommended = eloDiff <= RecommendedEloThreshold,
                    NeededPlayersCount = b.NeededPlayersCount,
                    EstimatedPricePerPlayer = Math.Round(b.TotalCourtPrice / projectedPlayers, 0),
                    Participants = b.MatchParticipants.Select(DtoMapper.ToParticipantDto).ToList()
                };
            })
            .OrderByDescending(s => s.IsRecommended)
            .ThenBy(s => s.EloDifference)
            .ThenBy(s => s.BookingDate)
            .ThenBy(s => s.StartTime)
            .ToList();

        return suggestions;
    }

    public async Task<BookingDto> JoinMatchAsync(int bookingId, JoinMatchRequest request, CancellationToken ct = default)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, ct)
            ?? throw new NotFoundException($"Không tìm thấy người chơi với Id = {request.UserId}.");

        var semaphore = BookingLocks.GetOrAdd(bookingId, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(ct);

        Booking updatedBooking;
        try
        {
            updatedBooking = await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                var booking = await _bookingRepository.GetByIdWithDetailsAsync(bookingId, ct)
                    ?? throw new NotFoundException($"Không tìm thấy kèo đấu với Id = {bookingId}.");

                if (booking.Status is BookingStatus.Cancelled or BookingStatus.Completed)
                {
                    throw new BadRequestException("Kèo đấu này đã kết thúc hoặc bị hủy.");
                }

                if (!booking.IsOpenForMatchmaking || booking.NeededPlayersCount <= 0)
                {
                    throw new ConflictException("Kèo đấu này đã đủ người hoặc đã đóng ghép trận.");
                }

                if (booking.MatchParticipants.Any(mp => mp.UserId == request.UserId))
                {
                    throw new ConflictException("Bạn đã tham gia trận đấu này rồi.");
                }

                var teamACount = booking.MatchParticipants.Count(mp => mp.Team == MatchTeam.A);
                var teamBCount = booking.MatchParticipants.Count(mp => mp.Team == MatchTeam.B);
                var assignedTeam = request.PreferredTeam ?? (teamACount <= teamBCount ? MatchTeam.A : MatchTeam.B);

                var participant = new MatchParticipant
                {
                    BookingId = booking.Id,
                    UserId = user.Id,
                    Team = assignedTeam,
                    ShuttlecockUsedCount = 0,
                    AmountToPay = 0m,
                    IsPaid = false
                };

                await _participantRepository.AddAsync(participant, ct);
                booking.NeededPlayersCount -= 1;
                if (booking.NeededPlayersCount <= 0)
                {
                    booking.NeededPlayersCount = 0;
                    booking.IsOpenForMatchmaking = false;
                }

                await _unitOfWork.SaveChangesAsync(ct);
                return booking;
            }, ct);
        }
        finally
        {
            semaphore.Release();
        }

        var detailed = await _bookingRepository.GetByIdWithDetailsAsync(updatedBooking.Id, ct) ?? updatedBooking;

        await _realtimeNotifier.NotifyScheduleUpdatedAsync(
            detailed.BookingDate,
            detailed.Id,
            "MatchJoined",
            $"{user.FullName} (Elo {user.EloRating}) vừa tham gia ghép trận tại {detailed.Court.Name}.");

        return DtoMapper.ToBookingDto(detailed);
    }

    public List<PlayerEloChangeDto> ApplyEloUpdates(Booking booking, MatchTeam? winningTeam)
    {
        var participants = booking.MatchParticipants.Where(mp => mp.User != null).ToList();
        var teamA = participants.Where(mp => mp.Team == MatchTeam.A).ToList();
        var teamB = participants.Where(mp => mp.Team == MatchTeam.B).ToList();

        if (!teamA.Any() || !teamB.Any())
        {
            // Nếu chỉ có 1 phe (chưa chia 2 đội), giữ nguyên Elo và trả về danh sách hiện tại
            return participants.Select(mp => new PlayerEloChangeDto
            {
                UserId = mp.UserId,
                FullName = mp.User.FullName,
                Team = mp.Team,
                OldElo = mp.User.EloRating,
                NewElo = mp.User.EloRating,
                EloDelta = 0,
                NewSkillLevel = User.GetSkillLevelDisplay(mp.User.SkillLevel)
            }).ToList();
        }

        var avgEloA = teamA.Average(mp => mp.User.EloRating);
        var avgEloB = teamB.Average(mp => mp.User.EloRating);

        var expectedA = 1.0 / (1.0 + Math.Pow(10.0, (avgEloB - avgEloA) / 400.0));
        var expectedB = 1.0 - expectedA;

        var actualA = winningTeam switch
        {
            MatchTeam.A => 1.0,
            MatchTeam.B => 0.0,
            _ => 0.5
        };
        var actualB = 1.0 - actualA;

        var deltaA = (int)Math.Round(EloKFactor * (actualA - expectedA));
        var deltaB = (int)Math.Round(EloKFactor * (actualB - expectedB));

        var changes = new List<PlayerEloChangeDto>();

        foreach (var mp in participants)
        {
            var oldElo = mp.User.EloRating;
            var delta = mp.Team == MatchTeam.A ? deltaA : deltaB;
            var newElo = Math.Max(100, oldElo + delta);

            mp.User.EloRating = newElo;
            mp.User.SkillLevel = User.CalculateSkillLevel(newElo);

            changes.Add(new PlayerEloChangeDto
            {
                UserId = mp.UserId,
                FullName = mp.User.FullName,
                Team = mp.Team,
                OldElo = oldElo,
                NewElo = newElo,
                EloDelta = newElo - oldElo,
                NewSkillLevel = User.GetSkillLevelDisplay(mp.User.SkillLevel)
            });
        }

        return changes;
    }
}
