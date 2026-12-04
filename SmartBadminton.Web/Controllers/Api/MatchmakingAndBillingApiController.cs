using Microsoft.AspNetCore.Mvc;
using SmartBadminton.Application.Common;
using SmartBadminton.Application.DTOs;
using SmartBadminton.Application.Interfaces;

namespace SmartBadminton.Web.Controllers.Api;

[ApiController]
[Route("api/matchmaking")]
public class MatchmakingApiController : ControllerBase
{
    private readonly IMatchmakingService _matchmakingService;

    public MatchmakingApiController(IMatchmakingService matchmakingService) =>
        _matchmakingService = matchmakingService;

    [HttpGet("suggestions")]
    public async Task<ActionResult<ApiResponse<List<MatchmakingSuggestionDto>>>> GetSuggestions(
        [FromQuery] int userId,
        [FromQuery] DateOnly? date,
        CancellationToken ct)
    {
        var suggestions = await _matchmakingService.GetSuggestionsAsync(userId, date, ct);
        return Ok(ApiResponse<List<MatchmakingSuggestionDto>>.Ok(suggestions));
    }

    [HttpPost("{bookingId:int}/join")]
    public async Task<ActionResult<ApiResponse<BookingDto>>> JoinMatch(
        int bookingId,
        [FromBody] JoinMatchRequest request,
        CancellationToken ct)
    {
        var updated = await _matchmakingService.JoinMatchAsync(bookingId, request, ct);
        return Ok(ApiResponse<BookingDto>.Ok(updated, "Tham gia ghép trận thành công!"));
    }
}

[ApiController]
[Route("api/billing")]
public class BillingApiController : ControllerBase
{
    private readonly IBillingService _billingService;

    public BillingApiController(IBillingService billingService) => _billingService = billingService;

    [HttpPost("{bookingId:int}/complete")]
    public async Task<ActionResult<ApiResponse<BillingSummaryDto>>> CompleteAndBill(
        int bookingId,
        [FromBody] CompleteMatchRequest request,
        CancellationToken ct)
    {
        var summary = await _billingService.CompleteMatchAndBillAsync(bookingId, request, ct);
        return Ok(ApiResponse<BillingSummaryDto>.Ok(summary, "Đã kết thúc trận, cập nhật Elo và chia tiền VietQR!"));
    }

    [HttpGet("{bookingId:int}")]
    public async Task<ActionResult<ApiResponse<BillingSummaryDto>>> GetSummary(
        int bookingId,
        [FromQuery] decimal shuttlecockUnitPrice = 25000m,
        CancellationToken ct = default)
    {
        var summary = await _billingService.GetBillingSummaryAsync(bookingId, shuttlecockUnitPrice, ct);
        return Ok(ApiResponse<BillingSummaryDto>.Ok(summary));
    }

    [HttpPatch("{bookingId:int}/participants/{participantId:int}/paid")]
    public async Task<ActionResult<ApiResponse<ParticipantBillDto>>> MarkPaid(
        int bookingId,
        int participantId,
        [FromBody] MarkPaidRequest request,
        CancellationToken ct)
    {
        var updated = await _billingService.MarkParticipantPaidAsync(bookingId, participantId, request.IsPaid, ct);
        return Ok(ApiResponse<ParticipantBillDto>.Ok(updated, "Đã cập nhật trạng thái thanh toán."));
    }
}
