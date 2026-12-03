using System.ComponentModel.DataAnnotations;

namespace TradingCompany.DAL.Enums;

/// <summary>
/// Статус замовлення відповідно до вимог Варіанта 9.
/// </summary>
public enum OrderStatus
{
    [Display(Name = "Очікує на обробку")]
    PendingProcessing = 0,

    [Display(Name = "Прийняте")]
    Accepted = 1,

    [Display(Name = "Оплачене")]
    Paid = 2,

    [Display(Name = "Відправлене")]
    Shipped = 3
}
