using TradingCompany.BLL.DTOs;

namespace TradingCompany.Wpf.Infrastructure;

public interface IUserSessionService
{
    AuthenticatedUserDto? CurrentUser { get; }

    bool IsAuthenticated { get; }

    bool IsSeller { get; }

    event EventHandler? SessionChanged;

    void SignIn(AuthenticatedUserDto user);

    void SignOut();
}

public sealed class UserSessionService : IUserSessionService
{
    public AuthenticatedUserDto? CurrentUser { get; private set; }

    public bool IsAuthenticated => CurrentUser is not null;

    public bool IsSeller => CurrentUser?.IsSeller == true;

    public event EventHandler? SessionChanged;

    public void SignIn(AuthenticatedUserDto user)
    {
        CurrentUser = user ?? throw new ArgumentNullException(nameof(user));
        SessionChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SignOut()
    {
        CurrentUser = null;
        SessionChanged?.Invoke(this, EventArgs.Empty);
    }
}
