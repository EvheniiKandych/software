using AutoMapper;
using TradingCompany.BLL.Common;
using TradingCompany.BLL.DTOs;
using TradingCompany.DAL.Entities;

namespace TradingCompany.BLL.Mapping;

/// <summary>
/// Профіль AutoMapper для відображення між сутностями DAL та DTO шару BLL.
/// </summary>
public sealed class TradingCompanyMappingProfile : Profile
{
    public TradingCompanyMappingProfile()
    {
        CreateMap<User, AuthenticatedUserDto>()
            .ForMember(d => d.RoleName, opt => opt.MapFrom(s => s.Role.Name));

        CreateMap<Product, ProductLookupDto>()
            .ForMember(d => d.CategoryName, opt => opt.MapFrom(s => s.Category.Name));

        CreateMap<OrderItem, OrderItemDto>()
            .ForMember(d => d.ProductSku, opt => opt.MapFrom(s => s.Product.Sku))
            .ForMember(d => d.ProductName, opt => opt.MapFrom(s => s.Product.Name));

        CreateMap<OrderItem, OrderItemEditDto>()
            .ReverseMap()
            .ForMember(d => d.Id, opt => opt.MapFrom(s => s.Id ?? 0))
            .ForMember(d => d.OrderId, opt => opt.Ignore())
            .ForMember(d => d.Order, opt => opt.Ignore())
            .ForMember(d => d.Product, opt => opt.Ignore())
            .ForMember(d => d.UnitPrice, opt => opt.Ignore());

        CreateMap<OrderStatusHistory, OrderStatusHistoryDto>()
            .ForMember(
                d => d.OldStatusDisplayName,
                opt => opt.MapFrom(s => s.OldStatus.HasValue ? s.OldStatus.Value.ToUkrainianDisplayName() : null))
            .ForMember(
                d => d.NewStatusDisplayName,
                opt => opt.MapFrom(s => s.NewStatus.ToUkrainianDisplayName()))
            .ForMember(d => d.ChangedByFullName, opt => opt.MapFrom(s => s.ChangedByUser.FullName))
            .ForMember(d => d.ChangedByUsername, opt => opt.MapFrom(s => s.ChangedByUser.Username));

        CreateMap<Order, OrderListItemDto>()
            .ForMember(d => d.CustomerFullName, opt => opt.MapFrom(s => s.Customer.FullName))
            .ForMember(d => d.CustomerPhone, opt => opt.MapFrom(s => s.Customer.Phone))
            .ForMember(
                d => d.ItemsSummary,
                opt => opt.MapFrom(s => string.Join(", ", s.Items.Select(i => $"{i.Product.Name} x{i.Quantity}"))))
            .ForMember(
                d => d.TotalQuantity,
                opt => opt.MapFrom(s => s.Items.Sum(i => i.Quantity)))
            .ForMember(
                d => d.StatusDisplayName,
                opt => opt.MapFrom(s => s.Status.ToUkrainianDisplayName()));

        CreateMap<Order, OrderDetailsDto>()
            .ForMember(d => d.CustomerFullName, opt => opt.MapFrom(s => s.Customer.FullName))
            .ForMember(d => d.CustomerEmail, opt => opt.MapFrom(s => s.Customer.Email))
            .ForMember(d => d.CustomerPhone, opt => opt.MapFrom(s => s.Customer.Phone))
            .ForMember(
                d => d.StatusDisplayName,
                opt => opt.MapFrom(s => s.Status.ToUkrainianDisplayName()))
            .ForMember(
                d => d.CanEdit,
                opt => opt.MapFrom(s => s.Status.CanEditOrder()))
            .ForMember(
                d => d.AllowedNextStatuses,
                opt => opt.MapFrom(s => s.Status.GetAllowedNextStatuses()))
            .ForMember(
                d => d.Items,
                opt => opt.MapFrom(s => s.Items.OrderBy(i => i.Id)))
            .ForMember(
                d => d.StatusHistory,
                opt => opt.MapFrom(s => s.StatusHistory.OrderByDescending(h => h.ChangedAtUtc).ThenByDescending(h => h.Id)));
    }
}
