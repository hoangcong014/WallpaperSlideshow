using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace WallpaperSlideshow
{
    public class MonitorSetting
    {
        public string MonitorId { get; set; } = "";
        public string FolderPath { get; set; } = "";
        public int IntervalSeconds { get; set; } = 60;
        public bool Shuffle { get; set; } = false;
    }

    public class AppConfig
    {
        public List<MonitorSetting> Monitors { get; set; } = new();

        private static string ConfigPath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "WallpaperSlideshow");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "config.json");
            }
        }

        public static AppConfig Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    var config = JsonSerializer.Deserialize<AppConfig>(json);
                    if (config != null) return config;
                }
            }
            catch
            {
                // Nếu file config lỗi, dùng config rỗng mặc định
            }
            return new AppConfig();
        }

        public void Save()
        {
            string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(ConfigPath, json);
        }

        public MonitorSetting? GetForMonitor(string monitorId)
        {
            return Monitors.Find(m => m.MonitorId == monitorId);
        }

        public void SetForMonitor(MonitorSetting setting)
        {
            int idx = Monitors.FindIndex(m => m.MonitorId == setting.MonitorId);
            if (idx >= 0) Monitors[idx] = setting;
            else Monitors.Add(setting);
        }
    }
}
