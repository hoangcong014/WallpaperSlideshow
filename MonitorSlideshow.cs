using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Timers;

namespace WallpaperSlideshow
{
    /// <summary>
    /// Quản lý slideshow cho ĐÚNG 1 màn hình. Mỗi instance có timer
    /// và danh sách ảnh riêng, hoàn toàn độc lập với các màn hình khác.
    /// </summary>
    public class MonitorSlideshow : IDisposable
    {
        private static readonly string[] AllowedExt = { ".jpg", ".jpeg", ".png", ".bmp" };

        private readonly IDesktopWallpaper _api;
        private readonly string _monitorId;
        private System.Timers.Timer? _timer;
        private List<string> _images = new();
        private int _index = 0;
        private readonly Random _rng = new();

        public string MonitorId => _monitorId;
        public MonitorSetting Setting { get; private set; }

        public MonitorSlideshow(IDesktopWallpaper api, string monitorId, MonitorSetting setting)
        {
            _api = api;
            _monitorId = monitorId;
            Setting = setting;
            Apply(setting);
        }

        /// <summary>Cập nhật cấu hình (folder/giờ) và khởi động lại slideshow.</summary>
        public void Apply(MonitorSetting setting)
        {
            Setting = setting;
            _timer?.Stop();
            _timer?.Dispose();
            _timer = null;

            if (string.IsNullOrWhiteSpace(setting.FolderPath) || !Directory.Exists(setting.FolderPath))
                return;

            _images = Directory.GetFiles(setting.FolderPath)
                .Where(f => AllowedExt.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .ToList();

            if (setting.Shuffle)
                _images = _images.OrderBy(_ => _rng.Next()).ToList();

            if (_images.Count == 0)
                return;

            _index = 0;
            ShowCurrent();

            int intervalMs = Math.Max(5, setting.IntervalSeconds) * 1000;
            _timer = new System.Timers.Timer(intervalMs);
            _timer.Elapsed += (s, e) => Next();
            _timer.AutoReset = true;
            _timer.Start();
        }

        private void Next()
        {
            if (_images.Count == 0) return;
            _index = (_index + 1) % _images.Count;
            ShowCurrent();
        }

        private void ShowCurrent()
        {
            try
            {
                _api.SetWallpaper(_monitorId, _images[_index]);
            }
            catch
            {
                // Bỏ qua lỗi set ảnh đơn lẻ (ví dụ file bị xóa/hỏng) để slideshow không bị dừng hẳn
            }
        }

        public void Dispose()
        {
            _timer?.Stop();
            _timer?.Dispose();
        }
    }
}
