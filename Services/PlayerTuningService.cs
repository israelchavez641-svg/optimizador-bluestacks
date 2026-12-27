using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Optimizador.Services;
public sealed class PlayerTuningService
{
    [StructLayout(LayoutKind.Sequential)]
    private struct ThrottlingState { public uint Version, ControlMask, StateMask; }
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int id);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetProcessInformation(SafeProcessHandle process, int kind, out ThrottlingState state, uint size);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetProcessInformation(SafeProcessHandle process, int kind, ref ThrottlingState state, uint size);
    private record Snapshot(DateTime Start, ProcessPriorityClass Priority, ThrottlingState? Throttling, nint? Affinity);
    private readonly Dictionary<int, Snapshot> snapshots = [];
    public string Apply(bool disableThrottling, int affinityCount)
    {
        var errors = new List<string>();
        foreach (var process in Process.GetProcessesByName("HD-Player"))
        {
            using (process)
            {
                try
                {
                    int id = process.Id;
                    using var handle = OpenProcess(0x0200 | 0x1000, false, id);
                    if (handle.IsInvalid) throw new IOException("Acceso al proceso denegado.");
                    uint size = (uint)Marshal.SizeOf<ThrottlingState>();
                    if (snapshots.TryGetValue(id, out var existing) && existing.Start != process.StartTime)
                        snapshots.Remove(id);
                    if (!snapshots.ContainsKey(id))
                    {
                        ThrottlingState? previous = GetProcessInformation(handle, 4, out var state, size) ? state : null;
                        nint? affinity = null;
                        try { affinity = process.ProcessorAffinity; } catch { }
                        snapshots[id] = new(process.StartTime, process.PriorityClass, previous, affinity);
                    }
                    process.PriorityClass = ProcessPriorityClass.High;
                    if (disableThrottling)
                    {
                        var state = new ThrottlingState { Version = 1, ControlMask = 1, StateMask = 0 };
                        if (!SetProcessInformation(handle, 4, ref state, size)) errors.Add("No se pudo ajustar el ahorro de energía.");
                    }
                    if (affinityCount > 0)
                    {
                        int count = Math.Min(affinityCount, Math.Min(Environment.ProcessorCount, 63));
                        process.ProcessorAffinity = (nint)((1L << count) - 1);
                    }
                }
                catch (Exception ex) { errors.Add(ex.Message); }
            }
        }
        return string.Join(" ", errors.Distinct());
    }
    public void Restore()
    {
        foreach (var (id, snapshot) in snapshots.ToArray())
        {
            try
            {
                using var process = Process.GetProcessById(id);
                if (process.StartTime != snapshot.Start) continue;
                process.PriorityClass = snapshot.Priority;
                if (snapshot.Affinity is { } affinity) try { process.ProcessorAffinity = affinity; } catch { }
                if (snapshot.Throttling is { } state)
                {
                    using var handle = OpenProcess(0x0200 | 0x1000, false, id);
                    if (!handle.IsInvalid) SetProcessInformation(handle, 4, ref state, (uint)Marshal.SizeOf<ThrottlingState>());
                }
            }
            catch { }
        }
        snapshots.Clear();
    }
}
