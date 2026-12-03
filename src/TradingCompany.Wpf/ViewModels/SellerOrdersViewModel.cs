using System.Collections.ObjectModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TradingCompany.BLL.Common;
using TradingCompany.BLL.DTOs;
using TradingCompany.BLL.Interfaces;
using TradingCompany.Wpf.Infrastructure;

namespace TradingCompany.Wpf.ViewModels;

public sealed class EditableOrderItemViewModel : ObservableObject
{
    private readonly Action _onChanged;
    private int _productId;
    private string _productTitle = string.Empty;
    private int _quantity;
    private decimal _unitPrice;

    public EditableOrderItemViewModel(Action onChanged)
    {
        _onChanged = onChanged;
    }

    public int? Id { get; init; }

    public int ProductId
    {
        get => _productId;
        set => SetProperty(ref _productId, value);
    }

    public string ProductTitle
    {
        get => _productTitle;
        set => SetProperty(ref _productTitle, value);
    }

    public int Quantity
    {
        get => _quantity;
        set
        {
            var sanitized = value < 1 ? 1 : value;
            if (SetProperty(ref _quantity, sanitized))
            {
                OnPropertyChanged(nameof(LineTotal));
                _onChanged();
            }
        }
    }

    public decimal UnitPrice
    {
        get => _unitPrice;
        set
        {
            if (SetProperty(ref _unitPrice, value))
            {
                OnPropertyChanged(nameof(LineTotal));
                _onChanged();
            }
        }
    }

    public decimal LineTotal => Quantity * UnitPrice;
}

