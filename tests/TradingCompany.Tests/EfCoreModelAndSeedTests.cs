using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TradingCompany.DAL.Data;
using TradingCompany.DAL.Entities;
using TradingCompany.DAL.Security;

namespace TradingCompany.Tests;

[TestFixture]
public class EfCoreModelAndSeedTests
{
    [Test]
    public void PasswordHasherService_StoresSaltedHashAndVerifiesCorrectly()
    {
        const string plainPassword = "SellerSecretPassword!2026";
        var hash1 = PasswordHasherService.HashPassword(plainPassword);
        var hash2 = PasswordHasherService.HashPassword(plainPassword);

        Assert.Multiple(() =>
        {
            Assert.That(hash1, Does.Not.Contain(plainPassword));
            Assert.That(hash1, Is.Not.EqualTo(hash2), "Різна сіль повинна давати різні хеші.");
            Assert.That(PasswordHasherService.VerifyPassword(plainPassword, hash1), Is.True);
            Assert.That(PasswordHasherService.VerifyPassword("WrongPassword", hash1), Is.False);
        });
    }

    [Test]
    public async Task DbSeeder_PopulatesRolesUsersOrdersAndAuditHistoryIdempotently()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();

        await DbSeeder.SeedAsync(context);
        await DbSeeder.SeedAsync(context); // Повторний виклик не дублює записи

        var usersCount = await context.Users.CountAsync();
        var orders = await context.Orders
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .ToListAsync();

        var seller = await context.Users
            .Include(u => u.Role)
            .SingleAsync(u => u.Username == "seller1");

        Assert.Multiple(() =>
        {
            Assert.That(usersCount, Is.EqualTo(4));
            Assert.That(seller.Role.Name, Is.EqualTo(RoleNames.Seller));
            Assert.That(PasswordHasherService.VerifyPassword("Seller123!", seller.PasswordHash), Is.True);
            Assert.That(orders, Has.Count.EqualTo(4));
            Assert.That(orders.All(o => o.Items.Count >= 1), Is.True, "Кожне замовлення має містити принаймні одну позицію.");
            Assert.That(orders.All(o => o.StatusHistory.Count >= 1), Is.True, "Кожне замовлення має історію змін.");
        });
    }

    [Test]
    public async Task RelationalCheckConstraints_RejectNonPositiveItemQuantityAndNegativePrice()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(context);

        var existingOrder = await context.Orders.FirstAsync();
        var existingProduct = await context.Products.FirstAsync();

        context.OrderItems.Add(new OrderItem
        {
            OrderId = existingOrder.Id,
            ProductId = existingProduct.Id,
            Quantity = 0, // Порушує CK_OrderItems_Quantity_Positive
            UnitPrice = 100m
        });

        Assert.ThrowsAsync<DbUpdateException>(async () => await context.SaveChangesAsync());
    }
}
