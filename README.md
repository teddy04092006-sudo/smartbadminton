# 🏸 SmartCourt Cầu Lông — Smart Court Booking & Matchmaking System

**Hệ thống Điều phối & Khớp lệnh Đặt sân Cầu lông Thông minh** được xây dựng trên nền tảng **ASP.NET Core 8 (Web API + MVC)**, **Entity Framework Core 8**, **SQL Server**, **SignalR (Real-time)** và **Bootstrap 5**.

> A full-stack N-Layer / Clean Architecture badminton court scheduling, Elo-based matchmaking, real-time SignalR synchronization, and automated VietQR bill-splitting platform.

---

## ✨ Tính năng nổi bật (Key Features)

1. **Chống đặt trùng lịch tuyệt đối (Concurrency-Safe Booking):**
   - Kết hợp khóa đồng bộ `SemaphoreSlim` theo `(CourtId + BookingDate)` ở tầng ứng dụng và SQL Server Transaction (`IsolationLevel.Serializable` + `UPDLOCK, HOLDLOCK`) ở tầng CSDL.
   - Tự động tính giá sân theo khung **Giờ thường** và **Giờ cao điểm (17:00 - 21:00)** theo từng block 30 phút.
2. **Khớp lệnh Ghép trận thông minh theo Elo (Elo Matchmaking):**
   - Gợi ý các kèo đang mở (`IsOpenForMatchmaking = true`) ưu tiên độ chênh lệch `|AvgMatchElo - UserElo| <= 150`.
   - Tự động cập nhật điểm **Elo** và xếp hạng trình độ (*Mới chơi, Trung bình, Khá, Chuyên nghiệp*) sau khi kết thúc trận đấu theo công thức Elo chuẩn ($K = 32$).
3. **Chia tiền tự động & Sinh mã VietQR động (Auto Billing & VietQR):**
   - Tính tổng chi phí: `Tiền sân + (Số quả cầu × Đơn giá cầu)`, chia đều cho tất cả người chơi tham gia.
   - Sinh URL ảnh **VietQR** động cho từng người chơi (`https://img.vietqr.io/image/MB-0123456789-compact2.png?amount=...&addInfo=...`) để quét thanh toán ngay lập tức.
4. **Cập nhật Real-time với SignalR (`CourtHub`):**
   - Mọi thao tác đặt sân, hủy lịch, tham gia ghép trận, hoặc hoàn tất thanh toán được đẩy tức thì tới tất cả trình duyệt đang mở mà không cần tải lại trang.
5. **Giao diện Timeline Grid trực quan:**
   - Trục dọc: Khung giờ `06:00 - 23:00` (slot 30 phút); Trục ngang: Danh sách sân (`Sân 1 - Sân 4`).
   - Phân biệt màu sắc rõ ràng: **Trống (Xanh lá)**, **Đã đặt (Đỏ)**, **Đang tuyển người ghép trận (Vàng cam)**, **Hoàn thành (Xám)**.

---

## 🏛️ Kiến trúc hệ thống (N-Layer / Clean Architecture)

```mermaid
flowchart TD
    UI["ASP.NET Core MVC + Bootstrap 5 + SignalR Client"] --> API["SmartBadminton.Web (API Controllers & CourtHub)"]
    API --> MW["GlobalExceptionMiddleware (ApiResponse&lt;T&gt;)"]
    MW --> APP["SmartBadminton.Application (Services & DTOs)"]
    APP --> DOM["SmartBadminton.Domain (Entities & Enums)"]
    APP --> INFRA["SmartBadminton.Infrastructure (EF Core 8, Repositories, UnitOfWork)"]
    INFRA --> DB[("SQL Server 2022 / LocalDB")]
```

---

## 🔒 Luồng chống đặt trùng lịch đồng thời (Anti-Double-Booking Flow)

```mermaid
sequenceDiagram
    participant U1 as Người chơi A (t=0ms)
    participant U2 as Người chơi B (t=0ms)
    participant SVC as BookingService
    participant LOCK as SemaphoreSlim (CourtId+Date)
    participant DB as SQL Server (Serializable + UPDLOCK)

    par Request đồng thời
        U1->>SVC: POST /api/bookings (Sân 1, 18:00-19:00)
        U2->>SVC: POST /api/bookings (Sân 1, 18:00-19:00)
    end

    SVC->>LOCK: WaitAsync()
    Note over U1,LOCK: Người chơi A vào trước
    LOCK->>DB: BEGIN TRAN + SELECT WITH (UPDLOCK, HOLDLOCK)
    DB-->>SVC: Không có xung đột -> INSERT Booking + COMMIT
    SVC-->>U1: 201 Created (Đặt sân thành công)
    SVC->>LOCK: Release()

    Note over U2,LOCK: Người chơi B được mở khóa
    LOCK->>DB: BEGIN TRAN + SELECT WITH (UPDLOCK, HOLDLOCK)
    DB-->>SVC: Phát hiện trùng khung giờ!
    SVC-->>U2: 409 Conflict (ApiResponse JSON)
```

