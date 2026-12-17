using System.Windows;
using ArgosSharp.Desktop.Shared;
using Microsoft.AspNetCore.Components.WebView.Wpf;

namespace ArgosSharp.Desktop;

/// <summary>
/// Native WPF shell that hosts the Blazor Hybrid UI.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow(IDesktopFacade facade)
    {
        InitializeComponent();

        var rootComponent = new RootComponent
        {
            Selector = "#app",
            ComponentType = typeof(Main)
        };
        rootComponent.Parameters = new Dictionary<string, object?>
        {
            ["Facade"] = facade
        };

        BlazorWebView!.RootComponents.Add(rootComponent);
    }
}
