using Microsoft.AspNetCore.Mvc;
using SmartBadminton.Application.Common;
using SmartBadminton.Application.DTOs;
using SmartBadminton.Application.Interfaces;

namespace SmartBadminton.Web.Controllers.Api;

[ApiController]
[Route("api/courts")]
public class CourtsApiController : ControllerBase
{
    private readonly ICourtService _courtService;

    public CourtsApiController(ICourtService courtService) => _courtService = courtService;

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<CourtDto>>>> GetAll(CancellationToken ct)
    {
        var courts = await _courtService.GetAllCourtsAsync(ct);
        return Ok(ApiResponse<List<CourtDto>>.Ok(courts));
    }
}

[ApiController]
[Route("api/users")]
public class UsersApiController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersApiController(IUserService userService) => _userService = userService;

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<UserDto>>>> GetAll(CancellationToken ct)
    {
        var users = await _userService.GetAllUsersAsync(ct);
        return Ok(ApiResponse<List<UserDto>>.Ok(users));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<UserDto>>> GetById(int id, CancellationToken ct)
    {
        var user = await _userService.GetUserByIdAsync(id, ct);
        return Ok(ApiResponse<UserDto>.Ok(user));
    }
}
