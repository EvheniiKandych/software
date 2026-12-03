using TradingCompany.DAL.Enums;

namespace TradingCompany.BLL.Common;

/// <summary>
/// Локалізовані українські назви та правила переходів статусів замовлення.
/// </summary>
public static class OrderStatusExtensions
{
    public static string ToUkrainianDisplayName(this OrderStatus status) => status switch
    {
        OrderStatus.PendingProcessing => "Очікує на обробку",
        OrderStatus.Accepted => "Прийняте",
        OrderStatus.Paid => "Оплачене",
        OrderStatus.Shipped => "Відправлене",
        _ => "Невідомий статус"
    };

    public static bool CanTransitionTo(this OrderStatus currentStatus, OrderStatus targetStatus) =>
        (currentStatus, targetStatus) switch
        {
            (OrderStatus.PendingProcessing, OrderStatus.Accepted) => true,
            (OrderStatus.Accepted, OrderStatus.Paid) => true,
            (OrderStatus.Paid, OrderStatus.Shipped) => true,
            _ => false
        };

    public static IReadOnlyList<OrderStatus> GetAllowedNextStatuses(this OrderStatus currentStatus) =>
        currentStatus switch
        {
            OrderStatus.PendingProcessing => [OrderStatus.Accepted],
            OrderStatus.Accepted => [OrderStatus.Paid],
            OrderStatus.Paid => [OrderStatus.Shipped],
            OrderStatus.Shipped => [],
            _ => []
        };

    public static bool CanEditOrder(this OrderStatus currentStatus) =>
        currentStatus != OrderStatus.Shipped;
}
