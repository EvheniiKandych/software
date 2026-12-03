using Microsoft.Extensions.DependencyInjection;
using TradingCompany.BLL.Interfaces;
using TradingCompany.BLL.Mapping;
using TradingCompany.BLL.Services;

namespace TradingCompany.BLL;

public static class BllServiceCollectionExtensions
{
    public static IServiceCollection AddTradingCompanyBll(this IServiceCollection services)
    {
        services.AddAutoMapper(typeof(TradingCompanyMappingProfile).Assembly);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IOrderService, OrderService>();

        return services;
    }
}
