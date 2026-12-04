using SmartBadminton.Domain.Enums;

namespace SmartBadminton.Domain.Entities;

public class Court
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal BasePricePerHour { get; set; }
    public decimal PeakHourPrice { get; set; }
    public CourtStatus Status { get; set; } = CourtStatus.Active;

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
