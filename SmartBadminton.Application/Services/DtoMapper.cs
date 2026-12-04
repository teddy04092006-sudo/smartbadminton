using SmartBadminton.Application.DTOs;
using SmartBadminton.Domain.Entities;
using SmartBadminton.Domain.Enums;

namespace SmartBadminton.Application.Services;

internal static class DtoMapper
{
    public static CourtDto ToCourtDto(Court court) => new()
    {
        Id = court.Id,
        Name = court.Name,
        BasePricePerHour = court.BasePricePerHour,
        PeakHourPrice = court.PeakHourPrice,
        Status = court.Status,
        StatusDisplay = court.Status == CourtStatus.Active ? "Hoạt động" : "Bảo trì"
    };

    public static UserDto ToUserDto(User user) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Email = user.Email,
        PhoneNumber = user.PhoneNumber,
        EloRating = user.EloRating,
        SkillLevel = user.SkillLevel,
        SkillLevelDisplay = User.GetSkillLevelDisplay(user.SkillLevel),
        Role = user.Role
    };

    public static MatchParticipantDto ToParticipantDto(MatchParticipant mp) => new()
    {
        Id = mp.Id,
        UserId = mp.UserId,
        FullName = mp.User?.FullName ?? string.Empty,
        EloRating = mp.User?.EloRating ?? 1000,
        SkillLevelDisplay = mp.User != null ? User.GetSkillLevelDisplay(mp.User.SkillLevel) : "Mới chơi",
        Team = mp.Team,
        TeamDisplay = mp.Team == MatchTeam.A ? "Đội A" : "Đội B",
        ShuttlecockUsedCount = mp.ShuttlecockUsedCount,
        AmountToPay = mp.AmountToPay,
        IsPaid = mp.IsPaid
    };

    public static BookingDto ToBookingDto(Booking b) => new()
    {
        Id = b.Id,
        CourtId = b.CourtId,
        CourtName = b.Court?.Name ?? string.Empty,
        UserId = b.UserId,
        HostName = b.User?.FullName ?? string.Empty,
        HostElo = b.User?.EloRating ?? 1000,
        BookingDate = b.BookingDate,
        StartTime = b.StartTime,
        EndTime = b.EndTime,
        TotalCourtPrice = b.TotalCourtPrice,
        Status = b.Status,
        StatusDisplay = b.Status switch
        {
            BookingStatus.Pending => "Chờ xác nhận",
            BookingStatus.Confirmed => "Đã xác nhận",
            BookingStatus.Completed => "Đã hoàn thành",
            BookingStatus.Cancelled => "Đã hủy",
            _ => b.Status.ToString()
        },
        IsOpenForMatchmaking = b.IsOpenForMatchmaking,
        NeededPlayersCount = b.NeededPlayersCount,
        Participants = b.MatchParticipants.Select(ToParticipantDto).ToList()
    };
}
