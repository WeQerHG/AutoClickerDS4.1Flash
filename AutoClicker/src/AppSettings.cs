using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace AutoClicker
{
    /// <summary>Persisted, validated user settings (INI-style key=value file).</summary>
    public sealed class AppSettings
    {
        public int Hours = 0;
        public int Minutes = 0;
        public int Seconds = 0;
        public int Milliseconds = 100;
        public int JitterMs = 0;
        public MouseButtonOption Button = MouseButtonOption.Left;
        public ClickKind ClickType = ClickKind.Single;
        public bool Infinite = true;
        public int RepeatCount = 100;
        public TargetOption Target = TargetOption.Cursor;
        public int X;
        public int Y;
        public bool StartDelayEnabled = true;
        public int StartDelaySeconds = 2;
        public bool RestoreCursor = false;
        public bool TopMost = false;

        public AppSettings()
        {
            Rectangle screen = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.Bounds : new Rectangle(0, 0, 1920, 1080);
            X = screen.Left + screen.Width / 2;
            Y = screen.Top + screen.Height / 2;
        }

        public long IntervalMs
        {
            get { return (long)Hours * 3600000L + (long)Minutes * 60000L + (long)Seconds * 1000L + Milliseconds; }
        }

        public static AppSettings Load(string path)
        {
            AppSettings settings = new AppSettings();
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                {
                    return settings;
                }
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (string line in lines)
                {
                    string trimmed = line.Trim();
                    if (trimmed.Length == 0 || trimmed.StartsWith("#") || trimmed.StartsWith(";"))
                    {
                        continue;
                    }
                    int eq = trimmed.IndexOf('=');
                    if (eq <= 0)
                    {
                        continue;
                    }
                    string key = trimmed.Substring(0, eq).Trim();
                    string value = trimmed.Substring(eq + 1).Trim();
                    values[key] = value;
                }

                settings.Hours = ReadInt(values, "hours", settings.Hours, 0, 23);
                settings.Minutes = ReadInt(values, "minutes", settings.Minutes, 0, 59);
                settings.Seconds = ReadInt(values, "seconds", settings.Seconds, 0, 59);
                settings.Milliseconds = ReadInt(values, "milliseconds", settings.Milliseconds, 0, 999);
                settings.JitterMs = ReadInt(values, "jitter_ms", settings.JitterMs, 0, 60000);
                settings.RepeatCount = ReadInt(values, "repeat_count", settings.RepeatCount, 1, 1000000000);
                settings.X = ReadInt(values, "x", settings.X, -100000, 100000);
                settings.Y = ReadInt(values, "y", settings.Y, -100000, 100000);
                settings.StartDelaySeconds = ReadInt(values, "start_delay_seconds", settings.StartDelaySeconds, 0, 60);
                settings.Button = ReadEnum(values, "button", settings.Button);
                settings.ClickType = ReadEnum(values, "click_type", settings.ClickType);
                settings.Target = ReadEnum(values, "target", settings.Target);
                settings.Infinite = ReadBool(values, "infinite", settings.Infinite);
                settings.StartDelayEnabled = ReadBool(values, "start_delay_enabled", settings.StartDelayEnabled);
                settings.RestoreCursor = ReadBool(values, "restore_cursor", settings.RestoreCursor);
                settings.TopMost = ReadBool(values, "topmost", settings.TopMost);
            }
            catch
            {
                // A damaged or unreadable settings file must never prevent the app from starting.
            }
            return settings;
        }

        public void Save(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            string[] lines = new string[]
            {
                "# AutoClicker settings",
                "hours=" + Hours.ToString(CultureInfo.InvariantCulture),
                "minutes=" + Minutes.ToString(CultureInfo.InvariantCulture),
                "seconds=" + Seconds.ToString(CultureInfo.InvariantCulture),
                "milliseconds=" + Milliseconds.ToString(CultureInfo.InvariantCulture),
                "jitter_ms=" + JitterMs.ToString(CultureInfo.InvariantCulture),
                "button=" + Button.ToString(),
                "click_type=" + ClickType.ToString(),
                "infinite=" + (Infinite ? "true" : "false"),
                "repeat_count=" + RepeatCount.ToString(CultureInfo.InvariantCulture),
                "target=" + Target.ToString(),
                "x=" + X.ToString(CultureInfo.InvariantCulture),
                "y=" + Y.ToString(CultureInfo.InvariantCulture),
                "start_delay_enabled=" + (StartDelayEnabled ? "true" : "false"),
                "start_delay_seconds=" + StartDelaySeconds.ToString(CultureInfo.InvariantCulture),
                "restore_cursor=" + (RestoreCursor ? "true" : "false"),
                "topmost=" + (TopMost ? "true" : "false")
            };

            string temp = path + ".tmp";
            File.WriteAllLines(temp, lines, new UTF8Encoding(false));
            if (File.Exists(path))
            {
                File.Copy(temp, path, true);
                File.Delete(temp);
            }
            else
            {
                File.Move(temp, path);
            }
        }

        private static int ReadInt(Dictionary<string, string> values, string key, int fallback, int min, int max)
        {
            string raw;
            if (!values.TryGetValue(key, out raw))
            {
                return fallback;
            }
            int parsed;
            if (!int.TryParse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out parsed))
            {
                return fallback;
            }
            if (parsed < min) return min;
            if (parsed > max) return max;
            return parsed;
        }

        private static bool ReadBool(Dictionary<string, string> values, string key, bool fallback)
        {
            string raw;
            if (!values.TryGetValue(key, out raw))
            {
                return fallback;
            }
            if (string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase) || raw == "1")
            {
                return true;
            }
            if (string.Equals(raw, "false", StringComparison.OrdinalIgnoreCase) || raw == "0")
            {
                return false;
            }
            return fallback;
        }

        private static T ReadEnum<T>(Dictionary<string, string> values, string key, T fallback) where T : struct
        {
            string raw;
            if (!values.TryGetValue(key, out raw))
            {
                return fallback;
            }
            T parsed;
            if (Enum.TryParse<T>(raw, true, out parsed) && Enum.IsDefined(typeof(T), parsed))
            {
                return parsed;
            }
            return fallback;
        }
    }
}
