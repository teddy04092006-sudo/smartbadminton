using SmartBadminton.Domain.Enums;

namespace SmartBadminton.Application.DTOs;

public class CourtDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal BasePricePerHour { get; set; }
    public decimal PeakHourPrice { get; set; }
    public CourtStatus Status { get; set; }
    public string StatusDisplay { get; set; } = string.Empty;
}

public class UserDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public int EloRating { get; set; }
    public SkillLevel SkillLevel { get; set; }
    public string SkillLevelDisplay { get; set; } = string.Empty;
    public UserRole Role { get; set; }
}
