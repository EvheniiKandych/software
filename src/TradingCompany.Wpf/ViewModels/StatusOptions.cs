using TradingCompany.BLL.Common;
using TradingCompany.DAL.Enums;

namespace TradingCompany.Wpf.ViewModels;

public sealed record StatusFilterOption(OrderStatus? Status, string DisplayName)
{
    public static IReadOnlyList<StatusFilterOption> CreateAllFilterOptions() =>
    [
        new(null, "Усі статуси"),
        new(OrderStatus.PendingProcessing, OrderStatus.PendingProcessing.ToUkrainianDisplayName()),
        new(OrderStatus.Accepted, OrderStatus.Accepted.ToUkrainianDisplayName()),
        new(OrderStatus.Paid, OrderStatus.Paid.ToUkrainianDisplayName()),
        new(OrderStatus.Shipped, OrderStatus.Shipped.ToUkrainianDisplayName())
    ];
}

public sealed record StatusChoiceOption(OrderStatus Status, string DisplayName);
