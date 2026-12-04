namespace SmartBadminton.Domain.Enums;

public enum SkillLevel
{
    MoiChoi = 0,       // Mới chơi (< 950 Elo)
    TrungBinh = 1,     // Trung bình (950 - 1149 Elo)
    Kha = 2,           // Khá (1150 - 1399 Elo)
    ChuyenNghiep = 3   // Chuyên nghiệp (>= 1400 Elo)
}

public enum UserRole
{
    Player = 0,
    Owner = 1
}

public enum CourtStatus
{
    Active = 0,
    Maintenance = 1
}

public enum BookingStatus
{
    Pending = 0,
    Confirmed = 1,
    Completed = 2,
    Cancelled = 3
}

public enum MatchTeam
{
    A = 0,
    B = 1
}
