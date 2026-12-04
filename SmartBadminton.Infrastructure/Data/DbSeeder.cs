using Microsoft.EntityFrameworkCore;
using SmartBadminton.Domain.Entities;
using SmartBadminton.Domain.Enums;

namespace SmartBadminton.Infrastructure.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        if (await context.Courts.AnyAsync() || await context.Users.AnyAsync())
        {
            return;
        }

        var courts = new List<Court>
        {
            new() { Name = "Sân 1 - Thảm Yonex", BasePricePerHour = 80000m, PeakHourPrice = 130000m, Status = CourtStatus.Active },
            new() { Name = "Sân 2 - Thảm Victor", BasePricePerHour = 80000m, PeakHourPrice = 130000m, Status = CourtStatus.Active },
            new() { Name = "Sân 3 - Thảm Lining", BasePricePerHour = 75000m, PeakHourPrice = 120000m, Status = CourtStatus.Active },
            new() { Name = "Sân 4 - Sân VIP Thảm Đôi", BasePricePerHour = 100000m, PeakHourPrice = 160000m, Status = CourtStatus.Active }
        };

        await context.Courts.AddRangeAsync(courts);
        await context.SaveChangesAsync();

        var users = new List<User>
        {
            new() { FullName = "Nguyễn Minh Quân (Chủ sân)", Email = "owner@smartcourt.vn", PhoneNumber = "0901000001", EloRating = 1350, SkillLevel = SkillLevel.Kha, Role = UserRole.Owner },
            new() { FullName = "Trần Hoàng Nam", Email = "nam.tran@gmail.com", PhoneNumber = "0901000002", EloRating = 1020, SkillLevel = SkillLevel.TrungBinh, Role = UserRole.Player },
            new() { FullName = "Lê Thảo Vy", Email = "vy.le@gmail.com", PhoneNumber = "0901000003", EloRating = 910, SkillLevel = SkillLevel.MoiChoi, Role = UserRole.Player },
            new() { FullName = "Phạm Đức Anh", Email = "anh.pham@gmail.com", PhoneNumber = "0901000004", EloRating = 1180, SkillLevel = SkillLevel.Kha, Role = UserRole.Player },
            new() { FullName = "Vũ Hải Đăng", Email = "dang.vu@gmail.com", PhoneNumber = "0901000005", EloRating = 1460, SkillLevel = SkillLevel.ChuyenNghiep, Role = UserRole.Player },
            new() { FullName = "Đặng Ngọc Mai", Email = "mai.dang@gmail.com", PhoneNumber = "0901000006", EloRating = 1080, SkillLevel = SkillLevel.TrungBinh, Role = UserRole.Player },
            new() { FullName = "Bùi Quốc Bảo", Email = "bao.bui@gmail.com", PhoneNumber = "0901000007", EloRating = 1240, SkillLevel = SkillLevel.Kha, Role = UserRole.Player },
            new() { FullName = "Hoàng Gia Huy", Email = "huy.hoang@gmail.com", PhoneNumber = "0901000008", EloRating = 870, SkillLevel = SkillLevel.MoiChoi, Role = UserRole.Player },
            new() { FullName = "Ngô Thanh Tùng", Email = "tung.ngo@gmail.com", PhoneNumber = "0901000009", EloRating = 1390, SkillLevel = SkillLevel.Kha, Role = UserRole.Player },
            new() { FullName = "Đỗ Khánh Linh", Email = "linh.do@gmail.com", PhoneNumber = "0901000010", EloRating = 1000, SkillLevel = SkillLevel.TrungBinh, Role = UserRole.Player },
            new() { FullName = "Trương Tuấn Kiệt", Email = "kiet.truong@gmail.com", PhoneNumber = "0901000011", EloRating = 1520, SkillLevel = SkillLevel.ChuyenNghiep, Role = UserRole.Player }
        };

        await context.Users.AddRangeAsync(users);
        await context.SaveChangesAsync();

        var today = DateOnly.FromDateTime(DateTime.Now);
        var tomorrow = today.AddDays(1);

        var bookings = new List<Booking>
        {
            // Sân 1: Đã đặt cố định (không tuyển người) 08:00 - 10:00 hôm nay
            new()
            {
                CourtId = courts[0].Id,
                UserId = users[4].Id, // Vũ Hải Đăng (1460)
                BookingDate = today,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(10, 0),
                TotalCourtPrice = 160000m,
                Status = BookingStatus.Confirmed,
                IsOpenForMatchmaking = false,
                NeededPlayersCount = 0
            },
            // Sân 2: Đang mở kèo ghép trận 17:30 - 19:30 hôm nay (giờ cao điểm)
            new()
            {
                CourtId = courts[1].Id,
                UserId = users[1].Id, // Trần Hoàng Nam (1020)
                BookingDate = today,
                StartTime = new TimeOnly(17, 30),
                EndTime = new TimeOnly(19, 30),
                TotalCourtPrice = 260000m,
                Status = BookingStatus.Confirmed,
                IsOpenForMatchmaking = true,
                NeededPlayersCount = 2
            },
            // Sân 3: Đang mở kèo ghép trận 19:00 - 21:00 hôm nay (trình độ Khá)
            new()
            {
                CourtId = courts[2].Id,
                UserId = users[3].Id, // Phạm Đức Anh (1180)
                BookingDate = today,
                StartTime = new TimeOnly(19, 0),
                EndTime = new TimeOnly(21, 0),
                TotalCourtPrice = 240000m,
                Status = BookingStatus.Confirmed,
                IsOpenForMatchmaking = true,
                NeededPlayersCount = 1
            },
            // Sân 4: Đang mở kèo ghép trận 18:00 - 20:00 ngày mai (VIP)
            new()
            {
                CourtId = courts[3].Id,
                UserId = users[8].Id, // Ngô Thanh Tùng (1390)
                BookingDate = tomorrow,
                StartTime = new TimeOnly(18, 0),
                EndTime = new TimeOnly(20, 0),
                TotalCourtPrice = 320000m,
                Status = BookingStatus.Confirmed,
                IsOpenForMatchmaking = true,
                NeededPlayersCount = 2
            }
        };

        await context.Bookings.AddRangeAsync(bookings);
        await context.SaveChangesAsync();

        var participants = new List<MatchParticipant>
        {
            // Booking 1 (Sân 1 - Đã đủ người đánh đơn/đôi nội bộ)
            new() { BookingId = bookings[0].Id, UserId = users[4].Id, Team = MatchTeam.A, ShuttlecockUsedCount = 0, AmountToPay = 0m, IsPaid = false },
            new() { BookingId = bookings[0].Id, UserId = users[10].Id, Team = MatchTeam.B, ShuttlecockUsedCount = 0, AmountToPay = 0m, IsPaid = false },

            // Booking 2 (Sân 2 - 2/4 người, cần thêm 2 người)
            new() { BookingId = bookings[1].Id, UserId = users[1].Id, Team = MatchTeam.A, ShuttlecockUsedCount = 0, AmountToPay = 0m, IsPaid = false },
            new() { BookingId = bookings[1].Id, UserId = users[5].Id, Team = MatchTeam.B, ShuttlecockUsedCount = 0, AmountToPay = 0m, IsPaid = false },

            // Booking 3 (Sân 3 - 3/4 người, cần thêm 1 người)
            new() { BookingId = bookings[2].Id, UserId = users[3].Id, Team = MatchTeam.A, ShuttlecockUsedCount = 0, AmountToPay = 0m, IsPaid = false },
            new() { BookingId = bookings[2].Id, UserId = users[6].Id, Team = MatchTeam.A, ShuttlecockUsedCount = 0, AmountToPay = 0m, IsPaid = false },
            new() { BookingId = bookings[2].Id, UserId = users[9].Id, Team = MatchTeam.B, ShuttlecockUsedCount = 0, AmountToPay = 0m, IsPaid = false },

            // Booking 4 (Sân 4 ngày mai - 2/4 người, cần thêm 2 người)
            new() { BookingId = bookings[3].Id, UserId = users[8].Id, Team = MatchTeam.A, ShuttlecockUsedCount = 0, AmountToPay = 0m, IsPaid = false },
            new() { BookingId = bookings[3].Id, UserId = users[6].Id, Team = MatchTeam.B, ShuttlecockUsedCount = 0, AmountToPay = 0m, IsPaid = false }
        };

        await context.MatchParticipants.AddRangeAsync(participants);
        await context.SaveChangesAsync();
    }
}
