using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;

namespace AutoClicker
{
    public enum MouseButtonOption
    {
        Left,
        Right,
        Middle
    }

    public enum ClickKind
    {
        Single,
        Double
    }

    public enum TargetOption
    {
        Cursor,
        Fixed
    }

    public enum ClickerState
    {
        Idle,
        Countdown,
        Running,
        Paused
    }

    public sealed class ClickInputException : Exception
    {
        public ClickInputException(string message) : base(message) { }
    }

    /// <summary>Immutable snapshot of everything the worker needs for one run.</summary>
    public sealed class ClickSettings
    {
        public long IntervalMs = 100;
        public int JitterMs = 0;
        public MouseButtonOption Button = MouseButtonOption.Left;
        public ClickKind ClickType = ClickKind.Single;
        public bool Infinite = true;
        public long RepeatActions = 100;
        public TargetOption Target = TargetOption.Cursor;
        public int X = 0;
        public int Y = 0;
        public int StartDelayMs = 0;
        public bool RestoreCursor = false;
        public int DoubleClickGapMs = 40;

        public int ClicksPerAction
        {
            get { return ClickType == ClickKind.Double ? 2 : 1; }
        }

        public ClickSettings Clone()
        {
            return (ClickSettings)MemberwiseClone();
        }
    }

    public sealed class ClickSnapshot
    {
        public ClickerState State;
        public long ActionsDone;
        public long ClicksDone;
        public long ElapsedMs;
        public long TotalActions; // -1 means unlimited
        public long RemainingMs;
        public string Outcome; // "", "stopped", "completed", "faulted"
        public string OutcomeMessage;
    }

    /// <summary>
    /// Background click driver. It measures intervals on an active-time clock, so pause
    /// freezes timing, and waits in short slices so even very long intervals can be
    /// interrupted by Stop or an emergency hotkey immediately.
    /// </summary>
    public sealed class ClickEngine
    {
        private readonly object _sync = new object();
        private Thread _worker;
        private ManualResetEvent _stopSignal = new ManualResetEvent(false);
        private ManualResetEvent _resumeSignal = new ManualResetEvent(true);
        private volatile bool _stopRequested;
        private ClickerState _state = ClickerState.Idle;
        private long _actionsDone;
        private long _clicksDone;
        private long _elapsedMs;
        private long _remainingMs;
        private string _outcome = "";
        private string _outcomeMessage = "";
        private ClickSettings _lastSettings;
        private static readonly int InputSize = Marshal.SizeOf(typeof(Native.INPUT));

        public ClickerState State
        {
            get
            {
                lock (_sync)
                {
                    return _state;
                }
            }
        }

        public bool IsActive
        {
            get { return State != ClickerState.Idle; }
        }

        public ClickSnapshot Snapshot()
        {
            lock (_sync)
            {
                return new ClickSnapshot
                {
                    State = _state,
                    ActionsDone = _actionsDone,
                    ClicksDone = _clicksDone,
                    ElapsedMs = _elapsedMs,
                    TotalActions = _lastSettings == null || _lastSettings.Infinite ? -1 : _lastSettings.RepeatActions,
                    RemainingMs = _remainingMs,
                    Outcome = _outcome,
                    OutcomeMessage = _outcomeMessage
                };
            }
        }

        public bool Start(ClickSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException("settings");
            }
            if (settings.IntervalMs < 1 || settings.IntervalMs > 86400000L)
            {
                throw new ArgumentOutOfRangeException("settings", "Интервал должен быть от 1 мс до 24 часов.");
            }
            if (settings.JitterMs < 0 || settings.JitterMs > 60000)
            {
                throw new ArgumentOutOfRangeException("settings", "Разброс должен быть от 0 до 60000 мс.");
            }
            if (settings.StartDelayMs < 0 || settings.StartDelayMs > 600000)
            {
                throw new ArgumentOutOfRangeException("settings", "Задержка старта должна быть от 0 до 600 секунд.");
            }
            if (!settings.Infinite && (settings.RepeatActions < 1 || settings.RepeatActions > 1000000000L))
            {
                throw new ArgumentOutOfRangeException("settings", "Количество повторов должно быть от 1 до 1 000 000 000.");
            }

