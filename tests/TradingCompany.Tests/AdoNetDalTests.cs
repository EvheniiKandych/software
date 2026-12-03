using System.Data;
using Microsoft.Data.SqlClient;
using TradingCompany.DAL.AdoNet;
using TradingCompany.DAL.Enums;

namespace TradingCompany.Tests;

[TestFixture]
public class AdoNetDalTests
{
    private const string DummyConnectionString =
        "Server=localhost;Database=TradingCompanyDb;Integrated Security=True;TrustServerCertificate=True;";

    [TestCase("")]
    [TestCase("   ")]
    public void Constructors_EmptyConnectionString_ThrowsArgumentException(string invalidConnectionString)
    {
        Assert.Throws<ArgumentException>(() => _ = new CategoryAdoDal(invalidConnectionString));
        Assert.Throws<ArgumentException>(() => _ = new OrderAdoDal(invalidConnectionString));
    }

    [Test]
    public void GetOrdersFilteredAsync_DateFromGreaterThanDateTo_ThrowsArgumentException()
    {
        var dal = new OrderAdoDal(DummyConnectionString);
        var dateFrom = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc);
        var dateTo = new DateTime(2026, 12, 01, 0, 0, 0, DateTimeKind.Utc);

        Assert.ThrowsAsync<ArgumentException>(async () =>
            await dal.GetOrdersFilteredAsync(dateFrom, dateTo, OrderStatus.PendingProcessing));
    }

    [Test]
    public void BuildFilteredOrdersCommand_UsesTypedSqlParametersWithoutConcatenation()
    {
        using var connection = new SqlConnection(DummyConnectionString);
        var dateFrom = new DateTime(2026, 11, 01, 0, 0, 0, DateTimeKind.Utc);
        var dateTo = new DateTime(2026, 11, 30, 23, 59, 59, DateTimeKind.Utc);

        using var command = OrderAdoDal.BuildFilteredOrdersCommand(
            connection,
            dateFrom,
            dateTo,
            OrderStatus.Paid);

        Assert.Multiple(() =>
        {
            Assert.That(command.Parameters.Count, Is.EqualTo(3));
            Assert.That(command.Parameters["@dateFromUtc"].SqlDbType, Is.EqualTo(SqlDbType.DateTime2));
            Assert.That(command.Parameters["@dateFromUtc"].Value, Is.EqualTo(dateFrom));
            Assert.That(command.Parameters["@dateToUtc"].Value, Is.EqualTo(dateTo));
            Assert.That(command.Parameters["@status"].SqlDbType, Is.EqualTo(SqlDbType.Int));
            Assert.That(command.Parameters["@status"].Value, Is.EqualTo((int)OrderStatus.Paid));
            Assert.That(command.CommandText, Does.Contain("@dateFromUtc"));
            Assert.That(command.CommandText, Does.Contain("@dateToUtc"));
            Assert.That(command.CommandText, Does.Contain("@status"));
        });
    }

    [Test]
    public void BuildFilteredOrdersCommand_NullFilters_BindsDbNullValues()
    {
        using var connection = new SqlConnection(DummyConnectionString);

        using var command = OrderAdoDal.BuildFilteredOrdersCommand(connection, null, null, null);

        Assert.Multiple(() =>
        {
            Assert.That(command.Parameters["@dateFromUtc"].Value, Is.EqualTo(DBNull.Value));
            Assert.That(command.Parameters["@dateToUtc"].Value, Is.EqualTo(DBNull.Value));
            Assert.That(command.Parameters["@status"].Value, Is.EqualTo(DBNull.Value));
        });
    }
}
