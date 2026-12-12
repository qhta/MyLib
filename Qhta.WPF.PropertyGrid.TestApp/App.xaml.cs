using System.Windows;
using System.Windows.Threading;

namespace Qhta.WPF.PropertyGrid.TestApp;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var window = new MainWindow();
        MainWindow = window;
        window.Show();

        if (e.Args.Length == 1 && e.Args[0] == "--self-test")
        {
            Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
            {
                try
                {
                    SmokeChecks.Run(window);
                    Console.WriteLine("PropertyGrid smoke checks passed.");
                    Shutdown(0);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex);
                    Shutdown(1);
                }
            });
        }
    }
}

