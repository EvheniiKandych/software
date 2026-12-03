using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TradingCompany.BLL.DTOs;
using TradingCompany.BLL.Interfaces;
using TradingCompany.DAL.Entities;
using TradingCompany.Web.Models;

namespace TradingCompany.Web.Controllers;

[Authorize(Roles = RoleNames.Seller)]
public sealed class SellerOrdersController : Controller
{
    private readonly IOrderService _orderService;
    private readonly ICatalogService _catalogService;
    private readonly ILogger<SellerOrdersController> _logger;

    public SellerOrdersController(
        IOrderService orderService,
        ICatalogService catalogService,
        ILogger<SellerOrdersController> logger)
    {
        _orderService = orderService;
        _catalogService = catalogService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] OrderFilterDto filter,
        CancellationToken cancellationToken)
    {
        filter ??= new OrderFilterDto();

        var viewModel = new SellerOrdersIndexViewModel
        {
            Filter = filter,
            StatusOptions = SellerOrdersIndexViewModel.BuildStatusOptions(filter.Status)
        };

        try
        {
            var result = await _orderService.GetOrdersAsync(filter, cancellationToken);
            if (!result.IsSuccess || result.Value is null)
            {
                viewModel.FilterErrorMessage = result.ErrorMessage;
                return View(viewModel);
            }

            viewModel.Orders = result.Value;
            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка БД під час отримання списку замовлень продавцем.");
            viewModel.FilterErrorMessage =
                "Не вдалося завантажити замовлення з бази даних. Перевірте доступність SQL Server.";
            return View(viewModel);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        int id,
        [FromQuery] OrderFilterDto returnFilter,
        CancellationToken cancellationToken)
    {
        try
        {
            var pageModel = await BuildDetailsPageViewModelAsync(id, returnFilter, null, null, cancellationToken);
            if (pageModel is null)
            {
                return NotFound();
            }

            return View(pageModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка БД під час відкриття замовлення OrderId={OrderId}.", id);
            TempData["ErrorMessage"] = "Помилка з'єднання з базою даних під час завантаження замовлення.";
            return RedirectToAction(nameof(Index), returnFilter);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind(Prefix = "EditForm")] OrderEditDto editForm,
        [FromQuery] OrderFilterDto returnFilter,
        CancellationToken cancellationToken)
    {
        editForm.OrderId = id;
        editForm.Items ??= [];

        var actorUserId = GetCurrentUserId();
        if (actorUserId <= 0)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            var invalidVm = await BuildDetailsPageViewModelAsync(id, returnFilter, editForm, null, cancellationToken);
            if (invalidVm is null)
            {
                return NotFound();
            }

            return View("Details", invalidVm);
        }

        try
        {
            var updateResult = await _orderService.UpdateOrderAsync(editForm, actorUserId, cancellationToken);
            if (!updateResult.IsSuccess)
            {
                ModelState.AddModelError(string.Empty, updateResult.ErrorMessage ?? "Помилка збереження змін.");
                var failedVm = await BuildDetailsPageViewModelAsync(id, returnFilter, editForm, null, cancellationToken);
                return failedVm is null ? NotFound() : View("Details", failedVm);
            }

            TempData["SuccessMessage"] = $"Зміни у замовленні {updateResult.Value!.OrderNumber} успішно збережено та записано в історію.";
            return RedirectToAction(nameof(Details), new
            {
                id,
                returnFilter.DateFrom,
                returnFilter.DateTo,
                returnFilter.Status
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка БД під час збереження замовлення OrderId={OrderId}.", id);
            ModelState.AddModelError(string.Empty, "Сталася помилка бази даних під час збереження замовлення.");
            var errorVm = await BuildDetailsPageViewModelAsync(id, returnFilter, editForm, null, cancellationToken);
            return errorVm is null ? NotFound() : View("Details", errorVm);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(
        int id,
        [Bind(Prefix = "StatusForm")] ChangeOrderStatusDto statusForm,
        [FromQuery] OrderFilterDto returnFilter,
        CancellationToken cancellationToken)
    {
        statusForm.OrderId = id;

        var actorUserId = GetCurrentUserId();
        if (actorUserId <= 0)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            var invalidVm = await BuildDetailsPageViewModelAsync(id, returnFilter, null, statusForm, cancellationToken);
            return invalidVm is null ? NotFound() : View("Details", invalidVm);
        }

        try
        {
            var statusResult = await _orderService.ChangeStatusAsync(statusForm, actorUserId, cancellationToken);
            if (!statusResult.IsSuccess)
            {
                TempData["ErrorMessage"] = statusResult.ErrorMessage ?? "Не вдалося змінити статус замовлення.";
                return RedirectToAction(nameof(Details), new
                {
                    id,
                    returnFilter.DateFrom,
                    returnFilter.DateTo,
                    returnFilter.Status
                });
            }

            TempData["SuccessMessage"] =
                $"Статус замовлення {statusResult.Value!.OrderNumber} змінено на «{statusResult.Value.StatusDisplayName}». Запис додано в історію.";

            return RedirectToAction(nameof(Details), new
            {
                id,
                returnFilter.DateFrom,
                returnFilter.DateTo,
                returnFilter.Status
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка БД під час зміни статусу замовлення OrderId={OrderId}.", id);
            TempData["ErrorMessage"] = "Помилка бази даних під час зміни статусу замовлення.";
            return RedirectToAction(nameof(Details), new
            {
                id,
                returnFilter.DateFrom,
                returnFilter.DateTo,
                returnFilter.Status
            });
        }
    }

    private async Task<SellerOrderDetailsPageViewModel?> BuildDetailsPageViewModelAsync(
        int orderId,
        OrderFilterDto? returnFilter,
        OrderEditDto? overrideEditForm,
        ChangeOrderStatusDto? overrideStatusForm,
        CancellationToken cancellationToken)
    {
        var orderResult = await _orderService.GetOrderDetailsAsync(orderId, cancellationToken);
        if (!orderResult.IsSuccess || orderResult.Value is null)
        {
            return null;
        }

        var details = orderResult.Value;
        var products = await _catalogService.GetActiveProductsAsync(cancellationToken);

        var editForm = overrideEditForm ?? new OrderEditDto
        {
            OrderId = details.Id,
            ShippingAddress = details.ShippingAddress,
            SellerNotes = details.SellerNotes,
            Items = details.Items
                .Select(i => new OrderItemEditDto
                {
                    Id = i.Id,
                    ProductId = i.ProductId,
                    Quantity = i.Quantity
                })
                .ToList()
        };

        var defaultNextStatus = details.AllowedNextStatuses.FirstOrDefault();
        var statusForm = overrideStatusForm ?? new ChangeOrderStatusDto
        {
            OrderId = details.Id,
            NewStatus = defaultNextStatus
        };

        return new SellerOrderDetailsPageViewModel
        {
            Order = details,
            EditForm = editForm,
            StatusForm = statusForm,
            ReturnFilter = returnFilter ?? new OrderFilterDto(),
            ActiveProducts = products
        };
    }

    private int GetCurrentUserId()
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(rawId, out var userId) ? userId : 0;
    }
}
