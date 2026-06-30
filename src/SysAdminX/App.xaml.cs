using System.Windows;
using System.Windows.Threading;
using SysAdminX.Core;
using SysAdminX.ViewModels;

namespace SysAdminX;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = AppServices.Initialize();
        RegisterGlobalExceptionHandlers(services);

        var window = new MainWindow
        {
            DataContext = new ShellViewModel(services)
        };
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        AppServices.Current?.Logger.Info("SysAdminX exited.");
        base.OnExit(e);
    }

    private static void RegisterGlobalExceptionHandlers(AppServices services)
    {
        Current.DispatcherUnhandledException += (_, args) =>
        {
            services.Logger.Error("Unhandled UI exception.", args.Exception);
            MessageBox.Show(
                $"SysAdminX encountered an error but will keep running.\n\n{args.Exception.Message}",
                "SysAdminX Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
                services.Logger.Error("Unhandled app-domain exception.", ex);
            else
                services.Logger.Error($"Unhandled app-domain exception object: {args.ExceptionObject}");
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            services.Logger.Error("Unobserved task exception.", args.Exception);
            args.SetObserved();
        };
    }
}
