using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Text.Json.Serialization;

namespace testdemo
{
    public static class DataService
    {

        private static readonly string SettingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "testdemo", "settings.json");

        public static AppSettings LoadSettings()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    var json = File.ReadAllText(SettingsPath);
                    var settings = JsonSerializer.Deserialize<AppSettings>(json);

                    Console.WriteLine($"加载设置 - 学生数量: {settings?.StudentList?.Count ?? 0}");

                    // 确保不为null
                    if (settings != null)
                    {
                        settings.StudentList ??= new Dictionary<int, StudentInfo>();
                        return settings;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"加载设置失败: {ex.Message}");
            }

            return new AppSettings();
        }

        public static void SaveSettings(AppSettings settings)
        {
            try
            {
                // 确保数据有效
                settings.StudentList ??= new Dictionary<int, StudentInfo>();

                // 确保 WindowPosition 有效
                if (settings.SecondWindowPosition == null)
                {
                    settings.SecondWindowPosition = new WindowPosition();
                }

                Console.WriteLine($"保存设置 - 学生数量: {settings.StudentList.Count}");

                var directory = Path.GetDirectoryName(SettingsPath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                    NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals // 添加这行
                };

                var json = JsonSerializer.Serialize(settings, options);
                File.WriteAllText(SettingsPath, json);

                Console.WriteLine("设置保存成功");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"保存设置失败: {ex.Message}");
                MessageBox.Show($"保存设置失败: {ex.Message}");
            }
        }
        public static void ClearDrawHistory()
        {
            try
            {
                string historyPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "testdemo", "draw_history.json");

                if (File.Exists(historyPath))
                {
                    File.Delete(historyPath);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"清除历史记录失败: {ex.Message}");
            }
        }
    }
}