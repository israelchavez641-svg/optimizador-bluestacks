using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
namespace Optimizador.Services;
public static class WorkingSetService
{
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int id);
    [DllImport("psapi.dll", SetLastError = true)]
    private static extern bool EmptyWorkingSet(SafeProcessHandle process);
    public static string TrimSecondary()
    {
        int count = 0;
        foreach (var name in new[] { "HD-Agent", "HD-LogRotator" })
            foreach (var process in Process.GetProcessesByName(name))
                using (process)
                {
                    using var handle = OpenProcess(0x0100 | 0x0400, false, process.Id);
                    if (!handle.IsInvalid && EmptyWorkingSet(handle)) count++;
                }
        return $"Memoria de trabajo liberada en {count} procesos secundarios.";
    }
}
