using SmartBadminton.Application.DTOs;
using SmartBadminton.Domain.Entities;
using SmartBadminton.Domain.Enums;

namespace SmartBadminton.Application.Interfaces;

public interface ICourtService
{
    Task<List<CourtDto>> GetAllCourtsAsync(CancellationToken ct = default);
}

public interface IUserService
{
    Task<List<UserDto>> GetAllUsersAsync(CancellationToken ct = default);
    Task<UserDto> GetUserByIdAsync(int id, CancellationToken ct = default);
}

public interface IBookingService
{
    Task<TimelineGridResponse> GetTimelineByDateAsync(DateOnly date, CancellationToken ct = default);
    Task<BookingDto> GetBookingByIdAsync(int id, CancellationToken ct = default);
    Task<BookingDto> CreateBookingAsync(CreateBookingRequest request, CancellationToken ct = default);
    Task<BookingDto> CancelBookingAsync(int bookingId, int userId, CancellationToken ct = default);
    decimal CalculateCourtPrice(Court court, TimeOnly startTime, TimeOnly endTime);
}

public interface IMatchmakingService
{
    Task<List<MatchmakingSuggestionDto>> GetSuggestionsAsync(int userId, DateOnly? date = null, CancellationToken ct = default);
    Task<BookingDto> JoinMatchAsync(int bookingId, JoinMatchRequest request, CancellationToken ct = default);
    List<PlayerEloChangeDto> ApplyEloUpdates(Booking booking, MatchTeam? winningTeam);
}

public interface IBillingService
{
    Task<BillingSummaryDto> CompleteMatchAndBillAsync(int bookingId, CompleteMatchRequest request, CancellationToken ct = default);
    Task<BillingSummaryDto> GetBillingSummaryAsync(int bookingId, decimal shuttlecockUnitPrice = 25000m, CancellationToken ct = default);
    Task<ParticipantBillDto> MarkParticipantPaidAsync(int bookingId, int participantId, bool isPaid, CancellationToken ct = default);
    string GenerateVietQrUrl(decimal amount, string addInfo);
}