            ClickSettings runSettings = settings.Clone();
            Thread thread;
            ManualResetEvent stopSignal;
            ManualResetEvent resumeSignal;

            lock (_sync)
            {
                if (_state != ClickerState.Idle)
                {
                    return false;
                }

                _stopRequested = false;
                _stopSignal = new ManualResetEvent(false);
                _resumeSignal = new ManualResetEvent(true);
                stopSignal = _stopSignal;
                resumeSignal = _resumeSignal;

                _lastSettings = runSettings;
                _actionsDone = 0;
                _clicksDone = 0;
                _elapsedMs = 0;
                _remainingMs = Math.Max(0, runSettings.StartDelayMs);
                _outcome = "";
                _outcomeMessage = "";
                _state = runSettings.StartDelayMs > 0 ? ClickerState.Countdown : ClickerState.Running;

                thread = new Thread(delegate() { WorkerMain(runSettings, stopSignal, resumeSignal); });
                thread.IsBackground = true;
                thread.Priority = ThreadPriority.AboveNormal;
                thread.Name = "AutoClicker.Worker";
                _worker = thread;
            }

            thread.Start();
            return true;
        }

        /// <summary>Requests a stop and returns immediately.</summary>
        public void Stop()
        {
            ManualResetEvent stopSignal;
            ManualResetEvent resumeSignal;
            lock (_sync)
            {
                if (_state == ClickerState.Idle)
                {
                    return;
                }
                _stopRequested = true;
                stopSignal = _stopSignal;
                resumeSignal = _resumeSignal;
            }
            stopSignal.Set();
            resumeSignal.Set();
        }

        public bool WaitForIdle(int timeoutMs)
        {
            Thread worker;
            lock (_sync)
            {
                worker = _worker;
            }
            if (worker == null)
            {
                return true;
            }
            if (worker == Thread.CurrentThread)
            {
                return false;
            }
            return worker.Join(timeoutMs);
        }

        public bool StopAndWait(int timeoutMs)
        {
            Stop();
            return WaitForIdle(timeoutMs);
        }

        /// <summary>Pauses a running session or resumes a paused one. Countdown cannot be paused.</summary>
        public bool TogglePause()
        {
            lock (_sync)
            {
                if (_state == ClickerState.Running)
                {
                    _state = ClickerState.Paused;
                    _resumeSignal.Reset();
                    return true;
                }
                if (_state == ClickerState.Paused)
                {
                    _state = ClickerState.Running;
                    _resumeSignal.Set();
                    return true;
                }
                return false;
            }
        }

        public void ResetStats()
        {
            lock (_sync)
            {
                if (_state != ClickerState.Idle)
                {
                    return;
                }
                _actionsDone = 0;
                _clicksDone = 0;
                _elapsedMs = 0;
                _remainingMs = 0;
                _outcome = "";
                _outcomeMessage = "";
                _lastSettings = null;
            }
        }

        private static long MsToTicks(long milliseconds)
        {
            return (long)Math.Round(milliseconds * (Stopwatch.Frequency / 1000.0));
        }

        private static double TicksToMs(long ticks)
        {
            return ticks * 1000.0 / Stopwatch.Frequency;
        }

        private void SetElapsed(long value)
        {
            lock (_sync)
            {
                _elapsedMs = value;
            }
        }

        private static int NextIntervalMs(ClickSettings settings, Random rng)
        {
            long delay = settings.IntervalMs;
            if (settings.JitterMs > 0)
            {
                delay += rng.Next(-settings.JitterMs, settings.JitterMs + 1);
            }
            if (delay < 1)
            {
                delay = 1;
            }
            if (delay > int.MaxValue)
            {
                delay = int.MaxValue;
            }
            return (int)delay;
        }