---

## 🗄️ Sơ đồ Thực thể Quan hệ (ERD)

```mermaid
erDiagram
    USERS ||--o{ BOOKINGS : "hosts"
    COURTS ||--o{ BOOKINGS : "reserved_in"
    BOOKINGS ||--o{ MATCH_PARTICIPANTS : "includes"
    USERS ||--o{ MATCH_PARTICIPANTS : "joins"

    USERS {
        int Id PK
        string FullName
        string Email UK
        string PhoneNumber
        int EloRating
        string SkillLevel
        string Role
    }

    COURTS {
        int Id PK
        string Name
        decimal BasePricePerHour
        decimal PeakHourPrice
        string Status
    }

    BOOKINGS {
        int Id PK
        int CourtId FK
        int UserId FK
        date BookingDate
        time StartTime
        time EndTime
        decimal TotalCourtPrice
        string Status
        bool IsOpenForMatchmaking
        int NeededPlayersCount
    }

    MATCH_PARTICIPANTS {
        int Id PK
        int BookingId FK
        int UserId FK
        string Team
        int ShuttlecockUsedCount
        decimal AmountToPay
        bool IsPaid
    }
```

---

## 🚀 Hướng dẫn cài đặt & Chạy dự án (Quick Start)

### Cách 1: Chạy bằng Docker Compose (Khuyên dùng)
Chỉ cần cài đặt Docker Desktop, chạy lệnh sau tại thư mục gốc dự án:

```bash
docker-compose up -d --build
```

- Hệ thống tự động khởi tạo **SQL Server 2022**, chạy **EF Core Migration** và **Seed Data** (4 sân, 11 người dùng, lịch & kèo mẫu).
- Truy cập giao diện web tại: `http://localhost:8080`
- Truy cập Swagger API Docs tại: `http://localhost:8080/swagger`

### Cách 2: Chạy bằng .NET CLI hoặc Visual Studio 2022
Yêu cầu: **.NET 8 SDK** và **SQL Server / LocalDB** (`(localdb)\mssqllocaldb`).

```bash
# 1. Restore & Build
dotnet restore
dotnet build

# 2. Chạy Unit & Concurrency Tests
dotnet test

# 3. Khởi chạy Web App (tự động Migrate & Seed Data)
dotnet run --project SmartBadminton.Web
```

---

## 📡 Danh sách API Endpoints chính

| Method | Endpoint | Mô tả |
|---|---|---|
| `GET` | `/api/courts` | Lấy danh sách sân cầu lông |
| `GET` | `/api/users` | Lấy danh sách người chơi & Elo |
| `GET` | `/api/bookings/timeline?date=YYYY-MM-DD` | Lấy dữ liệu lưới lịch theo ngày |
| `POST` | `/api/bookings` | Đặt sân mới (có chống trùng lịch) |
| `POST` | `/api/bookings/{id}/cancel?userId=...` | Hủy lịch đặt sân |
| `GET` | `/api/matchmaking/suggestions?userId=...` | Gợi ý kèo ghép trận theo Elo |
| `POST` | `/api/matchmaking/{bookingId}/join` | Tham gia ghép trận (Đội A/B) |
| `POST` | `/api/billing/{bookingId}/complete` | Kết thúc trận, tính Elo & sinh VietQR |
| `PATCH` | `/api/billing/{bookingId}/participants/{participantId}/paid` | Cập nhật trạng thái đã thanh toán |

## Architecture Overview

SmartCourt Cầu Lông follows Clean / N-Layer Architecture on **ASP.NET Core 8**:
- `SmartBadminton.Domain`: Core entities, value objects, and domain rules.
- `SmartBadminton.Application`: Use cases, concurrency-safe booking (`SemaphoreSlim`), and Elo matchmaking services.
- `SmartBadminton.Infrastructure`: Entity Framework Core 8, SQL Server persistence (`IsolationLevel.Serializable`), and VietQR integration.
- `SmartBadminton.Web`: MVC + Web API controllers and SignalR hubs for real-time court status updates.
- `SmartBadminton.Tests`: Automated unit and integration tests.

## Local Setup & Verification

```bash
# Option 1: Docker Compose
docker-compose up -d --build

# Option 2: .NET 8 CLI
dotnet restore
dotnet build
dotnet test
dotnet run --project SmartBadminton.Web
```

[![CI](https://github.com/teddy04092006-sudo/smartbadminton/actions/workflows/ci.yml/badge.svg)](https://github.com/teddy04092006-sudo/smartbadminton/actions/workflows/ci.yml)
