using TradingCompany.Wpf.Infrastructure;

namespace TradingCompany.Wpf.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private readonly IUserSessionService _sessionService;
    private ObservableObject _currentSection;
    private string? _accessWarningMessage;

    public MainWindowViewModel(
        IUserSessionService sessionService,
        SellerOrdersViewModel sellerOrdersViewModel)
    {
        _sessionService = sessionService;
        SellerOrders = sellerOrdersViewModel;
        HomeSection = new HomeSectionViewModel(sessionService, () => _ = NavigateToSellerOrdersAsync());

        _currentSection = HomeSection;

        ShowHomeCommand = new RelayCommand(_ => ShowHome());
        ShowSellerOrdersCommand = new AsyncRelayCommand(
            _ => NavigateToSellerOrdersAsync(),
            _ => IsSeller);
        LogoutCommand = new RelayCommand(_ => ExecuteLogout());

        _sessionService.SessionChanged += (_, _) => RefreshSessionState();
    }

    public event EventHandler? LogoutRequested;

    public HomeSectionViewModel HomeSection { get; }

    public SellerOrdersViewModel SellerOrders { get; }

    public ObservableObject CurrentSection
    {
        get => _currentSection;
        private set
        {
            if (SetProperty(ref _currentSection, value))
            {
                OnPropertyChanged(nameof(IsHomeActive));
                OnPropertyChanged(nameof(IsSellerOrdersActive));
            }
        }
    }

    public bool IsHomeActive => ReferenceEquals(CurrentSection, HomeSection);

    public bool IsSellerOrdersActive => ReferenceEquals(CurrentSection, SellerOrders);

    public bool IsSeller => _sessionService.IsSeller;

    public string CurrentUserDisplay =>
        _sessionService.CurrentUser is null
            ? "Не авторизовано"
            : $"{_sessionService.CurrentUser.FullName} ({_sessionService.CurrentUser.Username})";

    public string CurrentRoleBadge =>
        _sessionService.CurrentUser?.RoleName switch
        {
            "Seller" => "Продавець товару",
            "Admin" => "Адміністратор",
            "Customer" => "Покупець",
            var role => role ?? "Гість"
        };

    public string? AccessWarningMessage
    {
        get => _accessWarningMessage;
        private set
        {
            if (SetProperty(ref _accessWarningMessage, value))
            {
                OnPropertyChanged(nameof(HasAccessWarning));
            }
        }
    }

    public bool HasAccessWarning => !string.IsNullOrWhiteSpace(AccessWarningMessage);

    public RelayCommand ShowHomeCommand { get; }

    public AsyncRelayCommand ShowSellerOrdersCommand { get; }

    public RelayCommand LogoutCommand { get; }

    public void ShowHome()
    {
        AccessWarningMessage = null;
        HomeSection.RefreshUserInfo();
        CurrentSection = HomeSection;
    }

    public async Task NavigateToSellerOrdersAsync()
    {
        if (!_sessionService.IsAuthenticated || !_sessionService.IsSeller)
        {
            AccessWarningMessage = "Доступ заборонено: сторінка замовлень продавця доступна лише користувачам із роллю «Продавець товару».";
            CurrentSection = HomeSection;
            return;
        }

        AccessWarningMessage = null;
        CurrentSection = SellerOrders;
        await SellerOrders.InitializeWorkspaceAsync();
    }

    private void ExecuteLogout()
    {
        AccessWarningMessage = null;
        _sessionService.SignOut();
        CurrentSection = HomeSection;
        LogoutRequested?.Invoke(this, EventArgs.Empty);
    }

    private void RefreshSessionState()
    {
        HomeSection.RefreshUserInfo();
        OnPropertyChanged(nameof(IsSeller));
        OnPropertyChanged(nameof(CurrentUserDisplay));
        OnPropertyChanged(nameof(CurrentRoleBadge));
        ShowSellerOrdersCommand.RaiseCanExecuteChanged();
    }
}
