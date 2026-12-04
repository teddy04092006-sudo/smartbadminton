using SmartBadminton.Domain.Enums;

namespace SmartBadminton.Application.DTOs;

public class MatchmakingSuggestionDto
{
    public int BookingId { get; set; }
    public int CourtId { get; set; }
    public string CourtName { get; set; } = string.Empty;
    public DateOnly BookingDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string HostName { get; set; } = string.Empty;
    public double AverageMatchElo { get; set; }
    public int EloDifference { get; set; }
    public bool IsRecommended { get; set; }
    public int NeededPlayersCount { get; set; }
    public decimal EstimatedPricePerPlayer { get; set; }
    public List<MatchParticipantDto> Participants { get; set; } = new();
}

public class JoinMatchRequest
{
    public int UserId { get; set; }
    public MatchTeam? PreferredTeam { get; set; }
}

public class CompleteMatchRequest
{
    public MatchTeam? WinningTeam { get; set; } // null = Hòa
    public int ShuttlecockUsedCount { get; set; }
    public decimal ShuttlecockUnitPrice { get; set; } = 25000m;
}

public class PlayerEloChangeDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public MatchTeam Team { get; set; }
    public int OldElo { get; set; }
    public int NewElo { get; set; }
    public int EloDelta { get; set; }
    public string NewSkillLevel { get; set; } = string.Empty;
}

public class ParticipantBillDto
{
    public int ParticipantId { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string TeamDisplay { get; set; } = string.Empty;
    public decimal AmountToPay { get; set; }
    public bool IsPaid { get; set; }
    public string VietQrUrl { get; set; } = string.Empty;
}

public class BillingSummaryDto
{
    public int BookingId { get; set; }
    public string CourtName { get; set; } = string.Empty;
    public DateOnly BookingDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public decimal TotalCourtPrice { get; set; }
    public int ShuttlecockUsedCount { get; set; }
    public decimal ShuttlecockUnitPrice { get; set; }
    public decimal TotalShuttlecockPrice { get; set; }
    public decimal GrandTotal { get; set; }
    public List<ParticipantBillDto> ParticipantBills { get; set; } = new();
    public List<PlayerEloChangeDto> EloChanges { get; set; } = new();
}

public class MarkPaidRequest
{
    public bool IsPaid { get; set; } = true;
}
