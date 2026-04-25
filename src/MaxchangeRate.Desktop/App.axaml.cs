using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace MaxchangeRate.Desktop;

public partial class App : Application
{
    private TrayApplicationController? trayController;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            trayController = new TrayApplicationController(desktop);
            trayController.Start();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