public sealed class SellerOrdersViewModel : ObservableObject
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IUserSessionService _sessionService;
    private readonly ILogger<SellerOrdersViewModel> _logger;

    private DateTime? _filterDateFrom;
    private DateTime? _filterDateTo;
    private StatusFilterOption _selectedStatusFilter;
    private OrderListItemDto? _selectedOrderSummary;
    private OrderDetailsDto? _selectedOrderDetails;

    private string _editShippingAddress = string.Empty;
    private string _editSellerNotes = string.Empty;
    private ProductLookupDto? _selectedProductToAdd;
    private int _newItemQuantity = 1;

    private StatusChoiceOption? _selectedNextStatus;
    private string _statusChangeComment = string.Empty;

    private bool _isBusy;
    private string? _errorMessage;
    private string? _successMessage;

    public SellerOrdersViewModel(
        IServiceScopeFactory scopeFactory,
        IUserSessionService sessionService,
        ILogger<SellerOrdersViewModel> logger)
    {
        _scopeFactory = scopeFactory;
        _sessionService = sessionService;
        _logger = logger;

        StatusFilterOptions = StatusFilterOption.CreateAllFilterOptions();
        _selectedStatusFilter = StatusFilterOptions[0];

        ApplyFilterCommand = new AsyncRelayCommand(_ => LoadOrdersAsync(preserveSelection: true), _ => !IsBusy);
        ResetFilterCommand = new AsyncRelayCommand(_ => ResetFiltersAndLoadAsync(), _ => !IsBusy);
        RefreshCommand = new AsyncRelayCommand(_ => LoadOrdersAsync(preserveSelection: true), _ => !IsBusy);

        AddItemCommand = new RelayCommand(_ => AddSelectedProductToOrder(), _ => CanEditSelectedOrder && SelectedProductToAdd is not null);
        RemoveItemCommand = new RelayCommand(param => RemoveOrderItem(param as EditableOrderItemViewModel), _ => CanEditSelectedOrder && EditableItems.Count > 1);

        SaveOrderChangesCommand = new AsyncRelayCommand(_ => SaveOrderEditsAsync(), _ => !IsBusy && CanEditSelectedOrder);
        ChangeStatusCommand = new AsyncRelayCommand(_ => ExecuteChangeStatusAsync(), _ => !IsBusy && CanTransitionStatus);
    }

    public IReadOnlyList<StatusFilterOption> StatusFilterOptions { get; }

    public ObservableCollection<OrderListItemDto> Orders { get; } = [];

    public ObservableCollection<ProductLookupDto> CatalogProducts { get; } = [];

    public ObservableCollection<EditableOrderItemViewModel> EditableItems { get; } = [];

    public ObservableCollection<StatusChoiceOption> AllowedNextStatusOptions { get; } = [];

    public ObservableCollection<OrderStatusHistoryDto> AuditHistory { get; } = [];

    public DateTime? FilterDateFrom
    {
        get => _filterDateFrom;
        set => SetProperty(ref _filterDateFrom, value);
    }

    public DateTime? FilterDateTo
    {
        get => _filterDateTo;
        set => SetProperty(ref _filterDateTo, value);
    }

    public StatusFilterOption SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set => SetProperty(ref _selectedStatusFilter, value);
    }

    public OrderListItemDto? SelectedOrderSummary
    {
        get => _selectedOrderSummary;
        set
        {
            if (SetProperty(ref _selectedOrderSummary, value))
            {
                _ = LoadSelectedOrderDetailsAsync(value?.Id);
            }
        }
    }

    public OrderDetailsDto? SelectedOrderDetails
    {
        get => _selectedOrderDetails;
        private set
        {
            if (SetProperty(ref _selectedOrderDetails, value))
            {
                OnPropertyChanged(nameof(HasSelectedOrder));
                OnPropertyChanged(nameof(CanEditSelectedOrder));
                OnPropertyChanged(nameof(IsOrderReadOnly));
                OnPropertyChanged(nameof(CanTransitionStatus));
                RaiseEditorCommandsCanExecute();
            }
        }
    }

    public bool HasSelectedOrder => SelectedOrderDetails is not null;

    public bool CanEditSelectedOrder => SelectedOrderDetails?.CanEdit == true && _sessionService.IsSeller;

    public bool IsOrderReadOnly => HasSelectedOrder && !CanEditSelectedOrder;

    public bool CanTransitionStatus => AllowedNextStatusOptions.Count > 0 && SelectedNextStatus is not null && _sessionService.IsSeller;

    public bool IsOrdersEmpty => !IsBusy && Orders.Count == 0;

    public string EditShippingAddress
    {
        get => _editShippingAddress;
        set => SetProperty(ref _editShippingAddress, value);
    }

    public string EditSellerNotes
    {
        get => _editSellerNotes;
        set => SetProperty(ref _editSellerNotes, value);
    }

    public ProductLookupDto? SelectedProductToAdd
    {
        get => _selectedProductToAdd;
        set
        {
            if (SetProperty(ref _selectedProductToAdd, value))
            {
                AddItemCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public int NewItemQuantity
    {
        get => _newItemQuantity;
        set => SetProperty(ref _newItemQuantity, value < 1 ? 1 : value);
    }

    public decimal DraftTotalAmount => EditableItems.Sum(i => i.LineTotal);

    public StatusChoiceOption? SelectedNextStatus
    {
        get => _selectedNextStatus;
        set
        {
            if (SetProperty(ref _selectedNextStatus, value))
            {
                OnPropertyChanged(nameof(CanTransitionStatus));
                ChangeStatusCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string StatusChangeComment
    {
        get => _statusChangeComment;
        set => SetProperty(ref _statusChangeComment, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(IsOrdersEmpty));
                ApplyFilterCommand.RaiseCanExecuteChanged();
                ResetFilterCommand.RaiseCanExecuteChanged();
                RefreshCommand.RaiseCanExecuteChanged();
                RaiseEditorCommandsCanExecute();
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

    public string? SuccessMessage
    {
        get => _successMessage;
        private set
        {
            if (SetProperty(ref _successMessage, value))
            {
                OnPropertyChanged(nameof(HasSuccess));
            }
        }
    }

    public bool HasSuccess => !string.IsNullOrWhiteSpace(SuccessMessage);

    public AsyncRelayCommand ApplyFilterCommand { get; }
    public AsyncRelayCommand ResetFilterCommand { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public RelayCommand AddItemCommand { get; }
    public RelayCommand RemoveItemCommand { get; }
    public AsyncRelayCommand SaveOrderChangesCommand { get; }
    public AsyncRelayCommand ChangeStatusCommand { get; }

    public async Task InitializeWorkspaceAsync()
    {
        if (!_sessionService.IsSeller)
        {
            ErrorMessage = "Доступ заборонено: сторінка призначена лише для ролі «Продавець товару».";
            return;
        }

        await LoadCatalogProductsAsync();
        await LoadOrdersAsync(preserveSelection: false);
    }

    public async Task LoadOrdersAsync(bool preserveSelection)
    {
        if (!_sessionService.IsSeller)
        {
            ErrorMessage = "Сеанс продавця не активний.";
            return;
        }

        var previousSelectedId = preserveSelection ? SelectedOrderSummary?.Id : null;
        ErrorMessage = null;
        IsBusy = true;

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();

            var filter = new OrderFilterDto
            {
                DateFrom = FilterDateFrom,
                DateTo = FilterDateTo,
                Status = SelectedStatusFilter?.Status
            };

            var result = await orderService.GetOrdersAsync(filter);
            if (!result.IsSuccess || result.Value is null)
            {
                ErrorMessage = result.ErrorMessage ?? "Не вдалося завантажити замовлення.";
                return;
            }

            Orders.Clear();
            foreach (var item in result.Value)
            {
                Orders.Add(item);
            }

            OnPropertyChanged(nameof(IsOrdersEmpty));

            var targetSelection = previousSelectedId.HasValue
                ? Orders.FirstOrDefault(o => o.Id == previousSelectedId.Value) ?? Orders.FirstOrDefault()
                : Orders.FirstOrDefault();

            _selectedOrderSummary = targetSelection;
            OnPropertyChanged(nameof(SelectedOrderSummary));

            if (targetSelection is not null)
            {
                await LoadOrderDetailsCoreAsync(targetSelection.Id);
            }
            else
            {
                ClearOrderDetails();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка завантаження списку замовлень у WPF.");
            ErrorMessage = "Помилка звернення до БД під час завантаження замовлень.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ResetFiltersAndLoadAsync()
    {
        FilterDateFrom = null;
        FilterDateTo = null;
        SelectedStatusFilter = StatusFilterOptions[0];
        SuccessMessage = null;
        await LoadOrdersAsync(preserveSelection: false);
    }

    private async Task LoadCatalogProductsAsync()
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var catalogService = scope.ServiceProvider.GetRequiredService<ICatalogService>();
            var products = await catalogService.GetActiveProductsAsync();

            CatalogProducts.Clear();
            foreach (var p in products)
            {
                CatalogProducts.Add(p);
            }

            SelectedProductToAdd = CatalogProducts.FirstOrDefault();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка завантаження каталогу товарів у WPF.");
        }
    }

    private async Task LoadSelectedOrderDetailsAsync(int? orderId)
    {
        SuccessMessage = null;
        ErrorMessage = null;

        if (!orderId.HasValue)
        {
            ClearOrderDetails();
            return;
        }

        IsBusy = true;
        try
        {
            await LoadOrderDetailsCoreAsync(orderId.Value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка завантаження деталей замовлення ID={OrderId} у WPF.", orderId);
            ErrorMessage = "Не вдалося завантажити деталі замовлення.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadOrderDetailsCoreAsync(int orderId)
    {
        using var scope = _scopeFactory.CreateScope();
        var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();
        var detailsResult = await orderService.GetOrderDetailsAsync(orderId);

        if (!detailsResult.IsSuccess || detailsResult.Value is null)
        {
            ErrorMessage = detailsResult.ErrorMessage;
            ClearOrderDetails();
            return;
        }

        PopulateEditorFromDetails(detailsResult.Value);
    }

    private void PopulateEditorFromDetails(OrderDetailsDto details)
    {
        EditableItems.Clear();
        foreach (var item in details.Items)
        {
            EditableItems.Add(new EditableOrderItemViewModel(OnDraftItemsChanged)
            {
                Id = item.Id,
                ProductId = item.ProductId,
                ProductTitle = $"{item.ProductName} ({item.ProductSku})",
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice
            });
        }

        AuditHistory.Clear();
        foreach (var entry in details.StatusHistory)
        {
            AuditHistory.Add(entry);
        }

        AllowedNextStatusOptions.Clear();
        foreach (var next in details.AllowedNextStatuses)
        {
            AllowedNextStatusOptions.Add(new StatusChoiceOption(next, next.ToUkrainianDisplayName()));
        }

        EditShippingAddress = details.ShippingAddress;
        EditSellerNotes = details.SellerNotes ?? string.Empty;
        StatusChangeComment = string.Empty;
        SelectedNextStatus = AllowedNextStatusOptions.FirstOrDefault();

        SelectedOrderDetails = details;
        OnDraftItemsChanged();
    }

    private void ClearOrderDetails()
    {
        EditableItems.Clear();
        AuditHistory.Clear();
        AllowedNextStatusOptions.Clear();
        EditShippingAddress = string.Empty;
        EditSellerNotes = string.Empty;
        StatusChangeComment = string.Empty;
        SelectedNextStatus = null;
        SelectedOrderDetails = null;
        OnDraftItemsChanged();
    }

    private void AddSelectedProductToOrder()
    {
        if (SelectedProductToAdd is null || !CanEditSelectedOrder)
        {
            return;
        }

        var existing = EditableItems.FirstOrDefault(i => i.ProductId == SelectedProductToAdd.Id);
        if (existing is not null)
        {
            existing.Quantity += NewItemQuantity;
        }
        else
        {
            EditableItems.Add(new EditableOrderItemViewModel(OnDraftItemsChanged)
            {
                ProductId = SelectedProductToAdd.Id,
                ProductTitle = $"{SelectedProductToAdd.Name} ({SelectedProductToAdd.Sku})",
                Quantity = NewItemQuantity,
                UnitPrice = SelectedProductToAdd.Price
            });
        }

        NewItemQuantity = 1;
        OnDraftItemsChanged();
    }

    private void RemoveOrderItem(EditableOrderItemViewModel? item)
    {
        if (item is null || EditableItems.Count <= 1)
        {
            ErrorMessage = "Замовлення повинно містити принаймні одну позицію.";
            return;
        }

        EditableItems.Remove(item);
        OnDraftItemsChanged();
    }

    private void OnDraftItemsChanged()
    {
        OnPropertyChanged(nameof(DraftTotalAmount));
        RemoveItemCommand.RaiseCanExecuteChanged();
    }

    private async Task SaveOrderEditsAsync()
    {
        if (SelectedOrderDetails is null || _sessionService.CurrentUser is null)
        {
            return;
        }

        ErrorMessage = null;
        SuccessMessage = null;
        IsBusy = true;

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();

            var dto = new OrderEditDto
            {
                OrderId = SelectedOrderDetails.Id,
                ShippingAddress = EditShippingAddress,
                SellerNotes = EditSellerNotes,
                Items = EditableItems
                    .Select(i => new OrderItemEditDto
                    {
                        Id = i.Id,
                        ProductId = i.ProductId,
                        Quantity = i.Quantity
                    })
                    .ToList()
            };

            var updateResult = await orderService.UpdateOrderAsync(dto, _sessionService.CurrentUser.Id);
            if (!updateResult.IsSuccess || updateResult.Value is null)
            {
                ErrorMessage = updateResult.ErrorMessage;
                return;
            }

            await RefreshListKeepingCurrentOrderAsync(updateResult.Value);
            SuccessMessage = $"Зміни у замовленні {updateResult.Value.OrderNumber} успішно збережено.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка збереження замовлення у WPF.");
            ErrorMessage = "Не вдалося зберегти зміни замовлення через помилку бази даних.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ExecuteChangeStatusAsync()
    {
        if (SelectedOrderDetails is null || SelectedNextStatus is null || _sessionService.CurrentUser is null)
        {
            return;
        }

        ErrorMessage = null;
        SuccessMessage = null;
        IsBusy = true;

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();

            var result = await orderService.ChangeStatusAsync(new ChangeOrderStatusDto
            {
                OrderId = SelectedOrderDetails.Id,
                NewStatus = SelectedNextStatus.Status,
                Comment = StatusChangeComment
            }, _sessionService.CurrentUser.Id);

            if (!result.IsSuccess || result.Value is null)
            {
                ErrorMessage = result.ErrorMessage;
                return;
            }

            await RefreshListKeepingCurrentOrderAsync(result.Value);
            SuccessMessage = $"Статус замовлення {result.Value.OrderNumber} змінено на «{result.Value.StatusDisplayName}».";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка зміни статусу замовлення у WPF.");
            ErrorMessage = "Не вдалося змінити статус замовлення через помилку бази даних.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RefreshListKeepingCurrentOrderAsync(OrderDetailsDto updatedDetails)
    {
        using var scope = _scopeFactory.CreateScope();
        var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();

        var filter = new OrderFilterDto
        {
            DateFrom = FilterDateFrom,
            DateTo = FilterDateTo,
            Status = SelectedStatusFilter?.Status
        };

        var listResult = await orderService.GetOrdersAsync(filter);
        if (listResult.IsSuccess && listResult.Value is not null)
        {
            Orders.Clear();
            foreach (var item in listResult.Value)
            {
                Orders.Add(item);
            }

            OnPropertyChanged(nameof(IsOrdersEmpty));
            _selectedOrderSummary = Orders.FirstOrDefault(o => o.Id == updatedDetails.Id);
            OnPropertyChanged(nameof(SelectedOrderSummary));
        }

        PopulateEditorFromDetails(updatedDetails);
    }

    private void RaiseEditorCommandsCanExecute()
    {
        AddItemCommand.RaiseCanExecuteChanged();
        RemoveItemCommand.RaiseCanExecuteChanged();
        SaveOrderChangesCommand.RaiseCanExecuteChanged();
        ChangeStatusCommand.RaiseCanExecuteChanged();
    }
}
