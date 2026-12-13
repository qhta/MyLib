using System.Globalization;
using System.Windows;
using System.Windows.Threading;

namespace Qhta.WPF.PropertyGrid.TestApp;

public partial class App : Application
{
    public App()
    {
        var args = Environment.GetCommandLineArgs();
        var cultureArgument = args.FirstOrDefault(arg => arg.StartsWith("--localization-test=", StringComparison.Ordinal));
        if (cultureArgument != null)
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureArgument.Substring("--localization-test=".Length));
        else if (args.Contains("--self-test"))
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var window = new MainWindow();
        MainWindow = window;
        window.Show();

        var localizationTest = e.Args.Any(arg => arg.StartsWith("--localization-test=", StringComparison.Ordinal));
        if (localizationTest || e.Args.Contains("--self-test"))
        {
            Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
            {
                try
                {
                    if (localizationTest)
                        SmokeChecks.CheckLocalization(window);
                    else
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

