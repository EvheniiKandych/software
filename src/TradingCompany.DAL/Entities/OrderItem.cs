namespace TradingCompany.DAL.Entities;

public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public int Quantity { get; set; }

    /// <summary>
    /// Ціна на момент замовлення (захищає історичну суму від зміни ціни товару).
    /// </summary>
    public decimal UnitPrice { get; set; }
}
