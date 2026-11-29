using System;
using System.IO;
using System.Text;
using System.Web;
using System.Web.Hosting;
using Newtonsoft.Json;
using VLXD_PRO.Models;

namespace VLXD_PRO.Services
{
    public static class DepositSettingsService
    {
        private static readonly object _fileLock = new object();
        private const string SETTINGS_FILE_NAME = "deposit_settings.json";

        public static string ResolveFilePath()
        {
            string appDataDir = null;

            if (HostingEnvironment.IsHosted)
            {
                appDataDir = HostingEnvironment.MapPath("~/App_Data");
            }
            else if (HttpContext.Current != null && HttpContext.Current.Server != null)
            {
                appDataDir = HttpContext.Current.Server.MapPath("~/App_Data");
            }

            if (string.IsNullOrEmpty(appDataDir))
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
                if (baseDir.EndsWith(@"\bin", StringComparison.OrdinalIgnoreCase) || baseDir.EndsWith("/bin", StringComparison.OrdinalIgnoreCase))
                {
                    var parent = Directory.GetParent(baseDir);
                    if (parent != null)
                    {
                        baseDir = parent.FullName;
                    }
                }

                // Check standard project App_Data
                string candidate = Path.Combine(baseDir, "App_Data");
                if (Directory.Exists(candidate))
                {
                    appDataDir = candidate;
                }
                else
                {
                    // Traverse up to find project App_Data directory when running unit tests or outside IIS
                    string dir = baseDir;
                    while (!string.IsNullOrEmpty(dir))
                    {
                        string check = Path.Combine(dir, "App_Data");
                        if (Directory.Exists(check))
                        {
                            appDataDir = check;
                            break;
                        }

                        string candidateSub = Path.Combine(dir, "VLXD-PRO", "App_Data");
                        if (Directory.Exists(candidateSub))
                        {
                            appDataDir = candidateSub;
                            break;
                        }

                        var p = Directory.GetParent(dir);
                        if (p == null) break;
                        dir = p.FullName;
                    }
                }

                if (string.IsNullOrEmpty(appDataDir))
                {
                    appDataDir = Path.Combine(baseDir, "App_Data");
                }
            }

            if (!Directory.Exists(appDataDir))
            {
                Directory.CreateDirectory(appDataDir);
            }

            return Path.Combine(appDataDir, SETTINGS_FILE_NAME);
        }

        public static DepositSettings GetSettings()
        {
            lock (_fileLock)
            {
                string path = ResolveFilePath();
                if (!File.Exists(path))
                {
                    var defaultSettings = new DepositSettings
                    {
                        IsEnabled = true,
                        MinOrderAmount = 5000000m,
                        DepositPercent = 30,
                        UpdatedDate = DateTime.Now,
                        UpdatedBy = "Hệ thống (Mặc định)"
                    };
                    SaveSettings(defaultSettings);
                    return defaultSettings;
                }

                try
                {
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    var settings = JsonConvert.DeserializeObject<DepositSettings>(json);
                    if (settings == null)
                    {
                        settings = new DepositSettings();
                    }
                    return settings;
                }
                catch
                {
                    var fallback = new DepositSettings();
                    return fallback;
                }
            }
        }

        public static bool SaveSettings(DepositSettings settings, out string errorMessage)
        {
            errorMessage = null;

            if (settings == null)
            {
                errorMessage = "Dữ liệu cấu hình đặt cọc không được để trống.";
                return false;
            }

            if (settings.MinOrderAmount <= 0)
            {
                errorMessage = "Ngưỡng tiền đơn hàng tối thiểu phải lớn hơn 0 và không bắt đầu bằng số 0.";
                return false;
            }

            if (settings.DepositPercent < 1 || settings.DepositPercent > 100)
            {
                errorMessage = "Tỷ lệ đặt cọc (%) phải nằm trong khoảng từ 1% đến 100%.";
                return false;
            }

            lock (_fileLock)
            {
                try
                {
                    string path = ResolveFilePath();
                    settings.UpdatedDate = DateTime.Now;
                    string json = JsonConvert.SerializeObject(settings, Formatting.Indented);
                    File.WriteAllText(path, json, Encoding.UTF8);
                    return true;
                }
                catch (Exception ex)
                {
                    errorMessage = "Lỗi khi lưu file cấu hình: " + ex.Message;
                    return false;
                }
            }
        }

        public static bool SaveSettings(DepositSettings settings)
        {
            return SaveSettings(settings, out _);
        }
    }
}
