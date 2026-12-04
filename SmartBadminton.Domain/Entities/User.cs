using SmartBadminton.Domain.Enums;

namespace SmartBadminton.Domain.Entities;

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public int EloRating { get; set; } = 1000;
    public SkillLevel SkillLevel { get; set; } = SkillLevel.MoiChoi;
    public UserRole Role { get; set; } = UserRole.Player;

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<MatchParticipant> MatchParticipants { get; set; } = new List<MatchParticipant>();

    public static SkillLevel CalculateSkillLevel(int elo) => elo switch
    {
        < 950 => SkillLevel.MoiChoi,
        < 1150 => SkillLevel.TrungBinh,
        < 1400 => SkillLevel.Kha,
        _ => SkillLevel.ChuyenNghiep
    };

    public static string GetSkillLevelDisplay(SkillLevel level) => level switch
    {
        SkillLevel.MoiChoi => "Mới chơi",
        SkillLevel.TrungBinh => "Trung bình",
        SkillLevel.Kha => "Khá",
        SkillLevel.ChuyenNghiep => "Chuyên nghiệp",
        _ => "Mới chơi"
    };
}
