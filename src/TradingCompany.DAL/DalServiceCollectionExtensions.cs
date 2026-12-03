using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TradingCompany.DAL.AdoNet;
using TradingCompany.DAL.Data;

namespace TradingCompany.DAL;

public static class DalServiceCollectionExtensions
{
    public static IServiceCollection AddTradingCompanyDal(
        this IServiceCollection services,
        string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Рядок підключення до БД не налаштовано.", nameof(connectionString));
        }

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped(_ => new CategoryAdoDal(connectionString));
        services.AddScoped(_ => new OrderAdoDal(connectionString));

        return services;
    }
}