        private void WorkerMain(ClickSettings settings, ManualResetEvent stopSignal, ManualResetEvent resumeSignal)
        {
            string outcome = "";
            string outcomeMessage = "";
            Stopwatch active = new Stopwatch();
            bool timerPeriodRaised = false;
            try
            {
                if (settings.StartDelayMs > 0)
                {
                    Stopwatch countdown = Stopwatch.StartNew();
                    bool cancelled = false;
                    while (true)
                    {
                        if (_stopRequested)
                        {
                            cancelled = true;
                            break;
                        }
                        long remaining = settings.StartDelayMs - countdown.ElapsedMilliseconds;
                        if (remaining <= 0)
                        {
                            break;
                        }
                        lock (_sync)
                        {
                            _remainingMs = remaining;
                        }
                        if (stopSignal.WaitOne((int)Math.Min(remaining, 20L)))
                        {
                            cancelled = true;
                            break;
                        }
                    }

                    if (cancelled)
                    {
                        outcome = "stopped";
                    }
                    else
                    {
                        lock (_sync)
                        {
                            _remainingMs = 0;
                            if (_state == ClickerState.Countdown)
                            {
                                _state = ClickerState.Running;
                            }
                        }
                    }
                }

                if (outcome.Length > 0)
                {
                    // Stopped during the countdown.
                    return;
                }

                active.Start();
                Native.timeBeginPeriod(1);
                timerPeriodRaised = true;

                Random rng = new Random(unchecked(Environment.TickCount * 397 ^ (int)DateTime.Now.Ticks ^ Guid.NewGuid().GetHashCode()));
                long dueTicks = 0; // First action fires as soon as the countdown has finished.
                int clicksPerAction = settings.ClicksPerAction;

                while (true)
                {
                    if (!WaitUntilDue(active, dueTicks, stopSignal, resumeSignal))
                    {
                        outcome = "stopped";
                        break;
                    }
                    if (_stopRequested)
                    {
                        outcome = "stopped";
                        break;
                    }
                    if (!resumeSignal.WaitOne(0))
                    {
                        // Pause was requested right at the boundary; let WaitUntilDue freeze the clock.
                        continue;
                    }

                    int sent = PerformAction(settings, stopSignal);
                    bool hitLimit;
                    lock (_sync)
                    {
                        _actionsDone++;
                        _clicksDone += sent;
                        _elapsedMs = active.ElapsedMilliseconds;
                        hitLimit = !settings.Infinite && _actionsDone >= settings.RepeatActions;
                    }

                    if (sent < clicksPerAction)
                    {
                        // Stop interrupted the second half of a double click.
                        outcome = "stopped";
                        break;
                    }
                    if (hitLimit)
                    {
                        outcome = "completed";
                        break;
                    }
                    if (_stopRequested)
                    {
                        outcome = "stopped";
                        break;
                    }

                    int waitMs = NextIntervalMs(settings, rng);
                    dueTicks = active.ElapsedTicks + MsToTicks(waitMs);
                }
            }
            catch (ClickInputException ex)
            {
                outcome = "faulted";
                outcomeMessage = ex.Message;
            }
            catch (Exception ex)
            {
                outcome = "faulted";
                outcomeMessage = "Внутренняя ошибка: " + ex.Message;
            }
            finally
            {
                if (outcome.Length == 0)
                {
                    outcome = "stopped";
                }
                if (active.IsRunning)
                {
                    active.Stop();
                }
                if (timerPeriodRaised)
                {
                    Native.timeEndPeriod(1);
                }
                lock (_sync)
                {
                    _elapsedMs = active.ElapsedMilliseconds;
                    _remainingMs = 0;
                    _outcome = outcome;
                    _outcomeMessage = outcomeMessage;
                    _state = ClickerState.Idle;
                    _worker = null;
                }
            }
        }

