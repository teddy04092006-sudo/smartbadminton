using SmartBadminton.Application.Common;
using SmartBadminton.Application.DTOs;
using SmartBadminton.Application.Interfaces;
using SmartBadminton.Domain.Entities;
using SmartBadminton.Domain.Enums;

namespace SmartBadminton.Application.Services;

public class BillingService : IBillingService
{
    private const string BankBin = "MB";
    private const string BankAccount = "0123456789";

    private readonly IBookingRepository _bookingRepository;
    private readonly IMatchParticipantRepository _participantRepository;
    private readonly IMatchmakingService _matchmakingService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRealtimeNotifier _realtimeNotifier;

    public BillingService(
        IBookingRepository bookingRepository,
        IMatchParticipantRepository participantRepository,
        IMatchmakingService matchmakingService,
        IUnitOfWork unitOfWork,
        IRealtimeNotifier realtimeNotifier)
    {
        _bookingRepository = bookingRepository;
        _participantRepository = participantRepository;
        _matchmakingService = matchmakingService;
        _unitOfWork = unitOfWork;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<BillingSummaryDto> CompleteMatchAndBillAsync(
        int bookingId,
        CompleteMatchRequest request,
        CancellationToken ct = default)
    {
        if (request.ShuttlecockUsedCount < 0)
        {
            throw new BadRequestException("Số quả cầu đã dùng không được âm.");
        }

        if (request.ShuttlecockUnitPrice < 0)
        {
            throw new BadRequestException("Đơn giá cầu không được âm.");
        }

        var booking = await _bookingRepository.GetByIdWithDetailsAsync(bookingId, ct)
            ?? throw new NotFoundException($"Không tìm thấy lịch đặt sân với Id = {bookingId}.");

        if (booking.Status == BookingStatus.Cancelled)
        {
            throw new BadRequestException("Không thể kết thúc và chia tiền cho lịch đã hủy.");
        }

        if (!booking.MatchParticipants.Any())
        {
            throw new BadRequestException("Không có người chơi nào trong trận đấu để chia tiền.");
        }

        var eloChanges = new List<PlayerEloChangeDto>();

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (booking.Status != BookingStatus.Completed)
            {
                eloChanges = _matchmakingService.ApplyEloUpdates(booking, request.WinningTeam);
                booking.Status = BookingStatus.Completed;
                booking.IsOpenForMatchmaking = false;
                booking.NeededPlayersCount = 0;
            }

            var totalShuttlecockPrice = request.ShuttlecockUsedCount * request.ShuttlecockUnitPrice;
            var grandTotal = booking.TotalCourtPrice + totalShuttlecockPrice;
            var playerCount = booking.MatchParticipants.Count;
            var perPersonAmount = Math.Round(grandTotal / playerCount, 0, MidpointRounding.AwayFromZero);

            foreach (var participant in booking.MatchParticipants)
            {
                participant.ShuttlecockUsedCount = request.ShuttlecockUsedCount;
                participant.AmountToPay = perPersonAmount;
            }

            await _unitOfWork.SaveChangesAsync(ct);
            return true;
        }, ct);

        await _realtimeNotifier.NotifyScheduleUpdatedAsync(
            booking.BookingDate,
            booking.Id,
            "MatchCompleted",
            $"Trận đấu tại {booking.Court.Name} đã kết thúc và chia tiền ({request.ShuttlecockUsedCount} quả cầu).");

