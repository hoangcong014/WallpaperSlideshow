using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace WallpaperSlideshow
{
    public class TrayContext : ApplicationContext
    {
        private readonly NotifyIcon _trayIcon;
        private readonly IDesktopWallpaper _api;
        private string[] _monitorIds;
        private AppConfig _config;
        private readonly Dictionary<string, MonitorSlideshow> _slideshows = new();

        public TrayContext()
        {
            _api = DesktopWallpaperApi.Create();
            _monitorIds = DesktopWallpaperApi.GetMonitorIds(_api);
            _config = AppConfig.Load();

            var menu = new ContextMenuStrip();
            menu.Items.Add("Cài đặt...", null, (s, e) => OpenSettings());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Thoát", null, (s, e) => ExitApp());

            _trayIcon = new NotifyIcon
            {
                Icon = LoadAppIcon(),
                Text = "Wallpaper Slideshow",
                ContextMenuStrip = menu,
                Visible = true
            };
            _trayIcon.DoubleClick += (s, e) => OpenSettings();

            // Theo dõi khi người dùng cắm/rút màn hình hoặc đổi độ phân giải
            SystemEvents.DisplaySettingsChanged += (s, e) => RefreshMonitorsAndApply();

            ApplyAllSlideshows();
        }

        private static Icon LoadAppIcon()
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                // Tên resource = {AssemblyName}.{tên file đã EmbeddedResource}
                string resourceName = asm.GetManifestResourceNames()
                    .FirstOrDefault(n => n.EndsWith("app.ico", StringComparison.OrdinalIgnoreCase));

                if (resourceName != null)
                {
                    using var stream = asm.GetManifestResourceStream(resourceName);
                    if (stream != null)
                        return new Icon(stream);
                }
            }
            catch
            {
                // rơi xuống fallback bên dưới
            }
            return SystemIcons.Application;
        }

        private void OpenSettings()
        {
            // Refresh danh sách monitor trước khi mở (phòng trường hợp vừa cắm thêm màn)
            _monitorIds = DesktopWallpaperApi.GetMonitorIds(_api);

            using var form = new SettingsForm(_monitorIds, _config);
            if (form.ShowDialog() == DialogResult.OK)
            {
                _config = AppConfig.Load();
                ApplyAllSlideshows();
            }
        }

        private void RefreshMonitorsAndApply()
        {
            _monitorIds = DesktopWallpaperApi.GetMonitorIds(_api);
            ApplyAllSlideshows();
        }

        private void ApplyAllSlideshows()
        {
            // Dừng slideshow của các màn hình không còn tồn tại
            var toRemove = _slideshows.Keys.Where(id => !_monitorIds.Contains(id)).ToList();
            foreach (var id in toRemove)
            {
                _slideshows[id].Dispose();
                _slideshows.Remove(id);
            }

            foreach (var monitorId in _monitorIds)
            {
                var setting = _config.GetForMonitor(monitorId);
                if (setting == null) continue; // Chưa cấu hình cho màn này thì bỏ qua

                if (_slideshows.TryGetValue(monitorId, out var existing))
                {
                    existing.Apply(setting);
                }
                else
                {
                    _slideshows[monitorId] = new MonitorSlideshow(_api, monitorId, setting);
                }
            }
        }

        private void ExitApp()
        {
            foreach (var s in _slideshows.Values) s.Dispose();
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            Application.Exit();
        }
    }
}
