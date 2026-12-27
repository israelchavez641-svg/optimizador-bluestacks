using System.Diagnostics;
using System.Text.Json;
using Optimizador.Core;

namespace Optimizador.Services;
public static class AndroidPerformanceService
{
    public static readonly string[] Packages = ["com.dts.freefireth", "com.dts.freefiremax"];
    private static readonly string[] Animations = ["window_animation_scale", "transition_animation_scale", "animator_duration_scale"];
    public static string FindAdb(string configPath)
    {
        var candidates = new List<string>();
        foreach (var view in new[] { Microsoft.Win32.RegistryView.Registry64, Microsoft.Win32.RegistryView.Registry32 })
        {
            try
            {
                using var root = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, view);
                using var key = root.OpenSubKey(@"SOFTWARE\BlueStacks_nxt");
                foreach (var name in new[] { "InstallDir", "InstallPath" })
                    if (key?.GetValue(name) is string dir) candidates.Add(Path.Combine(dir, "HD-Adb.exe"));
            }
            catch { }
        }
        candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "BlueStacks_nxt", "HD-Adb.exe"));
        return candidates.FirstOrDefault(File.Exists) ?? throw new FileNotFoundException("No se encontró HD-Adb.exe de BlueStacks.");
    }
    private static string Endpoint(string configPath, string instance)
    {
        var values = ConfigDocument.Load(configPath).Values();
        var prefix = "bst.instance." + instance + ".";
        string? port = null;
        foreach (var suffix in new[] { "status.adb_port", "adb_port" })
            if (values.TryGetValue(prefix + suffix, out port) && int.TryParse(port, out int p) && p is > 0 and <= 65535)
                return "127.0.0.1:" + p;
        return "127.0.0.1:5555";
    }
    private static async Task<string> Run(string exe, int seconds, params string[] args)
    {
        var start = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        using var process = Process.Start(start) ?? throw new IOException("No se pudo iniciar HD-Adb.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        try { await process.WaitForExitAsync(timeout.Token); }
        catch (OperationCanceledException)
        {
            try { process.Kill(); } catch { }
            throw new TimeoutException("La operación Android excedió el tiempo permitido.");
        }
        var result = (await output).Trim();
        var err = (await error).Trim();
        if (process.ExitCode != 0 || result.Contains("Error:", StringComparison.OrdinalIgnoreCase) || result.Contains("Exception", StringComparison.OrdinalIgnoreCase))
            throw new IOException((err + " " + result).Trim());
        return result;
    }
    private static async Task<(string Exe, string Endpoint)> Connect(string config, string instance)
    {
        if (string.IsNullOrWhiteSpace(instance)) throw new ArgumentException("Seleccione una instancia.");
        var exe = FindAdb(config);
        var endpoint = Endpoint(config, instance);
        await Run(exe, 15, "connect", endpoint);
        var state = await Run(exe, 15, "-s", endpoint, "get-state");
        if (state != "device") throw new IOException("La instancia no está disponible mediante ADB.");
        return (exe, endpoint);
    }
    public static async Task<string[]> Detect(string config, string instance)
    {
        var (exe, endpoint) = await Connect(config, instance);
        var installed = await Run(exe, 20, "-s", endpoint, "shell", "pm", "list", "packages");
        var lines = installed.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        return Packages.Where(p => lines.Contains("package:" + p)).ToArray();
    }
    private static void ValidatePackage(string package)
    {
        if (!Packages.Contains(package)) throw new ArgumentException("Juego no válido.");
    }
    public static async Task<string> Launch(string config, string instance, string package)
    {
        ValidatePackage(package);
        var (exe, endpoint) = await Connect(config, instance);
        return await Run(exe, 30, "-s", endpoint, "shell", "monkey", "-p", package, "1");
    }
    public static async Task<string> Compile(string config, string instance, string package)
    {
        ValidatePackage(package);
        var (exe, endpoint) = await Connect(config, instance);
        return await Run(exe, 180, "-s", endpoint, "shell", "cmd", "package", "compile", "-m", "speed", "-f", package);
    }
    public static async Task<string> TrimCache(string config, string instance)
    {
        var (exe, endpoint) = await Connect(config, instance);
        return await Run(exe, 90, "-s", endpoint, "shell", "pm", "trim-caches", "1G");
    }
    public static async Task<string> SetAnimations(string config, string instance, bool restore)
    {
        var (exe, endpoint) = await Connect(config, instance);
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OptimizadorBlueStacks", "Android");
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(Path.GetFullPath(config) + "|" + instance + "|" + endpoint))) + ".json");
        if (restore)
        {
            if (!File.Exists(file)) throw new IOException("No hay copia de animaciones para esta instancia.");
            var previous = JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(file)) ?? throw new IOException("Copia inválida.");
            foreach (var key in Animations)
            {
                if (!previous.TryGetValue(key, out var value)) continue;
                if (value == "null") await Run(exe, 15, "-s", endpoint, "shell", "settings", "delete", "global", key);
                else if (double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _))
                    await Run(exe, 15, "-s", endpoint, "shell", "settings", "put", "global", key, value);
            }
            return "Animaciones restauradas.";
        }
        if (!File.Exists(file))
        {
            var previous = new Dictionary<string,string>();
            foreach (var key in Animations)
                previous[key] = await Run(exe, 15, "-s", endpoint, "shell", "settings", "get", "global", key);
            File.WriteAllText(file, JsonSerializer.Serialize(previous));
        }
        foreach (var key in Animations)
            await Run(exe, 15, "-s", endpoint, "shell", "settings", "put", "global", key, "0");
        return "Animaciones desactivadas. Copia original guardada.";
    }
}
