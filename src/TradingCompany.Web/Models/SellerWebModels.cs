using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using TradingCompany.BLL.Common;
using TradingCompany.BLL.DTOs;
using TradingCompany.DAL.Enums;

namespace TradingCompany.Web.Models;

public sealed class LoginInputModel
{
    [Display(Name = "Ім'я користувача (логін)")]
    [Required(ErrorMessage = "Введіть ім'я користувача.")]
    [StringLength(64, ErrorMessage = "Логін не може перевищувати 64 символи.")]
    public string Username { get; set; } = string.Empty;

    [Display(Name = "Пароль")]
    [Required(ErrorMessage = "Введіть пароль.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Запам'ятати сеанс")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public sealed class SellerOrdersIndexViewModel
{
    public OrderFilterDto Filter { get; set; } = new();

    public IReadOnlyList<OrderListItemDto> Orders { get; set; } = [];

    public string? FilterErrorMessage { get; set; }

    public IReadOnlyList<SelectListItem> StatusOptions { get; set; } = BuildStatusOptions(null);

    public static IReadOnlyList<SelectListItem> BuildStatusOptions(OrderStatus? selected)
    {
        var items = new List<SelectListItem>
        {
            new("Усі статуси", string.Empty, !selected.HasValue)
        };

        foreach (var status in Enum.GetValues<OrderStatus>())
        {
            items.Add(new SelectListItem(
                status.ToUkrainianDisplayName(),
                status.ToString(),
                selected.HasValue && selected.Value == status));
        }

        return items;
    }
}

public sealed class SellerOrderDetailsPageViewModel
{
    public OrderDetailsDto Order { get; set; } = new();

    public OrderEditDto EditForm { get; set; } = new();

    public ChangeOrderStatusDto StatusForm { get; set; } = new();

    public OrderFilterDto ReturnFilter { get; set; } = new();

    public IReadOnlyList<ProductLookupDto> ActiveProducts { get; set; } = [];

    public IReadOnlyList<SelectListItem> NextStatusOptions =>
        Order.AllowedNextStatuses
            .Select(s => new SelectListItem(s.ToUkrainianDisplayName(), s.ToString()))
            .ToList();
}
