using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Optimizador.Models;
using Optimizador.Services;
using Optimizador.ViewModels;

namespace Optimizador;
public partial class MainWindow : Window
{
    private readonly MainViewModel vm = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(2) };
    private List<Difference> preview = [];
    private string previewPath = "";
    private bool watchdog, playerWasRunning;
    private readonly PlayerTuningService tuning = new();
    private bool watchPowerAttempted, watchOwnsPower;
    private string lastTuningError = "";
    private string? originalScheme;
    private string? createdScheme;
    private double lastCpu, lastSeconds;
    private readonly Stopwatch sampleClock = Stopwatch.StartNew();
    private string gpuMetrics = "No disponible";
    private bool samplingGpu;
    public MainWindow()
    {
        InitializeComponent();
        Sections.SelectedIndex = 0;
        DataContext = vm;
        vm.ConfigPath = WindowsServices.FindConfig() ?? "";
        Loaded += (_, _) => { RefreshHardware(); Detect(null!, null!); Refresh(); timer.Start(); };
        timer.Tick += (_, _) => Guard(Tick);
        Closed += (_, _) => { timer.Stop(); tuning.Restore(); Guard(RestorePower); };
    }
    private void Navigate(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (Sections != null && Navigation != null && Navigation.SelectedIndex >= 0)
        {
            Sections.SelectedIndex = Navigation.SelectedIndex;
            if (IsLoaded && Navigation.SelectedIndex == 2) _ = RefreshGameChoices(vm.Instance);
        }
    }
    private void Guard(Action action)
    {
        try { action(); }
        catch (Exception ex) { vm.Record("Error: " + ex.Message); }
    }
    private void RefreshHardware()
    {
        var d = WindowsServices.Detect();
        vm.Hardware = $"CPU: {d.Cpu} · {d.Cores} núcleos / {d.Threads} hilos\nRAM: {d.RamMb} MB\nGPU: {d.Gpus}\nPantalla principal: {d.Display}\nAlimentación: {d.Power}\nVirtualización de hardware: {d.Virtualization}";
    }
    private void Hardware(object sender, RoutedEventArgs e) => Guard(RefreshHardware);
    private void Browse(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Configuración BlueStacks|bluestacks.conf|Archivos|*.*" };
        if (dialog.ShowDialog() == true) { vm.ConfigPath = dialog.FileName; Detect(sender, e); }
    }
    private void Detect(object sender, RoutedEventArgs e) => Guard(() =>
    {
        vm.Instances.Clear();
        preview.Clear(); vm.Diff = "";
        if (!File.Exists(vm.ConfigPath)) { vm.Record("No se encontró bluestacks.conf. Seleccione el archivo."); return; }
        foreach (var item in OptimizationService.Instances(vm.ConfigPath)) vm.Instances.Add(item.Name);
        vm.Instance = vm.Instances.FirstOrDefault() ?? "";
        vm.Record($"Instancias detectadas: {vm.Instances.Count}");
    });
    private void AutoPreview(object sender, RoutedEventArgs e) => Guard(() =>
    {
        int cores = Math.Clamp((int)(Environment.ProcessorCount * 0.55), 1, 16);
        long available = WindowsServices.AvailableMb();
        int ram = (int)Math.Clamp(available / 2 / 256 * 256, 1024, 16384);
        vm.Cores = cores.ToString(); vm.Ram = ram.ToString(); vm.Fps = 120;
        MakePreview(true);
        Navigation.SelectedIndex = 1;
    });
    private void Preview(object sender, RoutedEventArgs e) => Guard(() => MakePreview());
    private void LoadAdvanced(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var keys = OptimizationService.AdvancedKeys(vm.ConfigPath, vm.Instance);
        vm.AdvancedKeys.Clear();
        foreach (var key in keys.Keys.Order()) vm.AdvancedKeys.Add(key);
        vm.AdvancedKey = ""; vm.AdvancedValue = "";
        vm.Record($"Claves avanzadas disponibles: {keys.Count}. Introduzca valores compatibles con su versión.");
    });
    private void MakePreview(bool automatic = false)
    {
        preview.Clear(); vm.Diff = "";
        if (!int.TryParse(vm.Cores, out int cores) || !int.TryParse(vm.Ram, out int ram))
            throw new ArgumentException("CPU y RAM deben ser números enteros.");
        preview = OptimizationService.Preview(vm.ConfigPath, vm.Instance, cores, ram, vm.Fps, automatic);
        if (!string.IsNullOrEmpty(vm.AdvancedKey))
        {
            var keys = OptimizationService.AdvancedKeys(vm.ConfigPath, vm.Instance);
            if (!keys.TryGetValue(vm.AdvancedKey, out var current) || string.IsNullOrWhiteSpace(vm.AdvancedValue))
                throw new ArgumentException("Seleccione una clave válida e introduzca su valor.");
            if (current != vm.AdvancedValue) preview.Add(new(vm.AdvancedKey, current, vm.AdvancedValue));
        }
        previewPath = vm.ConfigPath;
        vm.Diff = string.Join("\n", preview.Select(d => $"{d.Key} | {d.Current} → {d.Next}"));
        vm.Record(preview.Count == 0 ? "No hay claves existentes que cambiar." : "Vista previa lista. Consulte la pestaña Ajustes.");
    }
    private void Apply(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (previewPath != vm.ConfigPath || preview.Count == 0) throw new IOException("Genere primero una vista previa.");
        if (MessageBox.Show("¿Aplicar los cambios mostrados? BlueStacks debe estar cerrado.", "Aplicar", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        var backup = OptimizationService.Apply(vm.ConfigPath, preview);
        preview.Clear(); vm.Diff = "";
        vm.Record("Configuración aplicada. Copia: " + backup.Directory); Refresh();
    });
    private void Tick()
    {
        var processes = Process.GetProcessesByName("HD-Player");
        bool running = processes.Length > 0;
        string priority = "—";
        double cpu = 0;
        foreach (var p in processes)
        {
            using (p) { try { priority = p.PriorityClass.ToString(); cpu += p.TotalProcessorTime.TotalSeconds; } catch { } }
        }
        vm.Metrics = $"BlueStacks: {(running ? "En ejecución" : "Cerrado")}\nPrioridad: {priority}\nRAM disponible: {WindowsServices.AvailableMb()} MB";
        var now = sampleClock.Elapsed.TotalSeconds;
        var percent = now > lastSeconds && playerWasRunning && running
            ? Math.Clamp((cpu - lastCpu) / (now - lastSeconds) / Environment.ProcessorCount * 100, 0, 100) : 0;
        lastCpu = cpu; lastSeconds = now;
        vm.Metrics += $"\nCPU del reproductor: {percent:F1}%\nGPU (utilización / temperatura si disponible): {gpuMetrics}";
        if (!samplingGpu) _ = SampleGpu();
        if (watchdog && running)
        {
            int.TryParse(vm.Affinity, out int affinity);
            var error = tuning.Apply(vm.TunePower, Math.Clamp(affinity, 0, Environment.ProcessorCount));
            if (error.Length > 0 && error != lastTuningError) vm.Record(error);
            lastTuningError = error;
            if (vm.WatchPower && !watchPowerAttempted && originalScheme == null)
            {
                watchPowerAttempted = true;
                try { ActivatePower(); watchOwnsPower = true; }
                catch (Exception ex) { vm.Record("Plan de energía: " + ex.Message); }
            }
        }
        if (!running && playerWasRunning)
        {
            tuning.Restore();
            if (watchOwnsPower || originalScheme != null) RestorePower();
            watchPowerAttempted = false; watchOwnsPower = false;
        }
        playerWasRunning = running;
    }
    private async Task SampleGpu()
    {
        samplingGpu = true;
        try { gpuMetrics = await Task.Run(WindowsServices.GpuMetrics); }
        finally { samplingGpu = false; }
    }
    private void WatchdogOn(object sender, RoutedEventArgs e) => watchdog = true;
    private void WatchdogOff(object sender, RoutedEventArgs e)
    {
        watchdog = false;
        tuning.Restore();
        if (watchOwnsPower) Guard(RestorePower);
        watchOwnsPower = false; watchPowerAttempted = false;
    }
    private async void CloseBlueStacks(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("¿Cerrar BlueStacks y su servicio para editar la configuración?", "Cerrar BlueStacks", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        try { await Task.Run(() => WindowsServices.CloseBlueStacks(false)); vm.Record("BlueStacks cerrado."); }
        catch (Exception ex)
        {
            if (MessageBox.Show(ex.Message + "\n¿Forzar el cierre del reproductor y agente? Se perderá la sesión en curso.", "Cierre forzado", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            try { await Task.Run(() => WindowsServices.CloseBlueStacks(true)); vm.Record("BlueStacks cerrado."); }
            catch (Exception failure) { vm.Record("Error: " + failure.Message); }
        }
    }
    private async Task AndroidAction(Func<Task<string>> action)
    {
        if (!vm.AndroidReady) return;
        vm.AndroidReady = false;
        try { vm.Record("Operación Android en curso…"); vm.Record(await action()); }
        catch (Exception ex) { vm.Record("Error Android: " + ex.Message); }
        finally { vm.AndroidReady = true; }
    }
    private int gameRefreshVersion;
    private async Task RefreshGameChoices(string instance)
    {
        int version = ++gameRefreshVersion;
        vm.AndroidState = "Buscando accesos directos de BlueStacks…";
        try
        {
            var games = await Task.Run(() => BlueStacksLauncherService.Discover(instance));
            if (version != gameRefreshVersion) return;
            vm.Games.Clear(); vm.SelectedGame = "";
            foreach (var game in games) vm.Games.Add(game);
            vm.SelectedGame = games.FirstOrDefault()?.Package ?? "";
            vm.AndroidState = games.Any(g => g.HasShortcut)
                ? $"Acceso directo encontrado para {instance}. Selecciona el juego para abrirlo."
                : $"Sin accesos directos para {instance}. Puedes elegir un juego instalado en esa instancia.";
        }
        catch (Exception ex)
        {
            if (version == gameRefreshVersion) vm.AndroidState = "No se pudo localizar BlueStacks: " + ex.Message;
        }
    }
    private async void GameInstanceChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (IsLoaded && e.AddedItems.Count > 0 && e.AddedItems[0] is string instance)
            await RefreshGameChoices(instance);
    }
    private async void DetectGames(object sender, RoutedEventArgs e) => await RefreshGameChoices(vm.Instance);
    private void LaunchGame(object sender, RoutedEventArgs e) => Guard(() =>
        vm.Record(BlueStacksLauncherService.Launch(vm.ConfigPath, vm.Instance, vm.SelectedGame)));
    private async void CompileGame(object sender, RoutedEventArgs e) =>
        await AndroidAction(() => AndroidPerformanceService.Compile(vm.ConfigPath, vm.Instance, vm.SelectedGame));
    private async void DisableAnimations(object sender, RoutedEventArgs e) =>
        await AndroidAction(() => AndroidPerformanceService.SetAnimations(vm.ConfigPath, vm.Instance, false));
    private async void RestoreAnimations(object sender, RoutedEventArgs e) =>
        await AndroidAction(() => AndroidPerformanceService.SetAnimations(vm.ConfigPath, vm.Instance, true));
    private async void TrimCache(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("¿Solicitar a Android liberar cachés de aplicaciones? Puede afectar a otros juegos.", "Caché Android", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        await AndroidAction(() => AndroidPerformanceService.TrimCache(vm.ConfigPath, vm.Instance));
    }
    private void Gpu(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var dialog = new OpenFileDialog { Filter = "BlueStacks Player|HD-Player.exe" };
        if (dialog.ShowDialog() != true) return;
        if (!File.Exists(vm.ConfigPath)) throw new IOException("Seleccione primero el archivo de configuración.");
        var backup = BackupService.Create(vm.ConfigPath, dialog.FileName);
        BackupService.SetGpu(dialog.FileName);
        vm.Record("Preferencia de GPU guardada. Copia: " + backup.Directory); Refresh();
    });
    private void Power(object sender, RoutedEventArgs e) => Guard(() => ActivatePower());
    private void UltimatePower(object sender, RoutedEventArgs e) => Guard(() => ActivatePower(true));
    private void ActivatePower(bool ultimate = false)
    {
        if (!File.Exists(vm.ConfigPath)) throw new IOException("Seleccione primero el archivo de configuración.");
        if (originalScheme != null) { vm.Record("El plan original ya está guardado."); return; }
        var backup = BackupService.Create(vm.ConfigPath);
        originalScheme = backup.PowerScheme ?? throw new IOException("No se pudo identificar el plan actual.");
        try
        {
            if (ultimate)
            {
                var output = WindowsServices.Run("powercfg.exe", "/duplicatescheme", "e9a42b02-d5df-448d-aa00-03f14749eb61");
                createdScheme = System.Text.RegularExpressions.Regex.Match(output, @"[0-9a-fA-F]{8}(?:-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}").Value;
                if (createdScheme.Length == 0) { createdScheme = null; throw new IOException("No se identificó el plan creado."); }
            }
            WindowsServices.Run("powercfg.exe", "/setactive", ultimate ? createdScheme! : "SCHEME_MIN");
        }
        catch
        {
            if (createdScheme != null) { try { WindowsServices.Run("powercfg.exe", "/delete", createdScheme); } catch { } }
            createdScheme = null; originalScheme = null; throw;
        }
        vm.Record("Plan de rendimiento activado. Se restaurará al cerrar BlueStacks o esta aplicación."); Refresh();
    }
    private void RestorePower()
    {
        if (originalScheme == null) return;
        WindowsServices.Run("powercfg.exe", "/setactive", originalScheme);
        originalScheme = null;
        watchOwnsPower = false;
        if (createdScheme != null)
        {
            var scheme = createdScheme; createdScheme = null;
            try { WindowsServices.Run("powercfg.exe", "/delete", scheme); }
            catch (Exception ex) { vm.Record("No se pudo retirar el plan temporal: " + ex.Message); }
        }
        vm.Record("Plan de energía original restaurado.");
    }
    private void TrimMemory(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (MessageBox.Show("¿Liberar memoria de procesos secundarios? Puede causar pausas breves.", "Memoria", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        vm.Record(WorkingSetService.TrimSecondary());
    });
    private void CleanTemp(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (MessageBox.Show("¿Archivar registros y temporales de más de siete días? Cierre BlueStacks primero.", "Temporales", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        vm.Record(TemporaryFilesService.Clean(vm.ConfigPath));
    });
    private void RestoreTemp(object sender, RoutedEventArgs e) => Guard(() => vm.Record(TemporaryFilesService.RestoreLatest()));
    private void Refresh()
    {
        vm.Backups.Clear();
        foreach (var backup in BackupService.List()) vm.Backups.Add(backup);
    }
    private void RefreshBackups(object sender, RoutedEventArgs e) => Guard(Refresh);
    private void Restore(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (vm.SelectedBackup is not { } backup) throw new IOException("Seleccione una copia.");
        if (MessageBox.Show("¿Restaurar esta copia? Se reemplazará la configuración actual.", "Restaurar", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        BackupService.Create(backup.ConfigPath, backup.GpuPath);
        BackupService.Restore(backup);
        originalScheme = null;
        vm.Record("Copia restaurada."); Refresh(); Detect(sender, e);
    });
    private void Export(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var dialog = new SaveFileDialog { Filter = "Texto|*.txt", FileName = "optimizador-log.txt" };
        if (dialog.ShowDialog() == true) { File.WriteAllText(dialog.FileName, vm.Log); vm.Record("Log exportado."); }
    });
}
