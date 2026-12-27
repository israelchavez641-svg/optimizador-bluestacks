using System.Runtime.InteropServices;
namespace Optimizador.Services;
public static class DisplayService
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DeviceMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        public ushort SpecVersion, DriverVersion, Size, DriverExtra;
        public uint Fields;
        public int PositionX, PositionY;
        public uint Orientation, FixedOutput;
        public short Color, Duplex, YResolution, TTOption, Collate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string FormName;
        public ushort LogPixels;
        public uint BitsPerPel, Width, Height, DisplayFlags, Frequency, IcmMethod, IcmIntent,
            MediaType, DitherType, Reserved1, Reserved2, PanningWidth, PanningHeight;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettings(string? device, int mode, ref DeviceMode settings);
    public static string Primary()
    {
        var mode = PrimaryMode();
        return mode is { } m ? $"{m.Width} × {m.Height} · {(m.Frequency > 1 ? m.Frequency.ToString() : "—")} Hz" : "No disponible";
    }
    public static (uint Width, uint Height, uint Frequency)? PrimaryMode()
    {
        var mode = new DeviceMode { Size = (ushort)Marshal.SizeOf<DeviceMode>(), DeviceName = "", FormName = "" };
        return EnumDisplaySettings(null, -1, ref mode)
            ? (mode.Width, mode.Height, mode.Frequency) : null;
    }
}
