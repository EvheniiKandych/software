using TradingCompany.DAL.Enums;

namespace TradingCompany.DAL.Entities;

/// <summary>
/// Запис аудиту змін статусу або істотних реквізитів замовлення.
/// </summary>
public class OrderStatusHistory
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public OrderStatus? OldStatus { get; set; }

    public OrderStatus NewStatus { get; set; }

    public string ChangeSummary { get; set; } = string.Empty;

    public DateTime ChangedAtUtc { get; set; }

    public int ChangedByUserId { get; set; }

    public User ChangedByUser { get; set; } = null!;
}
