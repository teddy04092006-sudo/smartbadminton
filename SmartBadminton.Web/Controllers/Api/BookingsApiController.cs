using Microsoft.AspNetCore.Mvc;
using SmartBadminton.Application.Common;
using SmartBadminton.Application.DTOs;
using SmartBadminton.Application.Interfaces;

namespace SmartBadminton.Web.Controllers.Api;

[ApiController]
[Route("api/bookings")]
public class BookingsApiController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsApiController(IBookingService bookingService) => _bookingService = bookingService;

    [HttpGet("timeline")]
    public async Task<ActionResult<ApiResponse<TimelineGridResponse>>> GetTimeline(
        [FromQuery] DateOnly? date,
        CancellationToken ct)
    {
        var targetDate = date ?? DateOnly.FromDateTime(DateTime.Now);
        var result = await _bookingService.GetTimelineByDateAsync(targetDate, ct);
        return Ok(ApiResponse<TimelineGridResponse>.Ok(result));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<BookingDto>>> GetById(int id, CancellationToken ct)
    {
        var booking = await _bookingService.GetBookingByIdAsync(id, ct);
        return Ok(ApiResponse<BookingDto>.Ok(booking));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<BookingDto>>> Create(
        [FromBody] CreateBookingRequest request,
        CancellationToken ct)
    {
        var created = await _bookingService.CreateBookingAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id },
            ApiResponse<BookingDto>.Ok(created, "Đặt sân thành công!"));
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<ApiResponse<BookingDto>>> Cancel(
        int id,
        [FromQuery] int userId,
        CancellationToken ct)
    {
        var cancelled = await _bookingService.CancelBookingAsync(id, userId, ct);
        return Ok(ApiResponse<BookingDto>.Ok(cancelled, "Đã hủy lịch đặt sân."));
    }
}
