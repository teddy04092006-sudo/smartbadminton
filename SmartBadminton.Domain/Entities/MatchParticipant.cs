using SmartBadminton.Domain.Enums;

namespace SmartBadminton.Domain.Entities;

public class MatchParticipant
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public int UserId { get; set; }
    public MatchTeam Team { get; set; } = MatchTeam.A;
    public int ShuttlecockUsedCount { get; set; }
    public decimal AmountToPay { get; set; }
    public bool IsPaid { get; set; }

    public Booking Booking { get; set; } = null!;
    public User User { get; set; } = null!;
}