        return BuildBillingSummary(booking, request.ShuttlecockUsedCount, request.ShuttlecockUnitPrice, eloChanges);
    }

    public async Task<BillingSummaryDto> GetBillingSummaryAsync(
        int bookingId,
        decimal shuttlecockUnitPrice = 25000m,
        CancellationToken ct = default)
    {
        var booking = await _bookingRepository.GetByIdWithDetailsAsync(bookingId, ct)
            ?? throw new NotFoundException($"Không tìm thấy lịch đặt sân với Id = {bookingId}.");

        var shuttleCount = booking.MatchParticipants.FirstOrDefault()?.ShuttlecockUsedCount ?? 0;
        return BuildBillingSummary(booking, shuttleCount, shuttlecockUnitPrice, new List<PlayerEloChangeDto>());
    }

    public async Task<ParticipantBillDto> MarkParticipantPaidAsync(
        int bookingId,
        int participantId,
        bool isPaid,
        CancellationToken ct = default)
    {
        var booking = await _bookingRepository.GetByIdWithDetailsAsync(bookingId, ct)
            ?? throw new NotFoundException($"Không tìm thấy lịch đặt sân với Id = {bookingId}.");

        var participant = booking.MatchParticipants.FirstOrDefault(mp => mp.Id == participantId)
            ?? throw new NotFoundException($"Không tìm thấy người chơi Id = {participantId} trong trận đấu {bookingId}.");

        participant.IsPaid = isPaid;
        await _unitOfWork.SaveChangesAsync(ct);

        await _realtimeNotifier.NotifyScheduleUpdatedAsync(
            booking.BookingDate,
            booking.Id,
            "PaymentUpdated",
            $"{participant.User?.FullName} đã {(isPaid ? "thanh toán" : "hủy xác nhận thanh toán")}.");

        var info = $"SanCauLong B{booking.Id} {participant.User?.FullName ?? $"U{participant.UserId}"}";
        return new ParticipantBillDto
        {
            ParticipantId = participant.Id,
            UserId = participant.UserId,
            FullName = participant.User?.FullName ?? string.Empty,
            TeamDisplay = participant.Team == MatchTeam.A ? "Đội A" : "Đội B",
            AmountToPay = participant.AmountToPay,
            IsPaid = participant.IsPaid,
            VietQrUrl = GenerateVietQrUrl(participant.AmountToPay, info)
        };
    }

    public string GenerateVietQrUrl(decimal amount, string addInfo)
    {
        var roundedAmount = Math.Max(0, (long)Math.Round(amount, 0, MidpointRounding.AwayFromZero));
        var encodedInfo = Uri.EscapeDataString(addInfo.Trim());
        return $"https://img.vietqr.io/image/{BankBin}-{BankAccount}-compact2.png?amount={roundedAmount}&addInfo={encodedInfo}";
    }

    private BillingSummaryDto BuildBillingSummary(
        Booking booking,
        int shuttlecockUsedCount,
        decimal shuttlecockUnitPrice,
        List<PlayerEloChangeDto> eloChanges)
    {
        var totalShuttlecock = shuttlecockUsedCount * shuttlecockUnitPrice;
        var grandTotal = booking.TotalCourtPrice + totalShuttlecock;

        return new BillingSummaryDto
        {
            BookingId = booking.Id,
            CourtName = booking.Court?.Name ?? string.Empty,
            BookingDate = booking.BookingDate,
            StartTime = booking.StartTime,
            EndTime = booking.EndTime,
            TotalCourtPrice = booking.TotalCourtPrice,
            ShuttlecockUsedCount = shuttlecockUsedCount,
            ShuttlecockUnitPrice = shuttlecockUnitPrice,
            TotalShuttlecockPrice = totalShuttlecock,
            GrandTotal = grandTotal,
            EloChanges = eloChanges,
            ParticipantBills = booking.MatchParticipants.Select(mp =>
            {
                var info = $"SanCauLong B{booking.Id} {mp.User?.FullName ?? $"U{mp.UserId}"}";
                return new ParticipantBillDto
                {
                    ParticipantId = mp.Id,
                    UserId = mp.UserId,
                    FullName = mp.User?.FullName ?? string.Empty,
                    TeamDisplay = mp.Team == MatchTeam.A ? "Đội A" : "Đội B",
                    AmountToPay = mp.AmountToPay,
                    IsPaid = mp.IsPaid,
                    VietQrUrl = GenerateVietQrUrl(mp.AmountToPay, info)
                };
            }).ToList()
        };
    }
}
