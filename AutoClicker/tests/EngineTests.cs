using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace AutoClicker.Tests
{
    internal static class EngineTests
    {
        private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");
        private static readonly List<string> Lines = new List<string>();
        private static int _passed;
        private static int _failed;
        private static int _skipped;
        private static EngineTestsState _state;

        private sealed class EngineTestsState
        {
            public ClickEngine Engine = new ClickEngine();
            public ClickTargetForm Target;
            public string ResultsDir;
        }

        [STAThread]
        private static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string resultsDir = Path.Combine(baseDir, "results");
            Directory.CreateDirectory(resultsDir);
            string logPath = Path.Combine(resultsDir, "engine-tests.log");
            Lines.Clear();
            Lines.Add("AutoClicker — automated engine test suite");
            Lines.Add("Started: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            Lines.Add("Machine: " + Environment.MachineName + " / " + Environment.OSVersion.VersionString);
            Lines.Add("Runtime: " + Environment.Version + " (" + (IntPtr.Size == 8 ? "x64" : "x86") + "), .NET Framework");
            Lines.Add("Virtual screen: " + Native.GetVirtualScreenBounds());
            Lines.Add("Screens: " + Screen.AllScreens.Length + ", double-click time: " + SystemInformation.DoubleClickTime + " ms");
            Lines.Add("");

            ClickTargetForm target = new ClickTargetForm(false, null);
            Exception uiException = null;
            Thread uiThread = new Thread(delegate()
            {
                try
                {
                    Application.EnableVisualStyles();
                    Application.Run(target);
                }
                catch (Exception ex)
                {
                    uiException = ex;
                }
            });
            uiThread.SetApartmentState(ApartmentState.STA);
            uiThread.IsBackground = true;
            uiThread.Name = "ClickTargetUI";
            uiThread.Start();

            try
            {
                if (!target.ReadyEvent.Wait(6000))
                {
                    Console.WriteLine("Target window failed to appear.");
                    return 2;
                }
                _state = new EngineTestsState();
                _state.Target = target;
                _state.ResultsDir = resultsDir;
                RunAll();
            }
            catch (Exception ex)
            {
                _failed++;
                Write("UNEXPECTED TEST HARNESS ERROR: " + ex);
            }
            finally
            {
                try
                {
                    if (target.IsHandleCreated)
                    {
                        target.Invoke((Action)delegate { target.Close(); });
                        uiThread.Join(2000);
                    }
                }
                catch
                {
                }
                string summary = string.Format(
                    "Summary: {0} passed, {1} failed, {2} skipped. Finished: {3}",
                    _passed,
                    _failed,
                    _skipped,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                Lines.Add("");
                Lines.Add(summary);
                try
                {
                    File.WriteAllLines(logPath, Lines.ToArray(), new UTF8Encoding(false));
                }
                catch
                {
                }
                Console.WriteLine();
                Console.WriteLine(summary);
                Console.WriteLine("Log: " + logPath);
            }
            return _failed == 0 ? 0 : 1;
        }

        private static void Write(string text)
        {
            Lines.Add(text);
            Console.WriteLine(text);
        }

        private static void Section(string title)
        {
            Write("");
            Write("=== " + title + " ===");
        }

        private static void Pass(string name, string details)
        {
            _passed++;
            Write("[PASS] " + name + (details.Length > 0 ? " — " + details : ""));
        }

        private static void Fail(string name, string details)
        {
            _failed++;
            Write("[FAIL] " + name + (details.Length > 0 ? " — " + details : ""));
        }

        private static void Skip(string name, string reason)
        {
            _skipped++;
            Write("[SKIP] " + name + " — " + reason);
        }

        private static void Check(string name, bool condition, string details)
        {
            if (condition)
            {
                Pass(name, details);
            }
            else
            {
                Fail(name, details);
            }
        }

        private static void Wait(int ms)
        {
            Thread.Sleep(ms);
        }

        private static bool WaitUntil(Func<bool> condition, int timeoutMs)
        {
            Stopwatch sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                if (condition())
                {
                    return true;
                }
                Thread.Sleep(3);
            }
            return condition();
        }

        private static void WaitDoubleClickWindow()
        {
            Wait(SystemInformation.DoubleClickTime + 160);
        }

        private static ClickSettings BaseSettings()
        {
            ClickSettings s = new ClickSettings();
            s.IntervalMs = 100;
            s.JitterMs = 0;
            s.Button = MouseButtonOption.Left;
            s.ClickType = ClickKind.Single;
            s.Infinite = true;
            s.RepeatActions = 1;
            s.Target = TargetOption.Cursor;
            s.StartDelayMs = 0;
            s.RestoreCursor = false;
            s.DoubleClickGapMs = 40;
            return s;
        }

        private static ClickTargetForm Target
        {
            get { return _state.Target; }
        }

        private static ClickEngine Engine
        {
            get { return _state.Engine; }
        }

        private static Point TargetCenter()
        {
            Point p = Point.Empty;
            Target.Invoke((Action)delegate
            {
                p = new Point(Target.Left + Target.Width / 2, Target.Top + Target.Height / 2);
            });
            return p;
        }

        private static ClickTargetForm TargetForm
        {
            get { return _state.Target; }
        }

        private static void MoveCursor(int x, int y)
        {
            Native.SetCursorPos(x, y);
            Wait(25);
        }

        private static void WaitTargetTotal(int expected, int timeoutMs)
        {
            WaitUntil(delegate { return Target.Snapshot().Total >= expected; }, timeoutMs);
        }

        private static double Average(int[] values)
        {
            if (values.Length == 0)
            {
                return 0;
            }
            double sum = 0;
            for (int i = 0; i < values.Length; i++)
            {
                sum += values[i];
            }
            return sum / values.Length;
        }

        private static int[] Deltas(int[] ticks)
        {
            if (ticks.Length < 2)
            {
                return new int[0];
            }
            int[] d = new int[ticks.Length - 1];
            for (int i = 1; i < ticks.Length; i++)
            {
                d[i - 1] = ticks[i] - ticks[i - 1];
            }
            return d;
        }

        private static string Join(int[] values)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < values.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(", ");
                }
                sb.Append(values[i]);
            }
            return sb.ToString();
        }

        private static void RunAll()
        {
            TestEnvironmentAndStructs();
            TestSettingsRoundtrip();
            TestButtonsAndDoubleClick();
            TestIntervalAccuracy();
            TestJitter();
            TestHighSpeed();
            TestFixedPointAndCursorRestore();
            TestStartDelay();
            TestPauseResume();
            TestEmergencyStop();
            TestStateGuardsAndRestart();
            TestMultiMonitor();
        }

        private static void TestEnvironmentAndStructs()
        {
            Section("1. Среда и структура SendInput");
            int size = System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.INPUT));
            int expected = IntPtr.Size == 8 ? 40 : 28;
            Check("Размер структуры INPUT соответствует Win32", size == expected, "size=" + size + ", ожидается " + expected + " для " + (IntPtr.Size == 8 ? "x64" : "x86"));

            Rectangle screen = Native.GetVirtualScreenBounds();
            Point center = TargetCenter();
            Check("Тестовая мишень находится на рабочем столе", screen.Contains(center), "мишень=" + new Rectangle(Target.Bounds.Location, Target.Size) + ", экран=" + screen + ", центр=" + center);
            Check("Целевая точка в пределах экрана", screen.Contains(center), "точка " + center);
            Native.POINT cur;
            bool cursorOk = Native.GetCursorPos(out cur);
            Check("GetCursorPos работает", cursorOk, cursorOk ? "курсор=" + cur.X + "," + cur.Y : "ошибка");
        }

        private static void TestSettingsRoundtrip()
        {
            Section("2. Сохранение и загрузка настроек");
            string path = Path.Combine(_state.ResultsDir, "settings-roundtrip.ini");
            try
            {
                if (File.Exists(path)) File.Delete(path);
                AppSettings a = new AppSettings();
                a.Hours = 2;
                a.Minutes = 3;
                a.Seconds = 4;
                a.Milliseconds = 567;
                a.JitterMs = 19;
                a.Button = MouseButtonOption.Right;
                a.ClickType = ClickKind.Double;
                a.Infinite = false;
                a.RepeatCount = 42;
                a.Target = TargetOption.Fixed;
                a.X = -12345;
                a.Y = 6789;
                a.StartDelayEnabled = false;
                a.StartDelaySeconds = 7;
                a.RestoreCursor = true;
                a.TopMost = true;
                a.Save(path);
                AppSettings b = AppSettings.Load(path);
                bool ok = a.Hours == b.Hours && a.Minutes == b.Minutes && a.Seconds == b.Seconds && a.Milliseconds == b.Milliseconds
                    && a.JitterMs == b.JitterMs && a.Button == b.Button && a.ClickType == b.ClickType && a.Infinite == b.Infinite
                    && a.RepeatCount == b.RepeatCount && a.Target == b.Target && a.X == b.X && a.Y == b.Y
                    && a.StartDelayEnabled == b.StartDelayEnabled && a.StartDelaySeconds == b.StartDelaySeconds
                    && a.RestoreCursor == b.RestoreCursor && a.TopMost == b.TopMost;
                Check("Все параметры сохраняются и читаются обратно", ok, "файл " + path);
                Check("Интервал корректно пересчитывается в миллисекунды", b.IntervalMs == 2L * 3600000 + 3L * 60000 + 4L * 1000 + 567, "IntervalMs=" + b.IntervalMs);

                File.WriteAllText(path, "not-an-ini\nhours=999\nminutes=-5\nbutton=Bogus\ninfinite=maybe\nrepeat_count=0\n", new UTF8Encoding(false));
                AppSettings c = AppSettings.Load(path);
                Check("Повреждённый файл настроек не роняет загрузку", c.Hours == 23 && c.Minutes == 0 && c.Button == MouseButtonOption.Left && c.Infinite && c.RepeatCount == 1, "hours=" + c.Hours + ", minutes=" + c.Minutes + ", button=" + c.Button + ", infinite=" + c.Infinite + ", repeat=" + c.RepeatCount);

                string missing = Path.Combine(_state.ResultsDir, "does-not-exist.ini");
                if (File.Exists(missing)) File.Delete(missing);
                AppSettings d = AppSettings.Load(missing);
                Check("При отсутствии файла используются безопасные значения по умолчанию", d.Milliseconds == 100 && d.Infinite && d.Button == MouseButtonOption.Left && d.Target == TargetOption.Cursor, "interval=" + d.IntervalMs + " мс, infinite=" + d.Infinite);
            }
            catch (Exception ex)
            {
                Fail("Сохранение и загрузка настроек", ex.ToString());
            }
        }

        private static void TestButtonsAndDoubleClick()
        {
            Section("3. Кнопки мыши и одиночный/двойной клик");
            int slow = Math.Max(640, SystemInformation.DoubleClickTime + 120);
            Point pt = TargetCenter();
            string[] names = new string[] { "Левая", "Правая", "Средняя" };
            MouseButtonOption[] buttons = new MouseButtonOption[] { MouseButtonOption.Left, MouseButtonOption.Right, MouseButtonOption.Middle };

            for (int i = 0; i < 3; i++)
            {
                WaitDoubleClickWindow();
                Target.ResetStats();
                ClickSettings s = BaseSettings();
                s.Button = buttons[i];
                s.Target = TargetOption.Fixed;
                s.X = pt.X;
                s.Y = pt.Y;
                s.IntervalMs = slow;
                s.Infinite = false;
                s.RepeatActions = 2;
                Stopwatch sw = Stopwatch.StartNew();
                bool started = Engine.Start(s);
                bool idle = Engine.WaitForIdle(4000);
                WaitTargetTotal(2, 800);
                ClickSnapshot snap = Engine.Snapshot();
                TargetSnapshot t = Target.Snapshot();
                int down = i == 0 ? t.DownLeft : (i == 1 ? t.DownRight : t.DownMiddle);
                int dbl = i == 0 ? t.DblLeft : (i == 1 ? t.DblRight : t.DblMiddle);
                bool ok = started && idle && snap.Outcome == "completed" && snap.ActionsDone == 2 && snap.ClicksDone == 2 && down == 2 && dbl == 0 && t.Total == 2;
                Check("Одиночные клики: " + names[i] + " кнопка", ok, "down=" + down + ", dbl=" + dbl + ", total=" + t.Total + ", actions=" + snap.ActionsDone + ", time=" + sw.ElapsedMilliseconds + " мс, outcome=" + snap.Outcome);
            }

            // Double-click: one action must be a real OS-recognized double click.
            WaitDoubleClickWindow();
            Target.ResetStats();
            ClickSettings dl = BaseSettings();
            dl.Button = MouseButtonOption.Left;
            dl.ClickType = ClickKind.Double;
            dl.Target = TargetOption.Fixed;
            dl.X = pt.X;
            dl.Y = pt.Y;
            dl.IntervalMs = slow;
            dl.Infinite = false;
            dl.RepeatActions = 2;
            Engine.Start(dl);
            bool dlIdle = Engine.WaitForIdle(5000);
            WaitTargetTotal(4, 800);
            ClickSnapshot dlSnap = Engine.Snapshot();
            TargetSnapshot dt = Target.Snapshot();
            int[] dTicks = Target.Snapshot().PressTicks;
            Check(
                "Двойной клик левой кнопкой распознаётся системой",
                dlIdle && dlSnap.Outcome == "completed" && dlSnap.ActionsDone == 2 && dlSnap.ClicksDone == 4 && dt.DownLeft == 2 && dt.DblLeft == 2 && dt.Total == 4,
                "down=" + dt.DownLeft + ", dbl=" + dt.DblLeft + ", total=" + dt.Total + ", clicks=" + dlSnap.ClicksDone + ", outcome=" + dlSnap.Outcome);
            int[] deltas = Deltas(dTicks);
            string doubleGaps = "";
            for (int i = 0; i < deltas.Length; i++)
            {
                if (i > 0) doubleGaps += ", ";
                doubleGaps += deltas[i];
            }
            Check("Пауза внутри двойного клика ≈ 40 мс", deltas.Length == 3 && deltas[0] >= 20 && deltas[0] <= 120, "интервалы между нажатиями: [" + doubleGaps + "]");

            WaitDoubleClickWindow();
            Target.ResetStats();
            ClickSettings dr = BaseSettings();
            dr.Button = MouseButtonOption.Right;
            dr.ClickType = ClickKind.Double;
            dr.Target = TargetOption.Fixed;
            dr.X = pt.X;
            dr.Y = pt.Y;
            dr.IntervalMs = 100;
            dr.Infinite = false;
            dr.RepeatActions = 1;
            Engine.Start(dr);
            Engine.WaitForIdle(3000);
            WaitTargetTotal(2, 500);
            TargetSnapshot rt = Target.Snapshot();
            Check("Двойной клик правой кнопкой", rt.DownRight == 1 && rt.DblRight == 1 && rt.Total == 2, "down=" + rt.DownRight + ", dbl=" + rt.DblRight + ", total=" + rt.Total);

            WaitDoubleClickWindow();
            Target.ResetStats();
            ClickSettings dm = BaseSettings();
            dm.Button = MouseButtonOption.Middle;
            dm.ClickType = ClickKind.Double;
            dm.Target = TargetOption.Fixed;
            dm.X = pt.X;
            dm.Y = pt.Y;
            dm.IntervalMs = 100;
            dm.Infinite = false;
            dm.RepeatActions = 1;
            Engine.Start(dm);
            Engine.WaitForIdle(3000);
            WaitTargetTotal(2, 500);
            TargetSnapshot mt = Target.Snapshot();
            Check("Двойной клик средней кнопкой", mt.DownMiddle == 1 && mt.DblMiddle == 1 && mt.Total == 2, "down=" + mt.DownMiddle + ", dbl=" + mt.DblMiddle + ", total=" + mt.Total);
        }

        private static void TestIntervalAccuracy()
        {
            Section("4. Точность интервала (одиночные клики, 100 мс)");
            Point pt = TargetCenter();
            MoveCursor(pt.X, pt.Y);
            WaitDoubleClickWindow();
            Target.ResetStats();
            ClickSettings s = BaseSettings();
            s.Target = TargetOption.Cursor;
            s.IntervalMs = 100;
            s.Infinite = false;
            s.RepeatActions = 12;
            Stopwatch sw = Stopwatch.StartNew();
            Engine.Start(s);
            bool idle = Engine.WaitForIdle(5000);
            WaitTargetTotal(12, 1000);
            long wall = sw.ElapsedMilliseconds;
            ClickSnapshot snap = Engine.Snapshot();
            TargetSnapshot t = Target.Snapshot();
            int[] ticks = t.PressTicks;
            int[] deltas = Deltas(ticks);
            double avg = Average(deltas);
            int min = int.MaxValue;
            int max = 0;
            for (int i = 0; i < deltas.Length; i++)
            {
                if (deltas[i] < min) min = deltas[i];
                if (deltas[i] > max) max = deltas[i];
            }
            Check("Выполнено ровно 12 кликов за 12 повторов", idle && snap.Outcome == "completed" && snap.ActionsDone == 12 && snap.ClicksDone == 12 && t.Total == 12, "actions=" + snap.ActionsDone + ", clicks=" + snap.ClicksDone + ", target=" + t.Total + ", outcome=" + snap.Outcome);
            Check("Средний период около 100 мс", Math.Abs(avg - 101.0) <= 6.0, "avg=" + avg.ToString("0.00", Ru) + " мс, min=" + min + ", max=" + max + ", wall=" + wall + " мс, deltas=[" + Join(deltas) + "]");
            Check("Разброс периода без джиттера небольшой", min >= 92 && max <= 118, "min=" + min + " мс, max=" + max + " мс");
            Check("Таймер сессии примерно равен активному времени", snap.ElapsedMs >= 1000 && snap.ElapsedMs <= wall + 50, "elapsed=" + snap.ElapsedMs + " мс, wall=" + wall + " мс");
        }

        private static void TestJitter()
        {
            Section("5. Случайный разброс интервала");
            Point pt = TargetCenter();
            MoveCursor(pt.X, pt.Y);
            WaitDoubleClickWindow();
            Target.ResetStats();
            ClickSettings s = BaseSettings();
            s.Target = TargetOption.Cursor;
            s.IntervalMs = 100;
            s.JitterMs = 30;
            s.Infinite = false;
            s.RepeatActions = 30;
            Stopwatch sw = Stopwatch.StartNew();
            Engine.Start(s);
            bool idle = Engine.WaitForIdle(8000);
            WaitTargetTotal(30, 1000);
            ClickSnapshot snap = Engine.Snapshot();
            int[] deltas = Deltas(Target.Snapshot().PressTicks);
            double avg = Average(deltas);
            int min = int.MaxValue;
            int max = 0;
            for (int i = 0; i < deltas.Length; i++)
            {
                if (deltas[i] < min) min = deltas[i];
                if (deltas[i] > max) max = deltas[i];
            }
            Check("Разброс: 30 кликов выполнены", idle && snap.Outcome == "completed" && snap.ActionsDone == 30 && snap.ClicksDone == 30, "actions=" + snap.ActionsDone + ", wall=" + sw.ElapsedMilliseconds + " мс");
            Check("Все интервалы в пределах 100±30 мс (+время отправки)", deltas.Length == 29 && min >= 58 && max <= 155, "min=" + min + " мс, max=" + max + " мс, avg=" + avg.ToString("0.00", Ru) + " мс");
            Check("Есть заметный случайный разброс", (max - min) >= 20, "размах=" + (max - min) + " мс, min=" + min + ", max=" + max);
            Check("Средний интервал остаётся около 100 мс", avg >= 88 && avg <= 118, "avg=" + avg.ToString("0.00", Ru) + " мс");
        }

        private static void TestHighSpeed()
        {
            Section("6. Высокая скорость и минимальный интервал");
            Point pt = TargetCenter();
            MoveCursor(pt.X, pt.Y);
            WaitDoubleClickWindow();
            Target.ResetStats();
            ClickSettings s = BaseSettings();
            s.Target = TargetOption.Cursor;
            s.IntervalMs = 5;
            s.Infinite = false;
            s.RepeatActions = 80;
            Stopwatch sw = Stopwatch.StartNew();
            Engine.Start(s);
            bool idle = Engine.WaitForIdle(6000);
            WaitTargetTotal(80, 2000);
            long wall = sw.ElapsedMilliseconds;
            ClickSnapshot snap = Engine.Snapshot();
            int[] deltas = Deltas(Target.Snapshot().PressTicks);
            double avg = Average(deltas);
            Check("Интервал 5 мс: все 80 кликов доставлены", idle && snap.Outcome == "completed" && snap.ActionsDone == 80 && snap.ClicksDone == 80 && Target.Snapshot().Total == 80, "target=" + Target.Snapshot().Total + ", wall=" + wall + " мс, elapsed=" + snap.ElapsedMs + " мс, outcome=" + snap.Outcome);
            Check("Высокая скорость: средний период 5–20 мс", avg >= 4 && avg <= 20, "avg=" + avg.ToString("0.00", Ru) + " мс, min=" + (deltas.Length > 0 ? MinOf(deltas) : 0) + ", max=" + (deltas.Length > 0 ? MaxOf(deltas) : 0) + ", wall=" + wall + " мс");
            Check("Время выполнения соответствует высокой скорости", wall < 4000, "wall=" + wall + " мс");

            // Minimum allowed interval: must run, finish and deliver all clicks.
            WaitDoubleClickWindow();
            Target.ResetStats();
            ClickSettings fast = BaseSettings();
            fast.Target = TargetOption.Cursor;
            fast.IntervalMs = 1;
            fast.Infinite = false;
            fast.RepeatActions = 25;
            Stopwatch sw2 = Stopwatch.StartNew();
            Engine.Start(fast);
            bool idle2 = Engine.WaitForIdle(4000);
            WaitTargetTotal(25, 1500);
            long wall2 = sw2.ElapsedMilliseconds;
            ClickSnapshot snap2 = Engine.Snapshot();
            Check("Минимальный интервал 1 мс: 25 кликов доставлены", idle2 && snap2.Outcome == "completed" && snap2.ActionsDone == 25 && snap2.ClicksDone == 25 && Target.Snapshot().Total == 25, "target=" + Target.Snapshot().Total + ", wall=" + wall2 + " мс, elapsed=" + snap2.ElapsedMs + " мс");

            // Jitter must never create a non-positive delay.
            WaitDoubleClickWindow();
            Target.ResetStats();
            ClickSettings jitterFast = BaseSettings();
            jitterFast.Target = TargetOption.Cursor;
            jitterFast.IntervalMs = 5;
            jitterFast.JitterMs = 50;
            jitterFast.Infinite = false;
            jitterFast.RepeatActions = 20;
            Engine.Start(jitterFast);
            bool idle3 = Engine.WaitForIdle(4000);
            WaitTargetTotal(20, 1500);
            Check("Разброс больше интервала не приводит к отрицательной задержке", idle3 && Engine.Snapshot().Outcome == "completed" && Target.Snapshot().Total == 20, "target=" + Target.Snapshot().Total + ", outcome=" + Engine.Snapshot().Outcome);
        }

        private static int MinOf(int[] values)
        {
            int m = int.MaxValue;
            for (int i = 0; i < values.Length; i++) if (values[i] < m) m = values[i];
            return values.Length == 0 ? 0 : m;
        }

        private static int MaxOf(int[] values)
        {
            int m = 0;
            for (int i = 0; i < values.Length; i++) if (values[i] > m) m = values[i];
            return m;
        }

        private static void TestFixedPointAndCursorRestore()
        {
            Section("7. Фиксированная точка, текущий курсор и возврат курсора");
            Point pt = TargetCenter();
            int startX = Math.Min(1300, Screen.PrimaryScreen.WorkingArea.Right - 80);
            int startY = Math.Min(840, Screen.PrimaryScreen.WorkingArea.Bottom - 80);
            WaitDoubleClickWindow();
            Target.ResetStats();
            MoveCursor(startX, startY);
            ClickSettings s = BaseSettings();
            s.Target = TargetOption.Fixed;
            s.X = pt.X;
            s.Y = pt.Y;
            s.IntervalMs = 130;
            s.Infinite = false;
            s.RepeatActions = 3;
            s.RestoreCursor = false;
            Engine.Start(s);
            bool idle = Engine.WaitForIdle(4000);
            WaitTargetTotal(3, 800);
            ClickSnapshot snap = Engine.Snapshot();
            TargetSnapshot t = Target.Snapshot();
            Native.POINT cur;
            Native.GetCursorPos(out cur);
            Check("Фиксированная точка: клики точно в заданных координатах", idle && snap.Outcome == "completed" && t.Total == 3 && t.LastScreen.X == pt.X && t.LastScreen.Y == pt.Y, "target=" + t.Total + ", last=" + t.LastScreen.X + "," + t.LastScreen.Y + ", ожидалось=" + pt.X + "," + pt.Y + ", client=" + t.LastClient.X + "," + t.LastClient.Y);
            Check("Без возврата курсор остаётся в точке клика", cur.X == pt.X && cur.Y == pt.Y, "курсор=" + cur.X + "," + cur.Y + ", точка=" + pt.X + "," + pt.Y);

            WaitDoubleClickWindow();
            Target.ResetStats();
            MoveCursor(startX, startY);
            ClickSettings r = BaseSettings();
            r.Target = TargetOption.Fixed;
            r.X = pt.X;
            r.Y = pt.Y;
            r.IntervalMs = 130;
            r.Infinite = false;
            r.RepeatActions = 4;
            r.RestoreCursor = true;
            Engine.Start(r);
            bool idleR = Engine.WaitForIdle(4000);
            WaitTargetTotal(4, 800);
            ClickSnapshot snapR = Engine.Snapshot();
            TargetSnapshot tr = Target.Snapshot();
            Native.POINT curR;
            Native.GetCursorPos(out curR);
            Check("Опция «Возвращать курсор»: клики в точке, курсор возвращён", idleR && snapR.Outcome == "completed" && tr.Total == 4 && tr.LastScreen.X == pt.X && tr.LastScreen.Y == pt.Y && curR.X == startX && curR.Y == startY, "target=" + tr.Total + ", last=" + tr.LastScreen.X + "," + tr.LastScreen.Y + ", курсор=" + curR.X + "," + curR.Y + ", ожидалось=" + startX + "," + startY);

            WaitDoubleClickWindow();
            Target.ResetStats();
            MoveCursor(pt.X, pt.Y);
            ClickSettings c = BaseSettings();
            c.Target = TargetOption.Cursor;
            c.IntervalMs = 130;
            c.Infinite = false;
            c.RepeatActions = 3;
            Engine.Start(c);
            bool idleC = Engine.WaitForIdle(4000);
            WaitTargetTotal(3, 800);
            TargetSnapshot tc = Target.Snapshot();
            Native.POINT curC;
            Native.GetCursorPos(out curC);
            Check("Режим «Текущий курсор» кликает под курсором", idleC && Engine.Snapshot().Outcome == "completed" && tc.Total == 3 && tc.LastScreen.X == pt.X && tc.LastScreen.Y == pt.Y && curC.X == pt.X && curC.Y == pt.Y, "target=" + tc.Total + ", last=" + tc.LastScreen.X + "," + tc.LastScreen.Y + ", точка=" + pt.X + "," + pt.Y);
        }

        private static void TestStartDelay()
        {
            Section("8. Задержка старта и отмена обратного отсчёта");
            Point pt = TargetCenter();
            WaitDoubleClickWindow();
            Target.ResetStats();
            ClickSettings s = BaseSettings();
            s.Target = TargetOption.Fixed;
            s.X = pt.X;
            s.Y = pt.Y;
            s.IntervalMs = 100;
            s.Infinite = false;
            s.RepeatActions = 3;
            s.StartDelayMs = 600;
            Stopwatch sw = Stopwatch.StartNew();
            Engine.Start(s);
            Wait(160);
            ClickSnapshot early = Engine.Snapshot();
            long earlyTotal = Target.Snapshot().Total;
            bool earlyState = early.State == ClickerState.Countdown && early.RemainingMs > 0 && early.ActionsDone == 0 && earlyTotal == 0;
            Wait(240);
            bool stillNone = Target.Snapshot().Total == 0;
            bool gotFirst = WaitUntil(delegate { return Target.Snapshot().Total >= 1; }, 1500);
            long firstAt = sw.ElapsedMilliseconds;
            bool idle = Engine.WaitForIdle(4000);
            WaitTargetTotal(3, 800);
            ClickSnapshot snap = Engine.Snapshot();
            Check("Во время задержки: состояние «Обратный отсчёт», кликов нет", earlyState && stillNone, "state=" + early.State + ", remaining=" + early.RemainingMs + " мс, actions=" + early.ActionsDone + ", target=" + earlyTotal + ", через 400 мс target=" + (stillNone ? 0 : Target.Snapshot().Total));
            Check("Первый клик происходит после задержки (≈600 мс)", gotFirst && firstAt >= 530 && firstAt <= 1100, "первый клик через " + firstAt + " мс");
            Check("После задержки выполнены все 3 клика", idle && snap.Outcome == "completed" && snap.ActionsDone == 3 && Target.Snapshot().Total == 3, "actions=" + snap.ActionsDone + ", target=" + Target.Snapshot().Total + ", outcome=" + snap.Outcome);
            Check("Задержка не входит в активное время сессии", snap.ElapsedMs < 520, "elapsed=" + snap.ElapsedMs + " мс (ожидается ~200 мс)");

            WaitDoubleClickWindow();
            Target.ResetStats();
            ClickSettings c = BaseSettings();
            c.Target = TargetOption.Fixed;
            c.X = pt.X;
            c.Y = pt.Y;
            c.IntervalMs = 100;
            c.Infinite = true;
            c.StartDelayMs = 3000;
            Engine.Start(c);
            Wait(160);
            Stopwatch stopSw = Stopwatch.StartNew();
            bool stopped = Engine.StopAndWait(500);
            long stopMs = stopSw.ElapsedMilliseconds;
            Wait(250);
            ClickSnapshot cs = Engine.Snapshot();
            Check("Отмена во время обратного отсчёта: без кликов и быстро", stopped && stopMs < 500 && cs.State == ClickerState.Idle && cs.Outcome == "stopped" && Target.Snapshot().Total == 0 && cs.ElapsedMs == 0, "stop=" + stopMs + " мс, state=" + cs.State + ", outcome=" + cs.Outcome + ", target=" + Target.Snapshot().Total + ", elapsed=" + cs.ElapsedMs);
        }

        private static void TestPauseResume()
        {
            Section("9. Пауза и продолжение");
            Point pt = TargetCenter();
            MoveCursor(pt.X, pt.Y);
            WaitDoubleClickWindow();
            Target.ResetStats();
            ClickSettings s = BaseSettings();
            s.Target = TargetOption.Cursor;
            s.IntervalMs = 100;
            s.Infinite = true;
            Stopwatch wall = Stopwatch.StartNew();
            Engine.Start(s);
            bool enough = WaitUntil(delegate { return Engine.Snapshot().ActionsDone >= 4; }, 2000);
            bool paused = Engine.TogglePause();
            Wait(160);
            ClickSnapshot a = Engine.Snapshot();
            long targetA = Target.Snapshot().Total;
            Wait(500);
            ClickSnapshot b = Engine.Snapshot();
            long targetB = Target.Snapshot().Total;
            bool pauseOk = enough && paused && a.State == ClickerState.Paused && b.State == ClickerState.Paused && b.ActionsDone == a.ActionsDone && targetB == targetA && (b.ElapsedMs - a.ElapsedMs) <= 30;
            bool resumed = Engine.TogglePause();
            bool more = WaitUntil(delegate { return Engine.Snapshot().ActionsDone >= a.ActionsDone + 3; }, 2000);
            bool stopped = Engine.StopAndWait(600);
            long wallMs = wall.ElapsedMilliseconds;
            ClickSnapshot done = Engine.Snapshot();
            Check("Пауза останавливает клики и таймер", pauseOk, "state=" + a.State + "→" + b.State + ", actions=" + a.ActionsDone + "→" + b.ActionsDone + ", target=" + targetA + "→" + targetB + ", elapsed=" + a.ElapsedMs + "→" + b.ElapsedMs + " мс");
            Check("Продолжение возобновляет клики", resumed && more && done.Outcome == "stopped" && done.State == ClickerState.Idle, "actions=" + done.ActionsDone + ", outcome=" + done.Outcome + ", state=" + done.State);
            Check("Время паузы не учитывается в активном времени", done.ElapsedMs <= wallMs - 450, "active=" + done.ElapsedMs + " мс, wall=" + wallMs + " мс, пауза ~660 мс");

            // Stop while paused must still end promptly.
            WaitDoubleClickWindow();
            Target.ResetStats();
            Engine.Start(s);
            WaitUntil(delegate { return Engine.Snapshot().ActionsDone >= 2; }, 1500);
            Engine.TogglePause();
            Wait(120);
            Stopwatch stopSw = Stopwatch.StartNew();
            bool stopPaused = Engine.StopAndWait(500);
            long stopMs = stopSw.ElapsedMilliseconds;
            ClickSnapshot after = Engine.Snapshot();
            Check("Остановка из паузы срабатывает сразу", stopPaused && stopMs < 500 && after.State == ClickerState.Idle && after.Outcome == "stopped", "stop=" + stopMs + " мс, state=" + after.State + ", outcome=" + after.Outcome);
        }

        private static void TestEmergencyStop()
        {
            Section("10. Аварийная остановка при длинном интервале");
            Point pt = TargetCenter();
            MoveCursor(pt.X, pt.Y);
            WaitDoubleClickWindow();
            Target.ResetStats();
            ClickSettings s = BaseSettings();
            s.Target = TargetOption.Cursor;
            s.IntervalMs = 4000;
            s.Infinite = true;
            Stopwatch sw = Stopwatch.StartNew();
            Engine.Start(s);
            WaitUntil(delegate { return Engine.Snapshot().ActionsDone >= 1; }, 1500);
            WaitTargetTotal(1, 500);
            Wait(120);
            Stopwatch stopSw = Stopwatch.StartNew();
            bool stopped = Engine.StopAndWait(400);
            long stopMs = stopSw.ElapsedMilliseconds;
            Wait(150);
            ClickSnapshot snap = Engine.Snapshot();
            Check("Стоп прерывает ожидание длинного интервала быстрее 400 мс", stopped && stopMs < 400 && snap.State == ClickerState.Idle && snap.Outcome == "stopped", "stop=" + stopMs + " мс, state=" + snap.State + ", outcome=" + snap.Outcome);
            Check("После остановки не происходит лишних кликов", snap.ActionsDone == 1 && Target.Snapshot().Total == 1, "actions=" + snap.ActionsDone + ", target=" + Target.Snapshot().Total + ", wall=" + sw.ElapsedMilliseconds + " мс");
        }

        private static void TestStateGuardsAndRestart()
        {
            Section("11. Повторный запуск, защита от двойного старта, валидация");
            Point pt = TargetCenter();
            MoveCursor(pt.X, pt.Y);
            WaitDoubleClickWindow();
            Target.ResetStats();
            ClickSettings s = BaseSettings();
            s.Target = TargetOption.Cursor;
            s.IntervalMs = 200;
            s.Infinite = true;
            bool started = Engine.Start(s);
            Wait(80);
            bool secondStart = Engine.Start(s);
            bool stillActive = Engine.State != ClickerState.Idle;
            bool stopped = Engine.StopAndWait(500);
            ClickSnapshot afterStop = Engine.Snapshot();
            Engine.ResetStats();
            ClickSnapshot afterReset = Engine.Snapshot();
            Check("Повторный Start во время работы отклоняется", started && !secondStart && stillActive && stopped, "started=" + started + ", secondStart=" + secondStart + ", active=" + stillActive);
            Check("ResetStats очищает счётчики в простое", afterReset.ActionsDone == 0 && afterReset.ClicksDone == 0 && afterReset.ElapsedMs == 0 && afterReset.Outcome == "", "actions=" + afterReset.ActionsDone + ", clicks=" + afterReset.ClicksDone + ", elapsed=" + afterReset.ElapsedMs + ", outcome='" + afterReset.Outcome + "'");

            bool badInterval = false;
            try { ClickSettings b = BaseSettings(); b.IntervalMs = 0; Engine.Start(b); } catch (ArgumentException) { badInterval = true; }
            bool badRepeat = false;
            try { ClickSettings b = BaseSettings(); b.Infinite = false; b.RepeatActions = 0; Engine.Start(b); } catch (ArgumentException) { badRepeat = true; }
            bool badDelay = false;
            try { ClickSettings b = BaseSettings(); b.StartDelayMs = -1; Engine.Start(b); } catch (ArgumentException) { badDelay = true; }
            Check("Некорректные настройки отклоняются движком", badInterval && badRepeat && badDelay, "interval0=" + badInterval + ", repeat0=" + badRepeat + ", delay-1=" + badDelay);

            WaitDoubleClickWindow();
            Target.ResetStats();
            ClickSettings again = BaseSettings();
            again.Target = TargetOption.Cursor;
            again.IntervalMs = 60;
            again.Infinite = false;
            again.RepeatActions = 4;
            Engine.Start(again);
            bool idle = Engine.WaitForIdle(3000);
            WaitTargetTotal(4, 800);
            ClickSnapshot completed = Engine.Snapshot();
            Check("Повторный запуск после остановки работает, счётчики сбрасываются", idle && completed.Outcome == "completed" && completed.ActionsDone == 4 && completed.ClicksDone == 4 && Target.Snapshot().Total == 4, "actions=" + completed.ActionsDone + ", target=" + Target.Snapshot().Total + ", outcome=" + completed.Outcome);
        }

        private static void TestMultiMonitor()
        {
            Section("12. Второй монитор и виртуальный рабочий стол");
            Screen[] screens = Screen.AllScreens;
            if (screens.Length < 2)
            {
                Skip("Клик по фиксированной точке на втором мониторе", "в системе только один экран");
                return;
            }
            Rectangle original = Target.Bounds;
            Screen second = null;
            for (int i = 0; i < screens.Length; i++)
            {
                if (!screens[i].Primary) { second = screens[i]; break; }
            }
            if (second == null)
            {
                Skip("Клик по фиксированной точке на втором мониторе", "не найден неосновной экран");
                return;
            }
            Point newLocation = new Point(
                second.Bounds.Left + Math.Max(0, (second.Bounds.Width - Target.Width) / 2),
                second.Bounds.Top + Math.Max(0, (second.Bounds.Height - Target.Height) / 2 - 80));
            try
            {
                Target.Invoke((Action)delegate { Target.Location = newLocation; });
                Wait(250);
                Point center = TargetCenter();
                MoveCursor(1300, 820);
                Native.POINT probe;
                Native.SetCursorPos(center.X, center.Y);
                Wait(30);
                Native.GetCursorPos(out probe);
                if (probe.X != center.X || probe.Y != center.Y)
                {
                    Skip("Клик по фиксированной точке на втором мониторе", "система не перемещает курсор на экран " + second.DeviceName + " (точка " + center + ")");
                    return;
                }
                MoveCursor(1300, 820);
                WaitDoubleClickWindow();
                Target.ResetStats();
                ClickSettings s = BaseSettings();
                s.Target = TargetOption.Fixed;
                s.X = center.X;
                s.Y = center.Y;
                s.IntervalMs = 140;
                s.Infinite = false;
                s.RepeatActions = 2;
                s.RestoreCursor = false;
                Stopwatch sw = Stopwatch.StartNew();
                Engine.Start(s);
                bool idle = Engine.WaitForIdle(4000);
                WaitTargetTotal(2, 800);
                TargetSnapshot t = Target.Snapshot();
                Native.POINT cur;
                Native.GetCursorPos(out cur);
                Check(
                    "Фиксированный клик на втором мониторе попадает точно в цель",
                    idle && Engine.Snapshot().Outcome == "completed" && t.Total == 2 && t.LastScreen.X == center.X && t.LastScreen.Y == center.Y && cur.X == center.X && cur.Y == center.Y,
                    "экран=" + second.DeviceName + ", target=" + t.Total + ", last=" + t.LastScreen.X + "," + t.LastScreen.Y + ", ожидалось=" + center.X + "," + center.Y + ", wall=" + sw.ElapsedMilliseconds + " мс");
            }
            catch (Exception ex)
            {
                Fail("Фиксированный клик на втором мониторе", ex.ToString());
            }
            finally
            {
                try
                {
                    Target.Invoke((Action)delegate { Target.Location = original.Location; });
                    Wait(200);
                }
                catch
                {
                }
            }
        }
    }
}
