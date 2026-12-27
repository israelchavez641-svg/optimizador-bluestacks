using System.Windows;
namespace Optimizador;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Contains("--self-test"))
        {
            try { Core.ConfigTests.Run(); Environment.ExitCode = 0; }
            catch (Exception ex) { Console.Error.WriteLine(ex); Environment.ExitCode = 1; }
            Shutdown();
            return;
        }
        new MainWindow().Show();
    }
}
