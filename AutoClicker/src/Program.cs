using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Автокликер")]
[assembly: AssemblyDescription("Автокликер с гибкими интервалами, фиксированной точкой и глобальными горячими клавишами")]
[assembly: AssemblyCompany("AutoClicker")]
[assembly: AssemblyProduct("Автокликер")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace AutoClicker
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            bool createdNew;
            using (Mutex instanceMutex = new Mutex(true, "Local\\AutoClicker.SingleInstance.7D3B4A41", out createdNew))
            {
                if (!createdNew)
                {
                    BringExistingInstanceForward();
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += OnUiThreadException;
                AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

                string settingsPath = ResolveSettingsPath(args);
                try
                {
                    Application.Run(new MainForm(settingsPath));
                    return 0;
                }
                catch (Exception ex)
                {
                    ReportFatal(ex);
                    return 1;
                }
                finally
                {
                    instanceMutex.ReleaseMutex();
                }
            }
        }

        private static void BringExistingInstanceForward()
        {
            try
            {
                IntPtr existing = Native.FindWindow(null, "Автокликер");
                if (existing != IntPtr.Zero)
                {
                    Native.ShowWindow(existing, 9); // SW_RESTORE
                    Native.SetForegroundWindow(existing);
                }
                else
                {
                    MessageBox.Show(
                        "Автокликер уже запущен. Найдите его окно на панели задач.",
                        "Автокликер",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch
            {
            }
        }

        private static string ResolveSettingsPath(string[] args)
        {
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string arg = args[i];
                    if (arg == null)
                    {
                        continue;
                    }
                    if (arg.StartsWith("--settings=", StringComparison.OrdinalIgnoreCase))
                    {
                        string value = arg.Substring("--settings=".Length).Trim('"');
                        if (value.Length > 0)
                        {
                            return Path.GetFullPath(value);
                        }
                    }
                    if (arg.Equals("--settings", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        string value = args[i + 1].Trim('"');
                        if (value.Length > 0)
                        {
                            return Path.GetFullPath(value);
                        }
                    }
                }
            }
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AutoClicker",
                "settings.ini");
        }

        private static string LogPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "AutoClicker",
                    "error.log");
            }
        }

        private static void WriteErrorLog(Exception ex)
        {
            try
            {
                string path = LogPath;
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                string text = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + ex + Environment.NewLine + Environment.NewLine;
                File.AppendAllText(path, text, new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        private static void ReportFatal(Exception ex)
        {
            WriteErrorLog(ex);
            try
            {
                MessageBox.Show(
                    "Не удалось продолжить работу автокликера.\r\n\r\n" + ex.Message + "\r\n\r\nПодробности записаны в:\r\n" + LogPath,
                    "Автокликер — ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch
            {
            }
        }

        private static void OnUiThreadException(object sender, ThreadExceptionEventArgs e)
        {
            WriteErrorLog(e.Exception);
            try
            {
                MessageBox.Show(
                    "Произошла непредвиденная ошибка:\r\n\r\n" + e.Exception.Message + "\r\n\r\nПодробности записаны в:\r\n" + LogPath,
                    "Автокликер — ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch
            {
            }
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception ex = e.ExceptionObject as Exception;
            if (ex != null)
            {
                WriteErrorLog(ex);
            }
        }
    }
}
