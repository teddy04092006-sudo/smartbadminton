using SmartBadminton.Domain.Enums;

namespace SmartBadminton.Application.DTOs;

public class CreateBookingRequest
{
    public int CourtId { get; set; }
    public int UserId { get; set; }
    public DateOnly BookingDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsOpenForMatchmaking { get; set; }
    public int NeededPlayersCount { get; set; }
}

public class MatchParticipantDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int EloRating { get; set; }
    public string SkillLevelDisplay { get; set; } = string.Empty;
    public MatchTeam Team { get; set; }
    public string TeamDisplay { get; set; } = string.Empty;
    public int ShuttlecockUsedCount { get; set; }
    public decimal AmountToPay { get; set; }
    public bool IsPaid { get; set; }
}

public class BookingDto
{
    public int Id { get; set; }
    public int CourtId { get; set; }
    public string CourtName { get; set; } = string.Empty;
    public int UserId { get; set; }
    public string HostName { get; set; } = string.Empty;
    public int HostElo { get; set; }
    public DateOnly BookingDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public decimal TotalCourtPrice { get; set; }
    public BookingStatus Status { get; set; }
    public string StatusDisplay { get; set; } = string.Empty;
    public bool IsOpenForMatchmaking { get; set; }
    public int NeededPlayersCount { get; set; }
    public List<MatchParticipantDto> Participants { get; set; } = new();
}

public class TimelineGridResponse
{
    public DateOnly Date { get; set; }
    public List<CourtDto> Courts { get; set; } = new();
    public List<BookingDto> Bookings { get; set; } = new();
}
