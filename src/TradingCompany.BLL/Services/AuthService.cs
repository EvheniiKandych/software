using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TradingCompany.BLL.Common;
using TradingCompany.BLL.DTOs;
using TradingCompany.BLL.Interfaces;
using TradingCompany.DAL.Data;
using TradingCompany.DAL.Security;

namespace TradingCompany.BLL.Services;

public sealed class AuthService : IAuthService
{
    private readonly AppDbContext _dbContext;
    private readonly IMapper _mapper;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        AppDbContext dbContext,
        IMapper mapper,
        ILogger<AuthService> logger)
    {
        _dbContext = dbContext;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ServiceResult<AuthenticatedUserDto>> AuthenticateAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            return ServiceResult<AuthenticatedUserDto>.Failure("Введіть ім'я користувача та пароль.");
        }

        var normalizedUsername = username.Trim();

        var user = await _dbContext.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Username == normalizedUsername, cancellationToken);

        if (user is null || !PasswordHasherService.VerifyPassword(password, user.PasswordHash))
        {
            // Логуємо лише логін без пароля чи секретів
            _logger.LogWarning("Невдала спроба входу для користувача {Username}.", normalizedUsername);
            return ServiceResult<AuthenticatedUserDto>.Failure("Невірне ім'я користувача або пароль.");
        }

        if (!user.IsActive)
        {
            _logger.LogWarning("Спроба входу у деактивований обліковий запис {Username} (UserId={UserId}).", user.Username, user.Id);
            return ServiceResult<AuthenticatedUserDto>.Failure("Обліковий запис деактивовано. Зверніться до адміністратора.");
        }

        var dto = _mapper.Map<AuthenticatedUserDto>(user);
        _logger.LogInformation(
            "Користувач {Username} (UserId={UserId}, Role={Role}) успішно увійшов у систему.",
            dto.Username,
            dto.Id,
            dto.RoleName);

        return ServiceResult<AuthenticatedUserDto>.Success(dto);
    }

    public async Task<AuthenticatedUserDto?> GetActiveUserByIdAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
        {
            return null;
        }

        var user = await _dbContext.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, cancellationToken);

        return user is null ? null : _mapper.Map<AuthenticatedUserDto>(user);
    }
}