        /// <summary>
        /// Waits, on the active-time clock, until dueTicks. Pausing stops the clock and
        /// blocks here until resume or stop; stopping wakes every wait within a few ms.
        /// </summary>
        private bool WaitUntilDue(Stopwatch active, long dueTicks, ManualResetEvent stopSignal, ManualResetEvent resumeSignal)
        {
            while (true)
            {
                if (_stopRequested)
                {
                    return false;
                }

                if (!resumeSignal.WaitOne(0))
                {
                    active.Stop();
                    SetElapsed(active.ElapsedMilliseconds);
                    while (true)
                    {
                        if (_stopRequested)
                        {
                            active.Start();
                            return false;
                        }
                        int signaled = WaitHandle.WaitAny(new WaitHandle[] { stopSignal, resumeSignal });
                        if (_stopRequested || signaled == 0)
                        {
                            active.Start();
                            return false;
                        }
                        if (signaled == 1)
                        {
                            break;
                        }
                    }
                    if (_stopRequested)
                    {
                        return false;
                    }
                    active.Start();
                    continue;
                }

                long remainingTicks = dueTicks - active.ElapsedTicks;
                if (remainingTicks <= 0)
                {
                    return true;
                }

                double remainingMs = TicksToMs(remainingTicks);
                if (remainingMs > 2.0)
                {
                    int slice = (int)Math.Min(remainingMs - 1.0, 10.0);
                    if (slice < 1)
                    {
                        slice = 1;
                    }
                    if (stopSignal.WaitOne(slice))
                    {
                        return false;
                    }
                    long watched = active.ElapsedMilliseconds;
                    lock (_sync)
                    {
                        if (watched > _elapsedMs)
                        {
                            _elapsedMs = watched;
                        }
                    }
                }
                else
                {
                    // Short final spin gives sub-millisecond scheduling while still
                    // reacting to Stop within a couple of milliseconds.
                    while (active.ElapsedTicks < dueTicks)
                    {
                        if (_stopRequested)
                        {
                            return false;
                        }
                        if (!resumeSignal.WaitOne(0))
                        {
                            break;
                        }
                        Thread.SpinWait(30);
                    }
                }
            }
        }

        private static uint DownFlag(MouseButtonOption button)
        {
            switch (button)
            {
                case MouseButtonOption.Right: return Native.MOUSEEVENTF_RIGHTDOWN;
                case MouseButtonOption.Middle: return Native.MOUSEEVENTF_MIDDLEDOWN;
                default: return Native.MOUSEEVENTF_LEFTDOWN;
            }
        }

        private static uint UpFlag(MouseButtonOption button)
        {
            switch (button)
            {
                case MouseButtonOption.Right: return Native.MOUSEEVENTF_RIGHTUP;
                case MouseButtonOption.Middle: return Native.MOUSEEVENTF_MIDDLEUP;
                default: return Native.MOUSEEVENTF_LEFTUP;
            }
        }

        private static Native.INPUT MakeMouseInput(int dx, int dy, uint flags)
        {
            Native.INPUT input = new Native.INPUT();
            input.type = Native.INPUT_MOUSE;
            input.mi.dx = dx;
            input.mi.dy = dy;
            input.mi.mouseData = 0;
            input.mi.dwFlags = flags;
            input.mi.time = 0;
            input.mi.dwExtraInfo = IntPtr.Zero;
            return input;
        }

        private static string DescribeInputFailure(string action, int errorCode)
        {
            string message = "Не удалось " + action + ".";
            if (errorCode != 0)
            {
                message += " Код Windows: " + errorCode + ".";
            }
            message += " Если целевая программа запущена от имени администратора, запустите автокликер от имени администратора.";
            return message;
        }

