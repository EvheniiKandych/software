namespace TradingCompany.Web.Models;

public class ErrorViewModel
{
    public string? RequestId { get; set; }

    public int? StatusCode { get; set; }

    public string Title { get; set; } = "Виникла помилка під час обробки запиту";

    public string Message { get; set; } =
        "Операцію не вдалося завершити. Спробуйте оновити сторінку або поверніться на головну.";

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
