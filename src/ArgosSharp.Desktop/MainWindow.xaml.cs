using System.Windows;
using ArgosSharp.Desktop.Shared;
using Microsoft.AspNetCore.Components.WebView.Wpf;

namespace ArgosSharp.Desktop;

/// <summary>
/// Native WPF shell that hosts the Blazor Hybrid UI.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow(IDesktopFacade facade, IDesktopLocalizer localizer, IServiceProvider services)
    {
        InitializeComponent();

        // BlazorWebView requires the host's service provider to start Razor components.
        BlazorWebView!.Services = services;

        var rootComponent = new RootComponent
        {
            Selector = "#app",
            ComponentType = typeof(Main)
        };
        rootComponent.Parameters = new Dictionary<string, object?>
        {
            ["Facade"] = facade,
            ["Localizer"] = localizer
        };

        BlazorWebView.RootComponents.Add(rootComponent);
    }
}
