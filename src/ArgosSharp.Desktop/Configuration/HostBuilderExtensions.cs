using ArgosSharp.Application;
using ArgosSharp.Application.Services.JobExecutionQueue;
using ArgosSharp.Desktop.Logging;
using ArgosSharp.Desktop.Services;
using ArgosSharp.Desktop.Shared;
using ArgosSharp.Desktop.Workers;
using ArgosSharp.Domain;
using ArgosSharp.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ArgosSharp.Desktop.Configuration;

/// <summary>
/// Desktop composition root. API composition is intentionally untouched;
/// this host wires the same Application core to local infrastructure.
/// </summary>
public static class HostBuilderExtensions
{
    public static HostApplicationBuilder ConfigureDesktop(this HostApplicationBuilder builder)
    {
        var paths = new LocalAppPaths();
        paths.EnsureDirectories();

        builder.Services.AddSingleton<ILocalAppPaths>(paths);
        builder.Services.AddHttpClient();

        // Required by BlazorWebView: registers JS interop, navigation and
        // static web assets services used by wwwroot/_framework/blazor.webview.js.
        builder.Services.AddWpfBlazorWebView();

        var connectionString = $"Data Source={paths.DatabasePath}";
        builder.Services.AddLocalInfrastructure(connectionString);
        builder.Services.AddDomain();
        builder.Services.AddApplicationCore();

        // The API uses the in-memory Channel queue. Desktop uses the durable
        // DB-backed queue, so replace the Application default registration.
        builder.Services.RemoveAll<IJobExecutionQueue>();
        builder.Services.AddSingleton<ILocalJobExecutionQueue, LocalJobExecutionQueue>();
        builder.Services.AddSingleton<IJobExecutionQueue>(sp =>
            sp.GetRequiredService<ILocalJobExecutionQueue>());

        builder.Services.AddSingleton<IDesktopLocalizer, DesktopLocalizer>();
        builder.Services.AddSingleton<IDesktopFacade, DesktopFacade>();
        builder.Services.AddSingleton<MainWindow>();

        builder.Services.AddHostedService<LocalBootstrapper>();
        builder.Services.AddHostedService<LocalJobWorker>();

        builder.Logging.AddProvider(new FileLoggerProvider(paths.LogsDirectory));

        return builder;
    }
}
