using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace WallpaperSlideshow
{
    public class SettingsForm : Form
    {
        private readonly List<(string MonitorId, TextBox FolderBox, NumericUpDown IntervalBox, CheckBox ShuffleBox)> _rows = new();
        private readonly AppConfig _config;

        public SettingsForm(string[] monitorIds, AppConfig config)
        {
            _config = config;
            Text = "Cài đặt Slideshow Hình nền";
            Width = 560;
            Height = 120 + monitorIds.Length * 90;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            int y = 15;
            for (int i = 0; i < monitorIds.Length; i++)
            {
                string monitorId = monitorIds[i];
                var existing = config.GetForMonitor(monitorId);

                var group = new GroupBox
                {
                    Text = $"Màn hình {i + 1}",
                    Left = 15,
                    Top = y,
                    Width = 520,
                    Height = 80
                };

                var folderLabel = new Label { Text = "Folder ảnh:", Left = 10, Top = 25, Width = 70 };
                var folderBox = new TextBox { Left = 85, Top = 22, Width = 320, Text = existing?.FolderPath ?? "" };
                var browseBtn = new Button { Text = "Chọn...", Left = 415, Top = 21, Width = 80 };
                browseBtn.Click += (s, e) =>
                {
                    using var dlg = new FolderBrowserDialog();
                    if (dlg.ShowDialog() == DialogResult.OK)
                        folderBox.Text = dlg.SelectedPath;
                };

                var intervalLabel = new Label { Text = "Đổi ảnh mỗi (giây):", Left = 10, Top = 55, Width = 120 };
                var intervalBox = new NumericUpDown
                {
                    Left = 135,
                    Top = 52,
                    Width = 70,
                    Minimum = 5,
                    Maximum = 86400,
                    Value = existing?.IntervalSeconds ?? 60
                };

                var shuffleBox = new CheckBox
                {
                    Text = "Xáo trộn ảnh",
                    Left = 220,
                    Top = 54,
                    Width = 120,
                    Checked = existing?.Shuffle ?? false
                };

                group.Controls.Add(folderLabel);
                group.Controls.Add(folderBox);
                group.Controls.Add(browseBtn);
                group.Controls.Add(intervalLabel);
                group.Controls.Add(intervalBox);
                group.Controls.Add(shuffleBox);
                Controls.Add(group);

                _rows.Add((monitorId, folderBox, intervalBox, shuffleBox));
                y += 90;
            }

            var saveBtn = new Button { Text = "Lưu", Left = 350, Top = y + 5, Width = 90, DialogResult = DialogResult.OK };
            var cancelBtn = new Button { Text = "Hủy", Left = 445, Top = y + 5, Width = 90, DialogResult = DialogResult.Cancel };
            saveBtn.Click += (s, e) => SaveAndClose();
            Controls.Add(saveBtn);
            Controls.Add(cancelBtn);

            Height = y + 80;
        }

        private void SaveAndClose()
        {
            foreach (var row in _rows)
            {
                _config.SetForMonitor(new MonitorSetting
                {
                    MonitorId = row.MonitorId,
                    FolderPath = row.FolderBox.Text.Trim(),
                    IntervalSeconds = (int)row.IntervalBox.Value,
                    Shuffle = row.ShuffleBox.Checked
                });
            }
            _config.Save();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
