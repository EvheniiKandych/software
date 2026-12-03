using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TradingCompany.DAL.Data;

/// <summary>
/// Design-time фабрика для генерації міграцій EF Core без збереження секретів у коді.
/// Використовує змінну середовища TRADINGCOMPANY_CONNECTION_STRING або локальний шаблон за замовчуванням.
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("TRADINGCOMPANY_CONNECTION_STRING")
            ?? "Server=localhost;Database=TradingCompanyDb;Integrated Security=True;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new AppDbContext(optionsBuilder.Options);
    }
}
