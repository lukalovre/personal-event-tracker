using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using EventTracker.ViewModels;
using EventTracker.Views;
using Repositories;

namespace EventTracker;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var datasource = new TsvDatasource();
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel(datasource),
                WindowStartupLocation = WindowStartupLocation.Manual
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
