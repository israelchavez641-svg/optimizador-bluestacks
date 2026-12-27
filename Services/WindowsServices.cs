using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;
using Optimizador.Models;

namespace Optimizador.Services;
public static class WindowsServices
{
    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length, Load;
        public ulong TotalPhysical, AvailablePhysical, TotalPageFile, AvailablePageFile, TotalVirtual, AvailableVirtual, AvailableExtended;
    }
    [DllImport("kernel32.dll")] private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
    [StructLayout(LayoutKind.Sequential)]
    private struct PowerStatus { public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag; public uint BatteryLifeTime, BatteryFullLifeTime; }
    [DllImport("kernel32.dll")] private static extern bool GetSystemPowerStatus(out PowerStatus status);
    public static long AvailableMb()
    {
        var m = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        return GlobalMemoryStatusEx(ref m) ? (long)(m.AvailablePhysical / 1048576) : 0;
    }
    public static string GpuMetrics()
    {
        try
        {
            var result = Run("nvidia-smi.exe", "--query-gpu=name,utilization.gpu,temperature.gpu", "--format=csv,noheader,nounits").Trim();
            if (result.Length > 0) return result;
        }
        catch { }
        try
        {
            var result = Run("powershell.exe", "-NoProfile", "-NonInteractive", "-Command",
                "$v = Get-CimInstance Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine -ErrorAction Stop | Where-Object { $_.Name -match 'engtype_3D' } | Group-Object { $_.Name -replace '^pid_[0-9]+_', '' } | ForEach-Object { ($_.Group | Measure-Object UtilizationPercentage -Sum).Sum }; if ($v) { [Math]::Min(100, ($v | Measure-Object -Maximum).Maximum) }").Trim();
            return result.Length > 0 ? "Motor 3D: " + result + "%" : "No disponible";
        }
        catch { return "No disponible"; }
    }
    private static string Query(string className, string property)
    {
        try
        {
            return Run("powershell.exe", "-NoProfile", "-NonInteractive", "-Command",
                "(Get-CimInstance -ClassName " + className + " -ErrorAction Stop)." + property + " -join ' / '").Trim();
        }
        catch { return ""; }
    }
    public static DeviceInfo Detect()
    {
        var m = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        GlobalMemoryStatusEx(ref m);
        var ac = GetSystemPowerStatus(out var p) ? p.ACLineStatus : (byte)255;
        try
        {
            using var stream = typeof(WindowsServices).Assembly.GetManifestResourceStream("Optimizador.Hardware.ps1")
                ?? throw new IOException("Diagnóstico no disponible.");
            using var reader = new StreamReader(stream);
            var json = Run("powershell.exe", "-NoProfile", "-NonInteractive", "-Command", reader.ReadToEnd());
            var hardware = JsonSerializer.Deserialize<HardwareReport>(json) ?? throw new IOException("Diagnóstico inválido.");
            return new(hardware.Cpu, hardware.Cores, Environment.ProcessorCount, (long)(m.TotalPhysical / 1048576),
                hardware.Gpus, DisplayService.Primary(), ac == 1 ? "Corriente" : ac == 0 ? "Batería" : "No disponible", hardware.Virtualization);
        }
        catch { }
        var cpu = Query("Win32_Processor", "Name");
        var gpu = Query("Win32_VideoController", "Name");
        var coreCounts = Query("Win32_Processor", "NumberOfCores").Split(" / ");
        int cores = coreCounts.Select(s => int.TryParse(s, out var n) ? n : 0).Sum();
        var virtualization = Query("Win32_Processor", "VirtualizationFirmwareEnabled");
        return new(cpu.Length > 0 ? cpu : "No disponible", cores, Environment.ProcessorCount, (long)(m.TotalPhysical / 1048576),
            gpu.Length > 0 ? gpu : "No disponible", DisplayService.Primary(),
            ac == 1 ? "Corriente" : ac == 0 ? "Batería" : "No disponible",
            virtualization.Contains("True", StringComparison.OrdinalIgnoreCase) ? "Activa" :
            virtualization.Contains("False", StringComparison.OrdinalIgnoreCase) ? "No disponible en firmware" : "No disponible");
    }
    private sealed record HardwareReport(string Cpu, int Cores, string Gpus, string Virtualization);
    public static string? FindConfig()
    {
        var candidates = new List<string>();
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                using var key = root.OpenSubKey(@"SOFTWARE\BlueStacks_nxt");
                foreach (var name in new[] { "UserDefinedDir", "DataDir", "InstallDir" })
                    if (key?.GetValue(name) is string dir) candidates.Add(Path.Combine(dir, "bluestacks.conf"));
            }
            catch (Exception) { }
        }
        candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "BlueStacks_nxt", "bluestacks.conf"));
        return candidates.FirstOrDefault(File.Exists);
    }
    public static bool BlueStacksRunning() => new[] { "HD-Player", "HD-Agent", "BstkSVC" }
        .Any(name => Process.GetProcessesByName(name).Length > 0);
    public static void CloseBlueStacks(bool force)
    {
        foreach (var name in new[] { "HD-Player", "HD-Agent" })
            foreach (var process in Process.GetProcessesByName(name))
                using (process)
                {
                    try
                    {
                        if (force) process.Kill();
                        else process.CloseMainWindow();
                        process.WaitForExit(8000);
                    }
                    catch (InvalidOperationException) { }
                }
        Run("powershell.exe", "-NoProfile", "-NonInteractive", "-Command",
            "$ErrorActionPreference='Stop'; Get-CimInstance Win32_Service | Where-Object { $_.PathName -match '(?i)[\\\\/]BstkSVC\\.exe' -and $_.State -eq 'Running' } | ForEach-Object { Stop-Service -Name $_.Name -ErrorAction Stop }");
        if (BlueStacksRunning()) throw new IOException("BlueStacks sigue abierto. Cierre sus ventanas o ejecute la aplicación con permisos suficientes.");
    }
    public static string Run(string executable, params string[] args)
    {
        var info = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in args) info.ArgumentList.Add(arg);
        using var process = Process.Start(info) ?? throw new IOException("No se pudo iniciar " + executable);
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(15000)) { process.Kill(); throw new TimeoutException(executable); }
        var text = output.GetAwaiter().GetResult();
        var err = error.GetAwaiter().GetResult();
        if (process.ExitCode != 0) throw new IOException(err + text);
        return text;
    }
    public static void SetPlayerPriority()
    {
        foreach (var process in Process.GetProcessesByName("HD-Player"))
        {
            using (process)
            {
                try { process.PriorityClass = ProcessPriorityClass.High; }
                catch (Exception) { }
            }
        }
    }
}
