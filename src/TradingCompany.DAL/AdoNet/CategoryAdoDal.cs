using System.Data;
using Microsoft.Data.SqlClient;

namespace TradingCompany.DAL.AdoNet;

/// <summary>
/// Навчальний клас доступу до таблиці Categories через ADO.NET
/// (SqlConnection, параметризований SqlCommand, SqlDataReader, using).
/// </summary>
public sealed class CategoryAdoDal
{
    private readonly string _connectionString;

    public CategoryAdoDal(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Рядок підключення не може бути порожнім.", nameof(connectionString));
        }

        _connectionString = connectionString;
    }

    public async Task<IReadOnlyList<AdoCategoryRow>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT [Id], [Name], [IsActive]
            FROM [dbo].[Categories]
            ORDER BY [Name];
            """;

        var result = new List<AdoCategoryRow>();

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            result.Add(MapCategory(reader));
        }

        return result;
    }

    public async Task<AdoCategoryRow?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id), "Ідентифікатор категорії має бути додатним.");
        }

        const string sql = """
            SELECT [Id], [Name], [IsActive]
            FROM [dbo].[Categories]
            WHERE [Id] = @id;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await using var command = CreateGetByIdCommand(sql, connection, id);

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        return await reader.ReadAsync(cancellationToken)
            ? MapCategory(reader)
            : null;
    }

    public async Task<int> CreateAsync(string name, bool isActive = true, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Назва категорії не може бути порожньою.", nameof(name));
        }

        const string sql = """
            INSERT INTO [dbo].[Categories] ([Name], [IsActive])
            OUTPUT INSERTED.[Id]
            VALUES (@name, @isActive);
            """;

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@name", SqlDbType.NVarChar, 100) { Value = name.Trim() });
        command.Parameters.Add(new SqlParameter("@isActive", SqlDbType.Bit) { Value = isActive });

        await connection.OpenAsync(cancellationToken);
        var insertedId = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(insertedId);
    }

    internal static SqlCommand CreateGetByIdCommand(string sql, SqlConnection connection, int id)
    {
        var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@id", SqlDbType.Int) { Value = id });
        return command;
    }

    private static AdoCategoryRow MapCategory(SqlDataReader reader) =>
        new(
            Id: reader.GetInt32(0),
            Name: reader.GetString(1),
            IsActive: reader.GetBoolean(2));
}
