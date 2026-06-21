using System;
using System.Runtime.InteropServices;

namespace WallpaperSlideshow
{
    // CLSID_DesktopWallpaper - class COM thật của Windows Shell
    [ComImport]
    [Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD")]
    internal class DesktopWallpaperClass
    {
    }

    public enum DesktopWallpaperPosition
    {
        Center = 0,
        Tile = 1,
        Stretch = 2,
        Fit = 3,
        Fill = 4,
        Span = 5
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    // IID_IDesktopWallpaper
    // QUAN TRỌNG: thứ tự method dưới đây phải khớp đúng vtable COM gốc.
    // Chỉ khai báo các method cần dùng (9 method đầu), KHÔNG được đảo thứ tự
    // hoặc bỏ sót method ở giữa, nếu không sẽ gọi sai hàm / crash.
    [ComImport]
    [Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IDesktopWallpaper
    {
        void SetWallpaper(
            [MarshalAs(UnmanagedType.LPWStr)] string? monitorID,
            [MarshalAs(UnmanagedType.LPWStr)] string wallpaper);

        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? monitorID);

        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetMonitorDevicePathAt(uint monitorIndex);

        uint GetMonitorDevicePathCount();

        RECT GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitorID);

        void SetBackgroundColor(uint color);

        uint GetBackgroundColor();

        void SetPosition(DesktopWallpaperPosition position);

        DesktopWallpaperPosition GetPosition();
    }

    /// <summary>
    /// Wrapper tiện dụng để gọi COM interface trên.
    /// </summary>
    public static class DesktopWallpaperApi
    {
        public static IDesktopWallpaper Create()
        {
            return (IDesktopWallpaper)new DesktopWallpaperClass();
        }

        public static string[] GetMonitorIds(IDesktopWallpaper api)
        {
            uint count = api.GetMonitorDevicePathCount();
            var ids = new string[count];
            for (uint i = 0; i < count; i++)
            {
                ids[i] = api.GetMonitorDevicePathAt(i);
            }
            return ids;
        }
    }
}