        private static void SendInputChecked(Native.INPUT[] inputs, string action)
        {
            uint expected = (uint)inputs.Length;
            uint sent = Native.SendInput(expected, inputs, InputSize);
            if (sent != expected)
            {
                int error = Marshal.GetLastWin32Error();
                if (sent > 0 && inputs.Length == 2 && (inputs[0].mi.dwFlags & (Native.MOUSEEVENTF_LEFTDOWN | Native.MOUSEEVENTF_RIGHTDOWN | Native.MOUSEEVENTF_MIDDLEDOWN)) != 0)
                {
                    // Best effort: never leave a mouse button held down.
                    Native.SendInput(1, new Native.INPUT[] { MakeMouseInput(0, 0, inputs[1].mi.dwFlags) }, InputSize);
                }
                throw new ClickInputException(DescribeInputFailure(action, error));
            }
        }

        private static void MoveCursorExactly(int x, int y)
        {
            Rectangle screen = Native.GetVirtualScreenBounds();
            if (screen.Width > 1 && screen.Height > 1)
            {
                int nx = (int)Math.Round((x - screen.Left) * 65535.0 / (screen.Width - 1));
                int ny = (int)Math.Round((y - screen.Top) * 65535.0 / (screen.Height - 1));
                if (nx < 0) nx = 0;
                if (nx > 65535) nx = 65535;
                if (ny < 0) ny = 0;
                if (ny > 65535) ny = 65535;

                Native.INPUT move = MakeMouseInput(
                    nx,
                    ny,
                    Native.MOUSEEVENTF_MOVE | Native.MOUSEEVENTF_ABSOLUTE | Native.MOUSEEVENTF_VIRTUALDESK);
                SendInputChecked(new Native.INPUT[] { move }, "переместить курсор");
            }

            Native.POINT current;
            bool exact = Native.GetCursorPos(out current) && current.X == x && current.Y == y;
            if (!exact)
            {
                // Absolute SendInput rounding can differ by one pixel on some setups;
                // snap to the exact requested point so fixed coordinates are reliable.
                if (!Native.SetCursorPos(x, y))
                {
                    int error = Marshal.GetLastWin32Error();
                    throw new ClickInputException(DescribeInputFailure("переместить курсор в точку (" + x + ", " + y + ")", error));
                }
                if (!Native.GetCursorPos(out current) || current.X != x || current.Y != y)
                {
                    throw new ClickInputException("Не удалось установить курсор в точку (" + x + ", " + y + ").");
                }
            }
        }

        private static void SendClickPair(MouseButtonOption button)
        {
            Native.INPUT[] inputs = new Native.INPUT[]
            {
                MakeMouseInput(0, 0, DownFlag(button)),
                MakeMouseInput(0, 0, UpFlag(button))
            };
            SendInputChecked(inputs, "отправить клик");
        }

        /// <summary>Returns the number of physical clicks actually sent (1 or 2).</summary>
        private static int PerformAction(ClickSettings settings, ManualResetEvent stopSignal)
        {
            Native.POINT saved = new Native.POINT();
            bool restore = false;
            if (settings.Target == TargetOption.Fixed && settings.RestoreCursor)
            {
                restore = Native.GetCursorPos(out saved);
            }

            try
            {
                if (settings.Target == TargetOption.Fixed)
                {
                    MoveCursorExactly(settings.X, settings.Y);
                }

                SendClickPair(settings.Button);

                if (settings.ClickType == ClickKind.Double)
                {
                    int gap = settings.DoubleClickGapMs;
                    if (gap < 1)
                    {
                        gap = 1;
                    }
                    if (stopSignal.WaitOne(gap))
                    {
                        // A stop request interrupted the gap. One physical click was sent.
                        return 1;
                    }
                    SendClickPair(settings.Button);
                    return 2;
                }
                return 1;
            }
            finally
            {
                if (restore)
                {
                    Native.SetCursorPos(saved.X, saved.Y);
                }
            }
        }
    }
}
