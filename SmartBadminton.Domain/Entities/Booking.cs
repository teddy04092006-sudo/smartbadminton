using SmartBadminton.Domain.Enums;

namespace SmartBadminton.Domain.Entities;

public class Booking
{
    public int Id { get; set; }
    public int CourtId { get; set; }
    public int UserId { get; set; }
    public DateOnly BookingDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public decimal TotalCourtPrice { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;
    public bool IsOpenForMatchmaking { get; set; }
    public int NeededPlayersCount { get; set; }

    public Court Court { get; set; } = null!;
    public User User { get; set; } = null!;
    public ICollection<MatchParticipant> MatchParticipants { get; set; } = new List<MatchParticipant>();
}
