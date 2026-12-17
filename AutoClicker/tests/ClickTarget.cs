using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace AutoClicker.Tests
{
    public sealed class TargetSnapshot
    {
        public int DownLeft;
        public int DblLeft;
        public int DownRight;
        public int DblRight;
        public int DownMiddle;
        public int DblMiddle;
        public Point LastClient;
        public Point LastScreen;
        public string LastEvent;
        public int[] PressTicks;

        public int TotalLeft { get { return DownLeft + DblLeft; } }
        public int TotalRight { get { return DownRight + DblRight; } }
        public int TotalMiddle { get { return DownMiddle + DblMiddle; } }
        public int Total { get { return TotalLeft + TotalRight + TotalMiddle; } }
    }

    /// <summary>
    /// A borderless "click target" window that counts raw mouse-down messages,
    /// including the Windows double-click messages (which replace the second down).
    /// Used both as a manual smoke-test helper and by the automated test suite.
    /// </summary>
    public sealed class ClickTargetForm : Form
    {
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_LBUTTONDBLCLK = 0x0203;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int WM_RBUTTONUP = 0x0205;
        private const int WM_RBUTTONDBLCLK = 0x0206;
        private const int WM_MBUTTONDOWN = 0x0207;
        private const int WM_MBUTTONUP = 0x0208;
        private const int WM_MBUTTONDBLCLK = 0x0209;

        private readonly object _sync = new object();
        private readonly bool _render;
        private readonly string _logPath;
        private StreamWriter _log;
        private Stopwatch _clock;
        private int _downLeft, _dblLeft, _downRight, _dblRight, _downMiddle, _dblMiddle;
        private Point _lastClient;
        private Point _lastScreen;
        private string _lastEvent = "";
        private readonly List<int> _pressTicks = new List<int>();
        private readonly ManualResetEventSlim _ready = new ManualResetEventSlim(false);
        private bool _allowClose;
        private Font _fontHero;
        private Font _fontTitle;
        private Font _fontCount;
        private Font _fontTile;

        public ClickTargetForm() : this(true, null)
        {
        }

        public ClickTargetForm(bool render, string logPath)
        {
            _render = render;
            _logPath = logPath;
            Text = "Тестовая мишень — Автокликер";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(392, 470);
            Rectangle work = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(Math.Max(work.Left, work.Right - Width - 24), work.Top + 140);
            BackColor = Theme.Bg;
            TopMost = true;
            ShowInTaskbar = true;
            DoubleBuffered = true;
            KeyPreview = true;
            _fontTitle = new Font("Segoe UI Semibold", 18f, FontStyle.Regular, GraphicsUnit.Point);
            _fontHero = new Font("Segoe UI Semibold", 42f, FontStyle.Regular, GraphicsUnit.Point);
            _fontCount = new Font("Segoe UI Semibold", 15f, FontStyle.Regular, GraphicsUnit.Point);
            _fontTile = new Font("Segoe UI Semibold", 8.25f, FontStyle.Regular, GraphicsUnit.Point);
            _clock = Stopwatch.StartNew();
            if (render && !string.IsNullOrEmpty(logPath))
            {
                try
                {
                    string dir = Path.GetDirectoryName(logPath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    _log = new StreamWriter(logPath, false, new UTF8Encoding(false));
                    _log.AutoFlush = true;
                    _log.WriteLine("# AutoClicker test target log");
                    _log.WriteLine("# pid=" + Process.GetCurrentProcess().Id + " bounds=" + Left + "," + Top + "," + Width + "," + Height);
                }
                catch
                {
                    _log = null;
                }
            }
            UpdateRegion();
        }

        public ManualResetEventSlim ReadyEvent
        {
            get { return _ready; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x0008; // CS_DBLCLKS: ask Windows for WM_*BUTTONDBLCLK messages
                return cp;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _ready.Set();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0)
            {
                return;
            }
            using (GraphicsPath path = Theme.RoundRect(0f, 0f, Width, Height, 18f))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null)
                {
                    old.Dispose();
                }
            }
        }

        public void ResetStats()
        {
            lock (_sync)
            {
                _downLeft = _dblLeft = _downRight = _dblRight = _downMiddle = _dblMiddle = 0;
                _pressTicks.Clear();
                _lastEvent = "";
                _lastClient = Point.Empty;
                _lastScreen = Point.Empty;
            }
            if (_render && !IsDisposed)
            {
                try { Invalidate(); } catch { }
            }
        }

        public TargetSnapshot Snapshot()
        {
            lock (_sync)
            {
                return new TargetSnapshot
                {
                    DownLeft = _downLeft,
                    DblLeft = _dblLeft,
                    DownRight = _downRight,
                    DblRight = _dblRight,
                    DownMiddle = _downMiddle,
                    DblMiddle = _dblMiddle,
                    LastClient = _lastClient,
                    LastScreen = _lastScreen,
                    LastEvent = _lastEvent,
                    PressTicks = _pressTicks.ToArray()
                };
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_KEYDOWN && m.WParam.ToInt32() == 27)
            {
                _allowClose = true;
                BeginInvoke((Action)Close);
                return;
            }

            bool isPress = false;
            string kind = null;
            int button = -1;
            if (m.Msg == WM_LBUTTONDOWN) { isPress = true; kind = "L-DOWN"; button = 0; }
            else if (m.Msg == WM_LBUTTONDBLCLK) { isPress = true; kind = "L-DBLCLK"; button = 0; }
            else if (m.Msg == WM_RBUTTONDOWN) { isPress = true; kind = "R-DOWN"; button = 1; }
            else if (m.Msg == WM_RBUTTONDBLCLK) { isPress = true; kind = "R-DBLCLK"; button = 1; }
            else if (m.Msg == WM_MBUTTONDOWN) { isPress = true; kind = "M-DOWN"; button = 2; }
            else if (m.Msg == WM_MBUTTONDBLCLK) { isPress = true; kind = "M-DBLCLK"; button = 2; }

            if (isPress)
            {
                int lp = m.LParam.ToInt32();
                int cx = (short)(lp & 0xFFFF);
                int cy = (short)((lp >> 16) & 0xFFFF);
                Point screen;
                try
                {
                    screen = PointToScreen(new Point(cx, cy));
                }
                catch
                {
                    screen = new Point(Left + cx, Top + cy);
                }
                lock (_sync)
                {
                    if (button == 0)
                    {
                        if (kind == "L-DBLCLK") _dblLeft++; else _downLeft++;
                    }
                    else if (button == 1)
                    {
                        if (kind == "R-DBLCLK") _dblRight++; else _downRight++;
                    }
                    else
                    {
                        if (kind == "M-DBLCLK") _dblMiddle++; else _downMiddle++;
                    }
                    _lastClient = new Point(cx, cy);
                    _lastScreen = screen;
                    _lastEvent = kind;
                    _pressTicks.Add(unchecked((int)_clock.ElapsedMilliseconds));
                }
                if (_log != null)
                {
                    try
                    {
                        _log.WriteLine(
                            string.Format(
                                CultureInfo.InvariantCulture,
                                "t={0:0.000} kind={1} screen={2},{3} client={4},{5}",
                                _clock.Elapsed.TotalMilliseconds,
                                kind,
                                screen.X,
                                screen.Y,
                                cx,
                                cy));
                    }
                    catch
                    {
                    }
                }
                if (_render && IsHandleCreated)
                {
                    BeginInvoke((Action)(delegate { Invalidate(); }));
                }
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowClose && e.CloseReason == CloseReason.UserClosing)
            {
                _allowClose = true;
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_log != null)
            {
                try { _log.Flush(); _log.Dispose(); } catch { }
                _log = null;
            }
            base.OnFormClosed(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (!_render)
            {
                g.Clear(Theme.Bg);
                return;
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);
            using (GraphicsPath bg = Theme.RoundRect(1f, 1f, Width - 2f, Height - 2f, 17f))
            using (SolidBrush fill = new SolidBrush(Theme.Card))
            using (Pen border = new Pen(Theme.CardBorder, 1f))
            {
                g.FillPath(fill, bg);
                g.DrawPath(border, bg);
            }

            TargetSnapshot s = Snapshot();
            using (SolidBrush accent = new SolidBrush(Theme.Accent))
            {
                g.FillEllipse(accent, 26f, 27f, 7f, 7f);
            }
            TextRenderer.DrawText(
                g,
                "ТЕСТОВАЯ МИШЕНЬ",
                _fontTile,
                new Rectangle(40, 21, 220, 18),
                Theme.Accent,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(
                g,
                "Счётчик кликов",
                _fontTitle,
                new Rectangle(24, 44, 340, 36),
                Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(
                g,
                "Кликайте в любом месте окна — счётчики обновятся мгновенно",
                Theme.FontSmall,
                new Rectangle(26, 82, 348, 18),
                Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

            TextRenderer.DrawText(
                g,
                "ВСЕГО НАЖАТИЙ",
                _fontTile,
                new Rectangle(24, 118, Width - 48, 18),
                Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            string total = s.Total.ToString("N0", CultureInfo.GetCultureInfo("ru-RU"));
            TextRenderer.DrawText(
                g,
                total,
                _fontHero,
                new Rectangle(24, 134, Width - 48, 76),
                Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

            string[] labels = new string[] { "ЛКМ", "ПКМ", "СКМ" };
            int[] values = new int[] { s.TotalLeft, s.TotalRight, s.TotalMiddle };
            for (int i = 0; i < 3; i++)
            {
                int x = 24 + i * 116;
                using (GraphicsPath tilePath = Theme.RoundRect(x, 226, 108, 68, 11f))
                using (SolidBrush tileFill = new SolidBrush(Theme.Tile))
                using (Pen tilePen = new Pen(Theme.TileBorder, 1f))
                {
                    g.FillPath(tileFill, tilePath);
                    g.DrawPath(tilePen, tilePath);
                }
                TextRenderer.DrawText(
                    g,
                    labels[i],
                    _fontTile,
                    new Rectangle(x + 12, 237, 84, 16),
                    Theme.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                TextRenderer.DrawText(
                    g,
                    values[i].ToString(CultureInfo.InvariantCulture),
                    _fontCount,
                    new Rectangle(x + 12, 257, 84, 26),
                    Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }

            string doubles = "Двойных:  ЛКМ " + s.DblLeft + "  ·  ПКМ " + s.DblRight + "  ·  СКМ " + s.DblMiddle;
            TextRenderer.DrawText(
                g,
                doubles,
                Theme.FontBody,
                new Rectangle(24, 316, Width - 48, 22),
                Theme.TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            string coords = s.Total == 0
                ? "Последняя точка: —"
                : "Последняя точка: " + s.LastScreen.X + ", " + s.LastScreen.Y + "  (" + s.LastEvent + ")";
            TextRenderer.DrawText(
                g,
                coords,
                Theme.FontSmall,
                new Rectangle(24, 350, Width - 48, 20),
                Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

            using (Pen line = new Pen(Color.FromArgb(38, 51, 75), 1f))
            {
                g.DrawLine(line, 24, 392, Width - 24, 392);
            }
            using (GraphicsPath hint = Theme.RoundRect(24, 410, Width - 48, 36, 10f))
            using (SolidBrush hintFill = new SolidBrush(Color.FromArgb(24, 36, 59)))
            {
                g.FillPath(hintFill, hint);
            }
            TextRenderer.DrawText(
                g,
                "Esc — закрыть мишень   ·   окно поверх остальных",
                Theme.FontSmall,
                new Rectangle(24, 410, Width - 48, 36),
                Theme.TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }
    }
}
