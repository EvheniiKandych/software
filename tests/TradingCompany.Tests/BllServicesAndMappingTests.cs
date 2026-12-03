using AutoMapper;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TradingCompany.BLL.DTOs;
using TradingCompany.BLL.Mapping;
using TradingCompany.BLL.Services;
using TradingCompany.DAL.Data;
using TradingCompany.DAL.Enums;

namespace TradingCompany.Tests;

[TestFixture]
public class BllServicesAndMappingTests
{
    private IMapper _mapper = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<TradingCompanyMappingProfile>());
        config.AssertConfigurationIsValid();
        _mapper = config.CreateMapper();
    }

    [Test]
    public void AutoMapperProfile_ConfigurationIsValid()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<TradingCompanyMappingProfile>());
        Assert.DoesNotThrow(() => config.AssertConfigurationIsValid());
    }

    [Test]
    public async Task AuthService_ValidatesSellerAndRejectsInvalidCredentials()
    {
        await using var connection = await CreateOpenSqliteConnectionAsync();
        await using var context = await CreateSeededContextAsync(connection);

        var authService = new AuthService(context, _mapper, NullLogger<AuthService>.Instance);

        var okSeller = await authService.AuthenticateAsync("seller1", "Seller123!");
        var okBuyer = await authService.AuthenticateAsync("buyer1", "Buyer123!");
        var badPassword = await authService.AuthenticateAsync("seller1", "WrongPass");

        Assert.Multiple(() =>
        {
            Assert.That(okSeller.IsSuccess, Is.True);
            Assert.That(okSeller.Value!.IsSeller, Is.True);
            Assert.That(okBuyer.IsSuccess, Is.True);
            Assert.That(okBuyer.Value!.IsSeller, Is.False);
            Assert.That(badPassword.IsSuccess, Is.False);
        });
    }

    [Test]
    public async Task GetOrdersAsync_FiltersByDateBoundariesAndStatusAccurately()
    {
        await using var connection = await CreateOpenSqliteConnectionAsync();
        await using var context = await CreateSeededContextAsync(connection);
        var service = new OrderService(context, _mapper, NullLogger<OrderService>.Instance);

        // У сідах:
        // ORD-2026-0001: 2026-11-30 (PendingProcessing)
        // ORD-2026-0002: 2026-11-27 (Accepted)
        // ORD-2026-0003: 2026-11-24 (Paid)
        // ORD-2026-0004: 2026-11-20 (Shipped)
        var byDateRange = await service.GetOrdersAsync(new OrderFilterDto
        {
            DateFrom = new DateTime(2026, 11, 24),
            DateTo = new DateTime(2026, 11, 27)
        });

        var byStatusOnly = await service.GetOrdersAsync(new OrderFilterDto
        {
            Status = OrderStatus.PendingProcessing
        });

        var invalidRange = await service.GetOrdersAsync(new OrderFilterDto
        {
            DateFrom = new DateTime(2026, 11, 30),
            DateTo = new DateTime(2026, 11, 20)
        });

        Assert.Multiple(() =>
        {
            Assert.That(byDateRange.IsSuccess, Is.True);
            Assert.That(byDateRange.Value!.Select(o => o.OrderNumber), Is.EquivalentTo(new[] { "ORD-2026-0002", "ORD-2026-0003" }));

            Assert.That(byStatusOnly.IsSuccess, Is.True);
            Assert.That(byStatusOnly.Value!.Single().OrderNumber, Is.EqualTo("ORD-2026-0001"));

            Assert.That(invalidRange.IsSuccess, Is.False);
        });
    }

    [TestCase(OrderStatus.PendingProcessing, OrderStatus.Paid, false)]
    [TestCase(OrderStatus.PendingProcessing, OrderStatus.Shipped, false)]
    [TestCase(OrderStatus.PendingProcessing, OrderStatus.Accepted, true)]
    public async Task ChangeStatusAsync_EnforcesAllowedTransitionsAndAppendsAuditHistory(
        OrderStatus initialExpected,
        OrderStatus targetStatus,
        bool expectedSuccess)
    {
        await using var connection = await CreateOpenSqliteConnectionAsync();
        await using var context = await CreateSeededContextAsync(connection);
        var service = new OrderService(context, _mapper, NullLogger<OrderService>.Instance);

        var seller = await context.Users.SingleAsync(u => u.Username == "seller2");
        var order1 = await context.Orders
            .Include(o => o.StatusHistory)
            .SingleAsync(o => o.OrderNumber == "ORD-2026-0001");

        Assert.That(order1.Status, Is.EqualTo(initialExpected));
        var historyCountBefore = order1.StatusHistory.Count;

        var result = await service.ChangeStatusAsync(new ChangeOrderStatusDto
        {
            OrderId = order1.Id,
            NewStatus = targetStatus,
            Comment = "Перевірка переходу у тесті"
        }, seller.Id);

        Assert.That(result.IsSuccess, Is.EqualTo(expectedSuccess));

        if (expectedSuccess)
        {
            Assert.Multiple(() =>
            {
                Assert.That(result.Value!.Status, Is.EqualTo(targetStatus));
                Assert.That(result.Value.StatusHistory, Has.Count.EqualTo(historyCountBefore + 1), "Попередні записи історії не перезаписуються.");
                var latestAudit = result.Value.StatusHistory.First();
                Assert.That(latestAudit.OldStatus, Is.EqualTo(initialExpected));
                Assert.That(latestAudit.NewStatus, Is.EqualTo(targetStatus));
                Assert.That(latestAudit.ChangedByUsername, Is.EqualTo("seller2"));
                Assert.That(latestAudit.ChangeSummary, Does.Contain("Перевірка переходу у тесті"));
            });
        }
    }

    [Test]
    public async Task ChangeStatusAsync_RejectsNonSellerUser()
    {
        await using var connection = await CreateOpenSqliteConnectionAsync();
        await using var context = await CreateSeededContextAsync(connection);
        var service = new OrderService(context, _mapper, NullLogger<OrderService>.Instance);

        var buyerUser = await context.Users.SingleAsync(u => u.Username == "buyer1");
        var order1 = await context.Orders.SingleAsync(o => o.OrderNumber == "ORD-2026-0001");

        var result = await service.ChangeStatusAsync(new ChangeOrderStatusDto
        {
            OrderId = order1.Id,
            NewStatus = OrderStatus.Accepted
        }, buyerUser.Id);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.ErrorMessage, Does.Contain("Продавець товару"));
        });
    }

    [Test]
    public async Task UpdateOrderAsync_PreservesHistoricalUnitPriceRecalculatesTotalAndCreatesAudit()
    {
        await using var connection = await CreateOpenSqliteConnectionAsync();
        await using var context = await CreateSeededContextAsync(connection);
        var service = new OrderService(context, _mapper, NullLogger<OrderService>.Instance);

        var seller = await context.Users.SingleAsync(u => u.Username == "seller1");
        var order = await context.Orders
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .SingleAsync(o => o.OrderNumber == "ORD-2026-0001");

        var existingItem = order.Items.First();
        var originalUnitPrice = existingItem.UnitPrice;

        // Змінюємо поточну ціну товару в каталозі, щоб переконатися, що історична ціна існуючої позиції не зміниться
        var catalogProduct = await context.Products.SingleAsync(p => p.Id == existingItem.ProductId);
        catalogProduct.Price = originalUnitPrice + 5000m;
        await context.SaveChangesAsync();

        var routerProduct = await context.Products.SingleAsync(p => p.Sku == "NET-AX3000");
        var historyBefore = order.StatusHistory.Count;

        var editResult = await service.UpdateOrderAsync(new OrderEditDto
        {
            OrderId = order.Id,
            ShippingAddress = "м. Львів, вул. Стрийська, 109, офіс 302",
            SellerNotes = "Уточнено адресу доставки та додано роутер.",
            Items =
            [
                new OrderItemEditDto { ProductId = existingItem.ProductId, Quantity = 2 },
                new OrderItemEditDto { ProductId = routerProduct.Id, Quantity = 1 }
            ]
        }, seller.Id);

        Assert.That(editResult.IsSuccess, Is.True, editResult.ErrorMessage);

        var updated = editResult.Value!;
        var updatedExistingLine = updated.Items.Single(i => i.ProductId == existingItem.ProductId);
        var addedLine = updated.Items.Single(i => i.ProductId == routerProduct.Id);

        Assert.Multiple(() =>
        {
            Assert.That(updatedExistingLine.UnitPrice, Is.EqualTo(originalUnitPrice), "Історична ціна позиції має залишатися незмінною.");
            Assert.That(addedLine.UnitPrice, Is.EqualTo(routerProduct.Price), "Нова позиція фіксує поточну ціну каталогу.");
            Assert.That(updated.TotalAmount, Is.EqualTo(2 * originalUnitPrice + routerProduct.Price));
            Assert.That(updated.StatusHistory, Has.Count.EqualTo(historyBefore + 1));
            Assert.That(updated.StatusHistory.First().ChangeSummary, Does.Contain("Редагування замовлення"));
        });
    }

    [Test]
    public async Task UpdateOrderAsync_BlocksShippedOrdersAndEmptyItems()
    {
        await using var connection = await CreateOpenSqliteConnectionAsync();
        await using var context = await CreateSeededContextAsync(connection);
        var service = new OrderService(context, _mapper, NullLogger<OrderService>.Instance);

        var seller = await context.Users.SingleAsync(u => u.Username == "seller1");
        var shippedOrder = await context.Orders
            .Include(o => o.Items)
            .SingleAsync(o => o.Status == OrderStatus.Shipped);
        var pendingOrder = await context.Orders.SingleAsync(o => o.Status == OrderStatus.PendingProcessing);

        var shippedAttempt = await service.UpdateOrderAsync(new OrderEditDto
        {
            OrderId = shippedOrder.Id,
            ShippingAddress = "Нова адреса після відправлення",
            Items = shippedOrder.Items.Select(i => new OrderItemEditDto { ProductId = i.ProductId, Quantity = i.Quantity }).ToList()
        }, seller.Id);

        var emptyItemsAttempt = await service.UpdateOrderAsync(new OrderEditDto
        {
            OrderId = pendingOrder.Id,
            ShippingAddress = "м. Київ, вул. Хрещатик, 10",
            Items = []
        }, seller.Id);

        Assert.Multiple(() =>
        {
            Assert.That(shippedAttempt.IsSuccess, Is.False);
            Assert.That(emptyItemsAttempt.IsSuccess, Is.False);
        });
    }

    private static async Task<SqliteConnection> CreateOpenSqliteConnectionAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        return connection;
    }

    private static async Task<AppDbContext> CreateSeededContextAsync(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(context);
        return context;
    }
}
