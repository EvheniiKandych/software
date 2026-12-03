using TradingCompany.DAL.Entities;

namespace TradingCompany.BLL.DTOs;

public sealed class AuthenticatedUserDto
{
    public int Id { get; set; }

    public string Username { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string RoleName { get; set; } = string.Empty;

    public bool IsSeller => string.Equals(RoleName, RoleNames.Seller, StringComparison.Ordinal);
}

public sealed class ProductLookupDto
{
    public int Id { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string CategoryName { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int StockQuantity { get; set; }
}
