using System.Windows;
using System.Windows.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TradingCompany.BLL;
using TradingCompany.DAL;
using TradingCompany.DAL.Data;
using TradingCompany.Wpf.Infrastructure;
using TradingCompany.Wpf.ViewModels;
using TradingCompany.Wpf.Views;

namespace TradingCompany.Wpf;

public partial class App : Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        _host = Host.CreateDefaultBuilder(e.Args)
            .ConfigureAppConfiguration((context, config) =>
            {
                config.SetBasePath(AppContext.BaseDirectory);
                config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
                config.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
                config.AddUserSecrets<App>(optional: true);
                config.AddEnvironmentVariables();
            })
            .ConfigureServices((context, services) =>
            {
                var connectionString = context.Configuration.GetConnectionString("DefaultConnection")
                    ?? throw new InvalidOperationException("Не знайдено рядок підключення 'DefaultConnection'.");

                services.AddTradingCompanyDal(connectionString);
                services.AddTradingCompanyBll();

                services.AddSingleton<IUserSessionService, UserSessionService>();
                services.AddTransient<LoginViewModel>();
                services.AddTransient<SellerOrdersViewModel>();
                services.AddTransient<MainWindowViewModel>();
                services.AddTransient<LoginWindow>();
                services.AddTransient<MainWindow>();
            })
            .Build();

        await _host.StartAsync();
        await TryInitializeDatabaseAsync(_host.Services);

        ShowLoginAndMainLoop();
    }

    private void ShowLoginAndMainLoop()
    {
        if (_host is null)
        {
            Shutdown();
            return;
        }

        var loginWindow = _host.Services.GetRequiredService<LoginWindow>();
        var loginResult = loginWindow.ShowDialog();

        if (loginResult != true)
        {
            Shutdown();
            return;
        }

        var mainVm = _host.Services.GetRequiredService<MainWindowViewModel>();
        var mainWindow = new MainWindow(mainVm);
        mainVm.ShowHome();

        var reloginRequested = false;
        mainVm.LogoutRequested += (_, _) =>
        {
            reloginRequested = true;
            mainWindow.Close();
        };

        mainWindow.Closed += (_, _) =>
        {
            if (reloginRequested)
            {
                ShowLoginAndMainLoop();
            }
            else
            {
                Shutdown();
            }
        };

        mainWindow.Show();
    }

    private static async Task TryInitializeDatabaseAsync(IServiceProvider services)
    {
        try
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            await DbSeeder.SeedAsync(db);
        }
        catch (Exception ex)
        {
            var logger = services.GetRequiredService<ILogger<App>>();
            logger.LogWarning(ex, "Не вдалося автоматично застосувати міграції БД під час старту WPF.");
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var logger = _host?.Services.GetService<ILogger<App>>();
        logger?.LogError(e.Exception, "Необроблений виняток у WPF UI.");

        MessageBox.Show(
            "Сталася неочікувана помилка у програмі. Деталі записано в журнал подій.",
            "Помилка застосунку",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);

        e.Handled = true;
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        base.OnExit(e);
    }
}
