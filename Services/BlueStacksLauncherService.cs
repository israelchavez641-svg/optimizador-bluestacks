using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Optimizador.Services;
public record GameChoice(string Name, string Package, bool HasShortcut);
public static class BlueStacksLauncherService
{
    private static readonly GameChoice[] Supported =
    [
        new("Free Fire", "com.dts.freefireth", false),
        new("Free Fire MAX", "com.dts.freefiremax", false)
    ];
    public static string FindPlayer()
    {
        var paths = new List<string>();
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                using var key = root.OpenSubKey(@"SOFTWARE\BlueStacks_nxt");
                foreach (var name in new[] { "InstallDir", "InstallPath" })
                    if (key?.GetValue(name) is string dir) paths.Add(Path.Combine(dir, "HD-Player.exe"));
            }
            catch { }
        }
        paths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "BlueStacks_nxt", "HD-Player.exe"));
        return paths.FirstOrDefault(File.Exists) ?? throw new FileNotFoundException("No se encontró el reproductor de BlueStacks.");
    }
    public static (string Instance, string Package)? ParseShortcut(string arguments)
    {
        static string? Option(string args, string name)
        {
            var match = Regex.Match(args, @"(?:^|\s)--" + name + @"(?:\s+|=)(?:""(?<v>[^""]+)""|(?<v>[^\s]+))",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            return match.Success ? match.Groups["v"].Value : null;
        }
        var instance = Option(arguments, "instance");
        var package = Option(arguments, "package");
        if (instance == null || package == null || !Supported.Any(g => g.Package == package)) return null;
        return (instance, package);
    }
    public static List<GameChoice> Discover(string instance)
    {
        var found = new HashSet<string>(StringComparer.Ordinal);
        string player = Path.GetFullPath(FindPlayer());
        var roots = new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory,
            Environment.SpecialFolder.StartMenu, Environment.SpecialFolder.CommonStartMenu };
        var type = Type.GetTypeFromProgID("WScript.Shell");
        object? shell = null;
        try
        {
            if (type != null) shell = Activator.CreateInstance(type);
            if (shell == null) return Supported.ToList();
            foreach (var folder in roots.Select(Environment.GetFolderPath).Where(Directory.Exists).Distinct())
            {
                IEnumerable<string> links;
                try { links = Directory.GetFiles(folder, "*.lnk", SearchOption.AllDirectories); }
                catch (IOException) { continue; }
                catch (UnauthorizedAccessException) { continue; }
                foreach (var link in links)
                {
                    object? shortcut = null;
                    try
                    {
                        shortcut = ((dynamic)shell).CreateShortcut(link);
                        string target = ((dynamic)shortcut).TargetPath;
                        string args = ((dynamic)shortcut).Arguments;
                        if (string.IsNullOrWhiteSpace(target) || !Path.GetFullPath(target).Equals(player, StringComparison.OrdinalIgnoreCase)) continue;
                        if (ParseShortcut(args) is { } parsed && parsed.Instance.Equals(instance, StringComparison.OrdinalIgnoreCase))
                            found.Add(parsed.Package);
                    }
                    catch { }
                    finally { if (shortcut != null && Marshal.IsComObject(shortcut)) Marshal.FinalReleaseComObject(shortcut); }
                }
            }
        }
        finally { if (shell != null && Marshal.IsComObject(shell)) Marshal.FinalReleaseComObject(shell); }
        return Supported.Select(g => g with { HasShortcut = found.Contains(g.Package) }).OrderByDescending(g => g.HasShortcut).ToList();
    }
    public static string Launch(string config, string instance, string package)
    {
        if (!OptimizationService.Instances(config).Any(i => i.Name.Equals(instance, StringComparison.Ordinal)))
            throw new ArgumentException("Seleccione una instancia existente.");
        if (!Supported.Any(g => g.Package == package)) throw new ArgumentException("Seleccione Free Fire o Free Fire MAX.");
        var start = new ProcessStartInfo(FindPlayer()) { UseShellExecute = false };
        foreach (var arg in new[] { "--instance", instance, "--cmd", "launchAppWithBsx", "--package", package, "--source", "desktop_shortcut" })
            start.ArgumentList.Add(arg);
        using var process = Process.Start(start) ?? throw new IOException("No se pudo abrir BlueStacks.");
        return "Solicitud de apertura enviada a BlueStacks.";
    }
    public static void SelfTest()
    {
        var result = ParseShortcut("--instance Pie64 --cmd launchAppWithBsx --package \"com.dts.freefireth\" --source desktop_shortcut");
        if (result != ("Pie64", "com.dts.freefireth") || ParseShortcut("--instance Pie64 --package desconocido") != null)
            throw new Exception("Falló la prueba de accesos directos.");
    }
}
