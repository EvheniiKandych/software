using System.Data;
using Microsoft.Data.SqlClient;
using TradingCompany.DAL.Enums;

namespace TradingCompany.DAL.AdoNet;

/// <summary>
/// Доступ до замовлень через чистий ADO.NET із параметризованою фільтрацією
/// за діапазоном дат і статусом (без конкатенації значень користувача).
/// </summary>
public sealed class OrderAdoDal
{
    private readonly string _connectionString;

    public OrderAdoDal(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Рядок підключення не може бути порожнім.", nameof(connectionString));
        }

        _connectionString = connectionString;
    }

    public async Task<IReadOnlyList<AdoOrderSummaryRow>> GetOrdersFilteredAsync(
        DateTime? dateFromUtc = null,
        DateTime? dateToUtc = null,
        OrderStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        if (dateFromUtc.HasValue && dateToUtc.HasValue && dateFromUtc.Value > dateToUtc.Value)
        {
            throw new ArgumentException("Початкова дата фільтра не може перевищувати кінцеву дату.");
        }

        if (status.HasValue && !Enum.IsDefined(status.Value))
        {
            throw new ArgumentOutOfRangeException(nameof(status), "Вказано недопустимий статус замовлення.");
        }

        await using var connection = new SqlConnection(_connectionString);
        await using var command = BuildFilteredOrdersCommand(connection, dateFromUtc, dateToUtc, status);

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var orders = new List<AdoOrderSummaryRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            orders.Add(MapOrderSummary(reader));
        }

        return orders;
    }

    public async Task<AdoOrderSummaryRow?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id), "Ідентифікатор замовлення має бути додатним.");
        }

        const string sql = """
            SELECT
                o.[Id],
                o.[OrderNumber],
                o.[CreatedAtUtc],
                c.[FullName] AS [CustomerFullName],
                o.[Status],
                o.[TotalAmount],
                COUNT(oi.[Id]) AS [ItemsCount],
                o.[ShippingAddress]
            FROM [dbo].[Orders] o
            INNER JOIN [dbo].[Customers] c ON c.[Id] = o.[CustomerId]
            LEFT JOIN [dbo].[OrderItems] oi ON oi.[OrderId] = o.[Id]
            WHERE o.[Id] = @id
            GROUP BY
                o.[Id],
                o.[OrderNumber],
                o.[CreatedAtUtc],
                c.[FullName],
                o.[Status],
                o.[TotalAmount],
                o.[ShippingAddress];
            """;

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@id", SqlDbType.Int) { Value = id });

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        return await reader.ReadAsync(cancellationToken)
            ? MapOrderSummary(reader)
            : null;
    }

    public static SqlCommand BuildFilteredOrdersCommand(
        SqlConnection connection,
        DateTime? dateFromUtc,
        DateTime? dateToUtc,
        OrderStatus? status)
    {
        const string sql = """
            SELECT
                o.[Id],
                o.[OrderNumber],
                o.[CreatedAtUtc],
                c.[FullName] AS [CustomerFullName],
                o.[Status],
                o.[TotalAmount],
                COUNT(oi.[Id]) AS [ItemsCount],
                o.[ShippingAddress]
            FROM [dbo].[Orders] o
            INNER JOIN [dbo].[Customers] c ON c.[Id] = o.[CustomerId]
            LEFT JOIN [dbo].[OrderItems] oi ON oi.[OrderId] = o.[Id]
            WHERE (@dateFromUtc IS NULL OR o.[CreatedAtUtc] >= @dateFromUtc)
              AND (@dateToUtc IS NULL OR o.[CreatedAtUtc] <= @dateToUtc)
              AND (@status IS NULL OR o.[Status] = @status)
            GROUP BY
                o.[Id],
                o.[OrderNumber],
                o.[CreatedAtUtc],
                c.[FullName],
                o.[Status],
                o.[TotalAmount],
                o.[ShippingAddress]
            ORDER BY o.[CreatedAtUtc] DESC, o.[Id] DESC;
            """;

        var command = new SqlCommand(sql, connection);

        command.Parameters.Add(new SqlParameter("@dateFromUtc", SqlDbType.DateTime2)
        {
            Value = dateFromUtc.HasValue ? dateFromUtc.Value : DBNull.Value
        });

        command.Parameters.Add(new SqlParameter("@dateToUtc", SqlDbType.DateTime2)
        {
            Value = dateToUtc.HasValue ? dateToUtc.Value : DBNull.Value
        });

        command.Parameters.Add(new SqlParameter("@status", SqlDbType.Int)
        {
            Value = status.HasValue ? (int)status.Value : DBNull.Value
        });

        return command;
    }

    private static AdoOrderSummaryRow MapOrderSummary(SqlDataReader reader) =>
        new(
            Id: reader.GetInt32(0),
            OrderNumber: reader.GetString(1),
            CreatedAtUtc: reader.GetDateTime(2),
            CustomerFullName: reader.GetString(3),
            Status: (OrderStatus)reader.GetInt32(4),
            TotalAmount: reader.GetDecimal(5),
            ItemsCount: reader.GetInt32(6),
            ShippingAddress: reader.GetString(7));
}
