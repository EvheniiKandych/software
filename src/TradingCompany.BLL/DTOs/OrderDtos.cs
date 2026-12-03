using System.ComponentModel.DataAnnotations;
using TradingCompany.DAL.Enums;

namespace TradingCompany.BLL.DTOs;

public sealed class OrderFilterDto
{
    [Display(Name = "Дата з")]
    [DataType(DataType.Date)]
    public DateTime? DateFrom { get; set; }

    [Display(Name = "Дата до")]
    [DataType(DataType.Date)]
    public DateTime? DateTo { get; set; }

    [Display(Name = "Статус")]
    public OrderStatus? Status { get; set; }
}

public sealed class OrderListItemDto
{
    public int Id { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public string CustomerFullName { get; set; } = string.Empty;

    public string CustomerPhone { get; set; } = string.Empty;

    public string ItemsSummary { get; set; } = string.Empty;

    public int TotalQuantity { get; set; }

    public decimal TotalAmount { get; set; }

    public OrderStatus Status { get; set; }

    public string StatusDisplayName { get; set; } = string.Empty;
}

public sealed class OrderItemDto
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public string ProductSku { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal => Quantity * UnitPrice;
}

public sealed class OrderStatusHistoryDto
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public OrderStatus? OldStatus { get; set; }

    public string? OldStatusDisplayName { get; set; }

    public OrderStatus NewStatus { get; set; }

    public string NewStatusDisplayName { get; set; } = string.Empty;

    public string ChangeSummary { get; set; } = string.Empty;

    public DateTime ChangedAtUtc { get; set; }

    public int ChangedByUserId { get; set; }

    public string ChangedByFullName { get; set; } = string.Empty;

    public string ChangedByUsername { get; set; } = string.Empty;
}

public sealed class OrderDetailsDto
{
    public int Id { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public int CustomerId { get; set; }

    public string CustomerFullName { get; set; } = string.Empty;

    public string CustomerEmail { get; set; } = string.Empty;

    public string CustomerPhone { get; set; } = string.Empty;

    public OrderStatus Status { get; set; }

    public string StatusDisplayName { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    public string ShippingAddress { get; set; } = string.Empty;

    public string? SellerNotes { get; set; }

    public bool CanEdit { get; set; }

    public IReadOnlyList<OrderStatus> AllowedNextStatuses { get; set; } = [];

    public List<OrderItemDto> Items { get; set; } = [];

    public List<OrderStatusHistoryDto> StatusHistory { get; set; } = [];
}

public sealed class OrderItemEditDto
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Оберіть товар.")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть коректний товар.")]
    public int ProductId { get; set; }

    [Display(Name = "Кількість")]
    [Range(1, 10000, ErrorMessage = "Кількість товару має бути від 1 до 10 000.")]
    public int Quantity { get; set; }
}

public sealed class OrderEditDto
{
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Некоректний ідентифікатор замовлення.")]
    public int OrderId { get; set; }

    [Display(Name = "Адреса доставки")]
    [Required(ErrorMessage = "Вкажіть адресу доставки.")]
    [StringLength(300, MinimumLength = 5, ErrorMessage = "Адреса доставки має містити від 5 до 300 символів.")]
    public string ShippingAddress { get; set; } = string.Empty;

    [Display(Name = "Коментар продавця")]
    [StringLength(1000, ErrorMessage = "Коментар продавця не може перевищувати 1000 символів.")]
    public string? SellerNotes { get; set; }

    [MinLength(1, ErrorMessage = "Замовлення повинно містити принаймні одну позицію.")]
    public List<OrderItemEditDto> Items { get; set; } = [];
}

public sealed class ChangeOrderStatusDto
{
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Некоректний ідентифікатор замовлення.")]
    public int OrderId { get; set; }

    [Display(Name = "Новий статус")]
    [Required(ErrorMessage = "Оберіть новий статус замовлення.")]
    public OrderStatus NewStatus { get; set; }

    [Display(Name = "Коментар до зміни статусу")]
    [StringLength(350, ErrorMessage = "Коментар до зміни статусу не може перевищувати 350 символів.")]
    public string? Comment { get; set; }
}
