using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TradingCompany.BLL.Interfaces;
using TradingCompany.Wpf.Infrastructure;

namespace TradingCompany.Wpf.ViewModels;

public sealed class LoginViewModel : ObservableObject
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IUserSessionService _sessionService;
    private readonly ILogger<LoginViewModel> _logger;

    private string _username = "seller1";
    private string _password = string.Empty;
    private bool _isBusy;
    private string? _errorMessage;

    public LoginViewModel(
        IServiceScopeFactory scopeFactory,
        IUserSessionService sessionService,
        ILogger<LoginViewModel> logger)
    {
        _scopeFactory = scopeFactory;
        _sessionService = sessionService;
        _logger = logger;

        LoginCommand = new AsyncRelayCommand(_ => ExecuteLoginAsync(), _ => !IsBusy);
    }

    public event EventHandler? LoginSucceeded;

    public string Username
    {
        get => _username;
        set => SetProperty(ref _username, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                LoginCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public AsyncRelayCommand LoginCommand { get; }

    public async Task ExecuteLoginAsync()
    {
        ErrorMessage = null;

        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrEmpty(Password))
        {
            ErrorMessage = "Введіть ім'я користувача та пароль.";
            return;
        }

        IsBusy = true;
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();

            var result = await authService.AuthenticateAsync(Username, Password);
            if (!result.IsSuccess || result.Value is null)
            {
                ErrorMessage = result.ErrorMessage ?? "Не вдалося виконати вхід.";
                return;
            }

            Password = string.Empty;
            _sessionService.SignIn(result.Value);
            LoginSucceeded?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка підключення до БД під час входу у WPF.");
            ErrorMessage = "Не вдалося підключитися до бази даних. Перевірте запущений SQL Server та рядок підключення.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
