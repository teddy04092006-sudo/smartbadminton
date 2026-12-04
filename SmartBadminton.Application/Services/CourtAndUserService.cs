using SmartBadminton.Application.Common;
using SmartBadminton.Application.DTOs;
using SmartBadminton.Application.Interfaces;

namespace SmartBadminton.Application.Services;

public class CourtService : ICourtService
{
    private readonly ICourtRepository _courtRepository;

    public CourtService(ICourtRepository courtRepository)
    {
        _courtRepository = courtRepository;
    }

    public async Task<List<CourtDto>> GetAllCourtsAsync(CancellationToken ct = default)
    {
        var courts = await _courtRepository.GetAllAsync(ct);
        return courts.Select(DtoMapper.ToCourtDto).ToList();
    }
}

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;

    public UserService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<List<UserDto>> GetAllUsersAsync(CancellationToken ct = default)
    {
        var users = await _userRepository.GetAllAsync(ct);
        return users.Select(DtoMapper.ToUserDto).ToList();
    }

    public async Task<UserDto> GetUserByIdAsync(int id, CancellationToken ct = default)
    {
        var user = await _userRepository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Không tìm thấy người chơi với Id = {id}.");
        return DtoMapper.ToUserDto(user);
    }
}
