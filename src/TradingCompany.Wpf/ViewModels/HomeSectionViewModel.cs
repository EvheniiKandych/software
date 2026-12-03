using TradingCompany.Wpf.Infrastructure;

namespace TradingCompany.Wpf.ViewModels;

public sealed class HomeSectionViewModel : ObservableObject
{
    private readonly IUserSessionService _sessionService;

    public HomeSectionViewModel(IUserSessionService sessionService, Action openSellerWorkspaceAction)
    {
        _sessionService = sessionService;
        OpenSellerWorkspaceCommand = new RelayCommand(
            _ => openSellerWorkspaceAction(),
            _ => IsSeller);
    }

    public string FullName => _sessionService.CurrentUser?.FullName ?? "Гість";

    public string Username => _sessionService.CurrentUser?.Username ?? "-";

    public string RoleDisplayName => _sessionService.CurrentUser?.RoleName switch
    {
        "Seller" => "Продавець товару (Варіант 9)",
        "Admin" => "Адміністратор",
        "Customer" => "Покупець",
        var other => other ?? "Невідома роль"
    };

    public bool IsSeller => _sessionService.IsSeller;

    public bool IsNotSeller => !IsSeller;

    public RelayCommand OpenSellerWorkspaceCommand { get; }

    public void RefreshUserInfo()
    {
        OnPropertyChanged(nameof(FullName));
        OnPropertyChanged(nameof(Username));
        OnPropertyChanged(nameof(RoleDisplayName));
        OnPropertyChanged(nameof(IsSeller));
        OnPropertyChanged(nameof(IsNotSeller));
        OpenSellerWorkspaceCommand.RaiseCanExecuteChanged();
    }
}
