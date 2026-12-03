using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TradingCompany.DAL.Data;

namespace TradingCompany.Tests;

[TestFixture]
[Category("Acceptance")]
[Category("MVC")]
public class MvcAcceptanceTests
{
    private SqliteConnection _sqliteConnection = null!;
    private WebApplicationFactory<Program> _factory = null!;

    [SetUp]
    public async Task SetUp()
    {
        _sqliteConnection = new SqliteConnection("DataSource=:memory:");
        await _sqliteConnection.OpenAsync();

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                    if (descriptor is not null)
                    {
                        services.Remove(descriptor);
                    }

                    services.AddDbContext<AppDbContext>(options =>
                        options.UseSqlite(_sqliteConnection));
                });
            });

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(db);
    }

    [TearDown]
    public async Task TearDown()
    {
        _factory.Dispose();
        await _sqliteConnection.DisposeAsync();
    }

    [Test]
    public async Task HealthEndpoint_ReturnsOkJson()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/health");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body, Does.Contain("TradingCompany.Web"));
            Assert.That(body, Does.Contain("Healthy"));
        });
    }

    [Test]
    public async Task AnonymousUser_CannotAccessSellerOrdersPage_RedirectsToLogin()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/SellerOrders");

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
            Assert.That(response.Headers.Location?.ToString(), Does.Contain("/Account/Login"));
        });
    }

    [Test]
    public async Task NonSellerUser_CannotAccessSellerOrdersPage_ReturnsForbiddenOrAccessDenied()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = true,
            HandleCookies = true
        });

        await SignInViaFormAsync(client, "buyer1", "Buyer123!");

        var response = await client.GetAsync("/SellerOrders");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(html, Does.Contain("Доступ заборонено"));
        });
    }

    [Test]
    public async Task SellerWorkflow_Login_Filter_EmptyMessage_ChangeStatus_Audit_And_Logout()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = true,
            HandleCookies = true
        });

        // 1. Вхід продавця
        await SignInViaFormAsync(client, "seller1", "Seller123!");

        // 2. Перегляд списку замовлень продавцем
        var listResponse = await client.GetAsync("/SellerOrders");
        var listHtml = await listResponse.Content.ReadAsStringAsync();
        Assert.Multiple(() =>
        {
            Assert.That(listResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(listHtml, Does.Contain("ORD-2026-0001"));
            Assert.That(listHtml, Does.Contain("ORD-2026-0004"));
        });

        // 3. Фільтр зі збереженням параметрів + порожній результат має зрозуміле повідомлення
        var emptyFilterResponse = await client.GetAsync("/SellerOrders?DateFrom=2025-01-01&DateTo=2025-01-10&Status=Paid");
        var emptyFilterHtml = await emptyFilterResponse.Content.ReadAsStringAsync();
        Assert.Multiple(() =>
        {
            Assert.That(emptyFilterResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(emptyFilterHtml, Does.Contain("Замовлень за вибраними критеріями не знайдено"));
            Assert.That(emptyFilterHtml, Does.Contain("2025-01-01"));
        });

        // 4. Перехід у деталі першого замовлення та зміна статусу з аудитом
        int pendingOrderId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            pendingOrderId = await db.Orders
                .Where(o => o.OrderNumber == "ORD-2026-0001")
                .Select(o => o.Id)
                .SingleAsync();
        }

        var detailsHtml = await client.GetStringAsync($"/SellerOrders/Details/{pendingOrderId}");
        var csrfToken = ExtractAntiForgeryToken(detailsHtml);

        var changeStatusContent = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = csrfToken,
            ["StatusForm.OrderId"] = pendingOrderId.ToString(),
            ["StatusForm.NewStatus"] = "Accepted",
            ["StatusForm.Comment"] = "Прийнято в роботу через інтеграційний тест"
        });

        var postStatusResponse = await client.PostAsync(
            $"/SellerOrders/ChangeStatus/{pendingOrderId}",
            changeStatusContent);
        var updatedDetailsHtml = WebUtility.HtmlDecode(await postStatusResponse.Content.ReadAsStringAsync());

        Assert.Multiple(() =>
        {
            Assert.That(postStatusResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(updatedDetailsHtml, Does.Contain("Прийняте"));
            Assert.That(updatedDetailsHtml, Does.Contain("Прийнято в роботу через інтеграційний тест"));
        });

        // 5. Вихід із системи завершує сеанс
        var logoutToken = ExtractAntiForgeryToken(updatedDetailsHtml);
        var logoutResponse = await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = logoutToken
        }));
        Assert.That(logoutResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        // Перевіряємо, що після виходу сторінка продавця знову захищена
        var afterLogoutCheck = await client.GetAsync("/SellerOrders");
        var afterLogoutHtml = await afterLogoutCheck.Content.ReadAsStringAsync();
        Assert.That(afterLogoutHtml, Does.Contain("Вхід у систему"));
    }

    private static async Task SignInViaFormAsync(HttpClient client, string username, string password)
    {
        var loginPageHtml = await client.GetStringAsync("/Account/Login");
        var token = ExtractAntiForgeryToken(loginPageHtml);

        var loginForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Username"] = username,
            ["Password"] = password
        });

        var response = await client.PostAsync("/Account/Login", loginForm);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    private static string ExtractAntiForgeryToken(string html)
    {
        var match = Regex.Match(
            html,
            @"name=""__RequestVerificationToken""\s+type=""hidden""\s+value=""([^""]+)""");

        if (!match.Success)
        {
            match = Regex.Match(
                html,
                @"type=""hidden""\s+name=""__RequestVerificationToken""\s+value=""([^""]+)""");
        }

        Assert.That(match.Success, Is.True, "Не знайдено AntiForgery токен у HTML-формі.");
        return match.Groups[1].Value;
    }
}
