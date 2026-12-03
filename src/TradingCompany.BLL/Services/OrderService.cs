using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TradingCompany.BLL.Common;
using TradingCompany.BLL.DTOs;
using TradingCompany.BLL.Interfaces;
using TradingCompany.DAL.Data;
using TradingCompany.DAL.Entities;
using TradingCompany.DAL.Enums;

namespace TradingCompany.BLL.Services;

public sealed class OrderService : IOrderService
{
    private readonly AppDbContext _dbContext;
    private readonly IMapper _mapper;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        AppDbContext dbContext,
        IMapper mapper,
        ILogger<OrderService> logger)
    {
        _dbContext = dbContext;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ServiceResult<IReadOnlyList<OrderListItemDto>>> GetOrdersAsync(
        OrderFilterDto? filter = null,
        CancellationToken cancellationToken = default)
    {
        filter ??= new OrderFilterDto();

        DateTime? fromInclusiveUtc = filter.DateFrom.HasValue
            ? DateTime.SpecifyKind(filter.DateFrom.Value.Date, DateTimeKind.Utc)
            : null;

        DateTime? toInclusiveUtc = filter.DateTo.HasValue
            ? DateTime.SpecifyKind(filter.DateTo.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc)
            : null;

        if (fromInclusiveUtc.HasValue && toInclusiveUtc.HasValue && fromInclusiveUtc.Value > toInclusiveUtc.Value)
        {
            return ServiceResult<IReadOnlyList<OrderListItemDto>>.Failure(
                "Початкова дата фільтра не може бути пізнішою за кінцеву дату.");
        }

        if (filter.Status.HasValue && !Enum.IsDefined(filter.Status.Value))
        {
            return ServiceResult<IReadOnlyList<OrderListItemDto>>.Failure(
                "Вибрано недопустимий статус замовлення для фільтрації.");
        }

        var query = _dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
            .AsQueryable();

        if (fromInclusiveUtc.HasValue)
        {
            query = query.Where(o => o.CreatedAtUtc >= fromInclusiveUtc.Value);
        }

        if (toInclusiveUtc.HasValue)
        {
            query = query.Where(o => o.CreatedAtUtc <= toInclusiveUtc.Value);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(o => o.Status == filter.Status.Value);
        }

        var orders = await query
            .OrderByDescending(o => o.CreatedAtUtc)
            .ThenByDescending(o => o.Id)
            .ToListAsync(cancellationToken);

        var mapped = _mapper.Map<List<OrderListItemDto>>(orders);
        return ServiceResult<IReadOnlyList<OrderListItemDto>>.Success(mapped);
    }

    public async Task<ServiceResult<OrderDetailsDto>> GetOrderDetailsAsync(
        int orderId,
        CancellationToken cancellationToken = default)
    {
        if (orderId <= 0)
        {
            return ServiceResult<OrderDetailsDto>.Failure("Некоректний ідентифікатор замовлення.");
        }

        var order = await LoadOrderWithDetailsNoTrackingAsync(orderId, cancellationToken);
        if (order is null)
        {
            return ServiceResult<OrderDetailsDto>.Failure($"Замовлення з ID={orderId} не знайдено.");
        }

        return ServiceResult<OrderDetailsDto>.Success(_mapper.Map<OrderDetailsDto>(order));
    }

    public async Task<ServiceResult<OrderDetailsDto>> UpdateOrderAsync(
        OrderEditDto editDto,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (editDto is null)
        {
            return ServiceResult<OrderDetailsDto>.Failure("Дані редагування замовлення відсутні.");
        }

        var sellerResult = await ValidateSellerActorAsync(actorUserId, cancellationToken);
        if (!sellerResult.IsSuccess)
        {
            return ServiceResult<OrderDetailsDto>.Failure(sellerResult.ErrorMessage!);
        }

        var shippingAddress = editDto.ShippingAddress?.Trim() ?? string.Empty;
        if (shippingAddress.Length is < 5 or > 300)
        {
            return ServiceResult<OrderDetailsDto>.Failure(
                "Адреса доставки обов'язкова та повинна містити від 5 до 300 символів.");
        }

        var sellerNotes = string.IsNullOrWhiteSpace(editDto.SellerNotes)
            ? null
            : editDto.SellerNotes.Trim();

        if (sellerNotes is { Length: > 1000 })
        {
            return ServiceResult<OrderDetailsDto>.Failure(
                "Коментар продавця не може перевищувати 1000 символів.");
        }

        if (editDto.Items is null || editDto.Items.Count == 0)
        {
            return ServiceResult<OrderDetailsDto>.Failure(
                "Замовлення повинно містити принаймні одну товарну позицію.");
        }

        if (editDto.Items.Any(i => i.ProductId <= 0 || i.Quantity <= 0))
        {
            return ServiceResult<OrderDetailsDto>.Failure(
                "Усі позиції замовлення повинні мати обраний товар і додатну кількість (> 0).");
        }

        var order = await _dbContext.Orders
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == editDto.OrderId, cancellationToken);

        if (order is null)
        {
            return ServiceResult<OrderDetailsDto>.Failure($"Замовлення з ID={editDto.OrderId} не знайдено.");
        }

        if (!order.Status.CanEditOrder())
        {
            return ServiceResult<OrderDetailsDto>.Failure(
                "Редагування відправленого замовлення заборонено бізнес-правилами.");
        }

        // Об'єднуємо можливі дублікати одного й того самого товару у формі редагування
        var normalizedItems = editDto.Items
            .GroupBy(i => i.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                Quantity = g.Sum(x => x.Quantity)
            })
            .ToList();

        var requestedProductIds = normalizedItems.Select(i => i.ProductId).ToList();
        var productsById = await _dbContext.Products
            .Where(p => requestedProductIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        if (productsById.Count != requestedProductIds.Count)
        {
            return ServiceResult<OrderDetailsDto>.Failure("Один або кілька обраних товарів не існують у каталозі.");
        }

        var existingByProductId = order.Items.ToDictionary(i => i.ProductId);
        foreach (var reqItem in normalizedItems)
        {
            if (!existingByProductId.ContainsKey(reqItem.ProductId) && !productsById[reqItem.ProductId].IsActive)
            {
                return ServiceResult<OrderDetailsDto>.Failure(
                    $"Товар «{productsById[reqItem.ProductId].Name}» неактивний і не може бути доданий у замовлення.");
            }
        }

        var changes = new List<string>();

        if (!string.Equals(order.ShippingAddress, shippingAddress, StringComparison.Ordinal))
        {
            changes.Add("оновлено адресу доставки");
            order.ShippingAddress = shippingAddress;
        }

        if (!string.Equals(order.SellerNotes ?? string.Empty, sellerNotes ?? string.Empty, StringComparison.Ordinal))
        {
            changes.Add("оновлено коментар продавця");
            order.SellerNotes = sellerNotes;
        }

        var oldAmount = order.TotalAmount;
        var itemsChanged = ApplyOrderItemsDiff(order, normalizedItems.Select(x => (x.ProductId, x.Quantity)).ToList(), productsById);
        var newAmount = order.Items.Sum(i => i.Quantity * i.UnitPrice);

        if (itemsChanged || oldAmount != newAmount)
        {
            order.TotalAmount = newAmount;
            changes.Add($"оновлено склад замовлення (сума: {oldAmount:F2} -> {newAmount:F2} грн)");
        }

        if (changes.Count == 0)
        {
            var unchanged = await LoadOrderWithDetailsNoTrackingAsync(order.Id, cancellationToken);
            return ServiceResult<OrderDetailsDto>.Success(_mapper.Map<OrderDetailsDto>(unchanged!));
        }

        var nowUtc = DateTime.UtcNow;
        order.UpdatedAtUtc = nowUtc;

        // Додаємо окремий незмінний запис в історію змін (без перезапису попередніх)
        _dbContext.OrderStatusHistories.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            OldStatus = order.Status,
            NewStatus = order.Status,
            ChangeSummary = $"Редагування замовлення: {string.Join("; ", changes)}.",
            ChangedAtUtc = nowUtc,
            ChangedByUserId = actorUserId
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Замовлення {OrderNumber} (OrderId={OrderId}) відредаговано користувачем UserId={UserId}. Зміни: {Changes}",
            order.OrderNumber,
            order.Id,
            actorUserId,
            string.Join("; ", changes));

        var updatedOrder = await LoadOrderWithDetailsNoTrackingAsync(order.Id, cancellationToken);
        return ServiceResult<OrderDetailsDto>.Success(_mapper.Map<OrderDetailsDto>(updatedOrder!));
    }

    public async Task<ServiceResult<OrderDetailsDto>> ChangeStatusAsync(
        ChangeOrderStatusDto changeDto,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (changeDto is null || changeDto.OrderId <= 0)
        {
            return ServiceResult<OrderDetailsDto>.Failure("Некоректні параметри зміни статусу.");
        }

        if (!Enum.IsDefined(changeDto.NewStatus))
        {
            return ServiceResult<OrderDetailsDto>.Failure("Вказано невалідний статус замовлення.");
        }

        var sellerResult = await ValidateSellerActorAsync(actorUserId, cancellationToken);
        if (!sellerResult.IsSuccess)
        {
            return ServiceResult<OrderDetailsDto>.Failure(sellerResult.ErrorMessage!);
        }

        var order = await _dbContext.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == changeDto.OrderId, cancellationToken);

        if (order is null)
        {
            return ServiceResult<OrderDetailsDto>.Failure($"Замовлення з ID={changeDto.OrderId} не знайдено.");
        }

        if (order.Items.Count == 0)
        {
            return ServiceResult<OrderDetailsDto>.Failure(
                "Неможливо змінити статус порожнього замовлення без позицій.");
        }

        var oldStatus = order.Status;
        var newStatus = changeDto.NewStatus;

        if (oldStatus == newStatus)
        {
            return ServiceResult<OrderDetailsDto>.Failure(
                $"Замовлення вже перебуває у статусі «{oldStatus.ToUkrainianDisplayName()}».");
        }

        if (!oldStatus.CanTransitionTo(newStatus))
        {
            return ServiceResult<OrderDetailsDto>.Failure(
                $"Недопустимий перехід статусу: «{oldStatus.ToUkrainianDisplayName()}» -> «{newStatus.ToUkrainianDisplayName()}». " +
                "Дозволено лише послідовний перехід за етапами обробки.");
        }

        var comment = string.IsNullOrWhiteSpace(changeDto.Comment)
            ? null
            : changeDto.Comment.Trim();

        if (comment is { Length: > 350 })
        {
            return ServiceResult<OrderDetailsDto>.Failure(
                "Коментар до зміни статусу не може перевищувати 350 символів.");
        }

        var summary = $"Статус змінено: {oldStatus.ToUkrainianDisplayName()} -> {newStatus.ToUkrainianDisplayName()}.";
        if (!string.IsNullOrEmpty(comment))
        {
            summary = $"{summary} Коментар: {comment}";
        }

        var nowUtc = DateTime.UtcNow;
        order.Status = newStatus;
        order.UpdatedAtUtc = nowUtc;

        _dbContext.OrderStatusHistories.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            ChangeSummary = summary,
            ChangedAtUtc = nowUtc,
            ChangedByUserId = actorUserId
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Статус замовлення {OrderNumber} (OrderId={OrderId}) змінено з {OldStatus} на {NewStatus} користувачем UserId={UserId}.",
            order.OrderNumber,
            order.Id,
            oldStatus,
            newStatus,
            actorUserId);

        var updatedOrder = await LoadOrderWithDetailsNoTrackingAsync(order.Id, cancellationToken);
        return ServiceResult<OrderDetailsDto>.Success(_mapper.Map<OrderDetailsDto>(updatedOrder!));
    }

    private async Task<ServiceResult<User>> ValidateSellerActorAsync(
        int actorUserId,
        CancellationToken cancellationToken)
    {
        if (actorUserId <= 0)
        {
            return ServiceResult<User>.Failure("Необхідна авторизація продавця.");
        }

        var actor = await _dbContext.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == actorUserId, cancellationToken);

        if (actor is null || !actor.IsActive)
        {
            return ServiceResult<User>.Failure("Активний обліковий запис користувача не знайдено.");
        }

        if (!string.Equals(actor.Role.Name, RoleNames.Seller, StringComparison.Ordinal))
        {
            _logger.LogWarning(
                "Відмовлено у виконанні дії продавця користувачу {Username} (UserId={UserId}, Role={Role}).",
                actor.Username,
                actor.Id,
                actor.Role.Name);
            return ServiceResult<User>.Failure("Дія дозволена лише користувачам із роллю «Продавець товару».");
        }

        return ServiceResult<User>.Success(actor);
    }

    private static bool ApplyOrderItemsDiff(
        Order order,
        IReadOnlyCollection<(int ProductId, int Quantity)> desiredItems,
        IReadOnlyDictionary<int, Product> productsById)
    {
        var changed = false;
        var desiredMap = desiredItems.ToDictionary(x => x.ProductId, x => x.Quantity);

        var toRemove = order.Items
            .Where(existing => !desiredMap.ContainsKey(existing.ProductId))
            .ToList();

        foreach (var removed in toRemove)
        {
            order.Items.Remove(removed);
            changed = true;
        }

        foreach (var existing in order.Items)
        {
            var newQty = desiredMap[existing.ProductId];
            if (existing.Quantity != newQty)
            {
                existing.Quantity = newQty;
                // Історична existing.UnitPrice навмисно НЕ перезаписується!
                changed = true;
            }
        }

        var existingProductIds = order.Items.Select(i => i.ProductId).ToHashSet();
        foreach (var (productId, quantity) in desiredItems)
        {
            if (!existingProductIds.Contains(productId))
            {
                var product = productsById[productId];
                order.Items.Add(new OrderItem
                {
                    OrderId = order.Id,
                    ProductId = productId,
                    Quantity = quantity,
                    UnitPrice = product.Price // Фіксуємо поточну ціну товару на момент додавання
                });
                changed = true;
            }
        }

        return changed;
    }

    private Task<Order?> LoadOrderWithDetailsNoTrackingAsync(int orderId, CancellationToken cancellationToken) =>
        _dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
            .Include(o => o.StatusHistory)
                .ThenInclude(h => h.ChangedByUser)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);
}
