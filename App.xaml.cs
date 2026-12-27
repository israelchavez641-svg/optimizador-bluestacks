using System.Windows;
namespace Optimizador;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Length == 2 && e.Args[0] == "--check-games")
        {
            try
            {
                var config = Services.WindowsServices.FindConfig() ?? throw new FileNotFoundException("No se encontró la configuración.");
                var results = Services.OptimizationService.Instances(config)
                    .Select(i => new { Instance = i.Name, Games = Services.BlueStacksLauncherService.Discover(i.Name) });
                File.WriteAllText(e.Args[1], System.Text.Json.JsonSerializer.Serialize(results, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
                Environment.ExitCode = 0;
            }
            catch (Exception ex) { File.WriteAllText(e.Args[1], ex.Message); Environment.ExitCode = 1; }
            Shutdown();
            return;
        }
        if (e.Args.Contains("--self-test"))
        {
            try { Core.ConfigTests.Run(); Services.BlueStacksLauncherService.SelfTest(); Environment.ExitCode = 0; }
            catch (Exception ex) { Console.Error.WriteLine(ex); Environment.ExitCode = 1; }
            Shutdown();
            return;
        }
        new MainWindow().Show();
    }
}
