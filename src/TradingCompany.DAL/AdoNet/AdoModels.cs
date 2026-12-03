using TradingCompany.DAL.Enums;

namespace TradingCompany.DAL.AdoNet;

/// <summary>
/// Проєкція рядка категорії для навчального модуля ADO.NET.
/// </summary>
public sealed record AdoCategoryRow(
    int Id,
    string Name,
    bool IsActive);

/// <summary>
/// Проєкція рядка замовлення для списку замовлень через ADO.NET.
/// </summary>
public sealed record AdoOrderSummaryRow(
    int Id,
    string OrderNumber,
    DateTime CreatedAtUtc,
    string CustomerFullName,
    OrderStatus Status,
    decimal TotalAmount,
    int ItemsCount,
    string ShippingAddress);
