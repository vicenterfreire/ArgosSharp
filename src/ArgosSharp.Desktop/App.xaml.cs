using System.Windows;
using ArgosSharp.Desktop.Configuration;
using ArgosSharp.Desktop.Health;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ArgosSharp.Desktop;

/// <summary>
/// WPF application entry point. Builds the local application host and lets the
/// UI talk to Application use cases directly, without an HTTP hop.
/// </summary>
public partial class App : System.Windows.Application
{
    public static IHost AppHost { get; private set; } = null!;

    public static IServiceProvider Services => AppHost.Services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var args = e.Args ?? [];
        if (args.Any(a => string.Equals(a, "--health-dashboard", StringComparison.OrdinalIgnoreCase) ||
                          string.Equals(a, "--health-check-once", StringComparison.OrdinalIgnoreCase)))
        {
            Shutdown(await HealthDashboardHost.RunHeadlessAsync(args));
            return;
        }

        var builder = Host.CreateApplicationBuilder(e.Args);
        builder.ConfigureDesktop();

        AppHost = builder.Build();
        await AppHost.StartAsync();

        var mainWindow = AppHost.Services.GetRequiredService<MainWindow>();
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (AppHost is not null)
        {
            await AppHost.StopAsync();
            AppHost.Dispose();
        }

        base.OnExit(e);
    }
}
