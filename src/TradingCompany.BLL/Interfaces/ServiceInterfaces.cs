using TradingCompany.BLL.Common;
using TradingCompany.BLL.DTOs;

namespace TradingCompany.BLL.Interfaces;

public interface IAuthService
{
    Task<ServiceResult<AuthenticatedUserDto>> AuthenticateAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default);

    Task<AuthenticatedUserDto?> GetActiveUserByIdAsync(
        int userId,
        CancellationToken cancellationToken = default);
}

public interface ICatalogService
{
    Task<IReadOnlyList<ProductLookupDto>> GetActiveProductsAsync(
        CancellationToken cancellationToken = default);
}

public interface IOrderService
{
    Task<ServiceResult<IReadOnlyList<OrderListItemDto>>> GetOrdersAsync(
        OrderFilterDto? filter = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<OrderDetailsDto>> GetOrderDetailsAsync(
        int orderId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<OrderDetailsDto>> UpdateOrderAsync(
        OrderEditDto editDto,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<OrderDetailsDto>> ChangeStatusAsync(
        ChangeOrderStatusDto changeDto,
        int actorUserId,
        CancellationToken cancellationToken = default);
}
