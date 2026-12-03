namespace TradingCompany.DAL.Entities;

public class Customer
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string DefaultShippingAddress { get; set; } = string.Empty;

    public int? UserId { get; set; }

    public User? User { get; set; }

    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
