using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TradingCompany.Web.Models;

namespace TradingCompany.Web.Controllers;

public sealed class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var exceptionFeature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        if (exceptionFeature?.Error is not null)
        {
            _logger.LogError(
                exceptionFeature.Error,
                "Необроблений виняток на маршруті {Path}.",
                exceptionFeature.Path);
        }

        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
            StatusCode = StatusCodes.Status500InternalServerError,
            Title = "Внутрішня помилка обробки запиту",
            Message = "Під час звернення до сервера або бази даних сталася помилка. Технічні деталі записано в журнал подій."
        });
    }

    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult HttpStatus(int code)
    {
        var (title, message) = code switch
        {
            404 => ("Сторінку не знайдено (404)", "Запитана сторінка або замовлення не існує чи було переміщено."),
            403 => ("Доступ заборонено (403)", "У вас недостатньо прав для перегляду цього розділу. Необхідна роль «Продавець товару»."),
            _ => ($"Помилка запиту ({code})", "Не вдалося виконати запит. Спробуйте повернутися на головну сторінку.")
        };

        return View("Error", new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
            StatusCode = code,
            Title = title,
            Message = message
        });
    }
}
