using System.Collections.Concurrent;
using SmartBadminton.Application.Common;
using SmartBadminton.Application.DTOs;
using SmartBadminton.Application.Interfaces;
using SmartBadminton.Domain.Entities;
using SmartBadminton.Domain.Enums;

namespace SmartBadminton.Application.Services;

public class BookingService : IBookingService
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> CourtDateLocks = new();
    private static readonly TimeOnly OpenHour = new(6, 0);
    private static readonly TimeOnly CloseHour = new(23, 0);
    private static readonly TimeOnly PeakStart = new(17, 0);
    private static readonly TimeOnly PeakEnd = new(21, 0);

    private readonly IBookingRepository _bookingRepository;
    private readonly ICourtRepository _courtRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRealtimeNotifier _realtimeNotifier;

    public BookingService(
        IBookingRepository bookingRepository,
        ICourtRepository courtRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IRealtimeNotifier realtimeNotifier)
    {
        _bookingRepository = bookingRepository;
        _courtRepository = courtRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<TimelineGridResponse> GetTimelineByDateAsync(DateOnly date, CancellationToken ct = default)
    {
        var courts = await _courtRepository.GetAllAsync(ct);
        var bookings = await _bookingRepository.GetByDateWithDetailsAsync(date, ct);

        return new TimelineGridResponse
        {
            Date = date,
            Courts = courts.Select(DtoMapper.ToCourtDto).ToList(),
            Bookings = bookings.Select(DtoMapper.ToBookingDto).ToList()
        };
    }

    public async Task<BookingDto> GetBookingByIdAsync(int id, CancellationToken ct = default)
    {
        var booking = await _bookingRepository.GetByIdWithDetailsAsync(id, ct)
            ?? throw new NotFoundException($"Không tìm thấy lịch đặt sân với Id = {id}.");
        return DtoMapper.ToBookingDto(booking);
    }

    public async Task<BookingDto> CreateBookingAsync(CreateBookingRequest request, CancellationToken ct = default)
    {
        ValidateBookingTime(request.StartTime, request.EndTime);

        if (request.IsOpenForMatchmaking && request.NeededPlayersCount <= 0)
        {
            throw new BadRequestException("Khi bật ghép trận, số người cần tuyển phải lớn hơn 0.");
        }

        var court = await _courtRepository.GetByIdAsync(request.CourtId, ct)
            ?? throw new NotFoundException($"Không tìm thấy sân với Id = {request.CourtId}.");

        if (court.Status != CourtStatus.Active)
        {
            throw new BadRequestException($"Sân '{court.Name}' hiện đang bảo trì, không thể đặt.");
        }

        var user = await _userRepository.GetByIdAsync(request.UserId, ct)
            ?? throw new NotFoundException($"Không tìm thấy người dùng với Id = {request.UserId}.");

        // Khóa đồng bộ cấp ứng dụng theo (CourtId + BookingDate)
        var lockKey = $"{request.CourtId}_{request.BookingDate:yyyyMMdd}";
        var semaphore = CourtDateLocks.GetOrAdd(lockKey, _ => new SemaphoreSlim(1, 1));

        await semaphore.WaitAsync(ct);
        Booking createdBooking;
        try
        {
            createdBooking = await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                // Khóa mức DB (UPDLOCK, HOLDLOCK trên SQL Server) để chống race condition đa instance
                await _unitOfWork.AcquireCourtDateLockAsync(request.CourtId, request.BookingDate, ct);

                var hasOverlap = await _bookingRepository.HasOverlappingBookingAsync(
                    request.CourtId, request.BookingDate, request.StartTime, request.EndTime, ct);

                if (hasOverlap)
                {
                    throw new ConflictException(
                        $"Xung đột lịch: '{court.Name}' đã có người đặt trong khung giờ {request.StartTime:HH:mm} - {request.EndTime:HH:mm} ngày {request.BookingDate:dd/MM/yyyy}.");
                }

                var totalPrice = CalculateCourtPrice(court, request.StartTime, request.EndTime);

                var booking = new Booking
                {
                    CourtId = request.CourtId,
                    UserId = request.UserId,
                    BookingDate = request.BookingDate,
                    StartTime = request.StartTime,
                    EndTime = request.EndTime,
                    TotalCourtPrice = totalPrice,
                    Status = BookingStatus.Confirmed,
                    IsOpenForMatchmaking = request.IsOpenForMatchmaking,
                    NeededPlayersCount = request.IsOpenForMatchmaking ? request.NeededPlayersCount : 0
                };

                booking.MatchParticipants.Add(new MatchParticipant
                {
                    UserId = user.Id,
                    Team = MatchTeam.A,
                    ShuttlecockUsedCount = 0,
                    AmountToPay = 0m,
                    IsPaid = false
                });

                await _bookingRepository.AddAsync(booking, ct);
                await _unitOfWork.SaveChangesAsync(ct);

                return booking;
            }, ct);
        }
        finally
        {
            semaphore.Release();
        }

        var detailed = await _bookingRepository.GetByIdWithDetailsAsync(createdBooking.Id, ct) ?? createdBooking;

        await _realtimeNotifier.NotifyScheduleUpdatedAsync(
            request.BookingDate,
            detailed.Id,
            "BookingCreated",
            $"{user.FullName} vừa đặt {court.Name} ({request.StartTime:HH:mm}-{request.EndTime:HH:mm}).");

        return DtoMapper.ToBookingDto(detailed);
    }

    public async Task<BookingDto> CancelBookingAsync(int bookingId, int userId, CancellationToken ct = default)
    {
        var booking = await _bookingRepository.GetByIdWithDetailsAsync(bookingId, ct)
            ?? throw new NotFoundException($"Không tìm thấy lịch đặt sân với Id = {bookingId}.");

        if (booking.Status == BookingStatus.Cancelled)
        {
            throw new BadRequestException("Lịch đặt sân này đã bị hủy trước đó.");
        }

        if (booking.Status == BookingStatus.Completed)
        {
            throw new BadRequestException("Không thể hủy trận đấu đã hoàn thành.");
        }

        var actor = await _userRepository.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException($"Không tìm thấy người dùng với Id = {userId}.");

        if (booking.UserId != userId && actor.Role != UserRole.Owner)
        {
            throw new BadRequestException("Chỉ người đặt sân hoặc chủ sân mới có quyền hủy lịch này.");
        }

        booking.Status = BookingStatus.Cancelled;
        booking.IsOpenForMatchmaking = false;
        booking.NeededPlayersCount = 0;

        await _unitOfWork.SaveChangesAsync(ct);

        await _realtimeNotifier.NotifyScheduleUpdatedAsync(
            booking.BookingDate,
            booking.Id,
            "BookingCancelled",
            $"Lịch {booking.Court.Name} ({booking.StartTime:HH:mm}-{booking.EndTime:HH:mm}) đã được hủy.");

        return DtoMapper.ToBookingDto(booking);
    }

    public decimal CalculateCourtPrice(Court court, TimeOnly startTime, TimeOnly endTime)
    {
        decimal total = 0m;
        var current = startTime;

        while (current < endTime)
        {
            var next = current.AddMinutes(30);
            var isPeak = current >= PeakStart && current < PeakEnd;
            var slotPrice = (isPeak ? court.PeakHourPrice : court.BasePricePerHour) / 2m;
            total += slotPrice;
            current = next;
        }

        return total;
    }

    private static void ValidateBookingTime(TimeOnly startTime, TimeOnly endTime)
    {
        if (startTime >= endTime)
        {
            throw new BadRequestException("Giờ kết thúc phải lớn hơn giờ bắt đầu.");
        }

        if (startTime < OpenHour || endTime > CloseHour)
        {
            throw new BadRequestException("Sân chỉ hoạt động trong khung giờ 06:00 - 23:00.");
        }

        if (startTime.Minute is not (0 or 30) || endTime.Minute is not (0 or 30))
        {
            throw new BadRequestException("Khung giờ đặt sân phải theo bội số 30 phút (ví dụ 17:00, 17:30).");
        }
    }
}
