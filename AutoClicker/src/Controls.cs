using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace AutoClicker
{
    /// <summary>A panel with a rounded pixel region and an anti-aliased border.</summary>
    public class RoundedPanel : Panel
    {
        private int _cornerRadius = 16;
        private Color _fillColor = Theme.Card;
        private Color _borderColor = Theme.CardBorder;
        private int _borderWidth = 1;

        public RoundedPanel()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = _fillColor;
        }

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                _cornerRadius = Math.Max(0, value);
                UpdateRegion();
                Invalidate();
            }
        }

        public Color FillColor
        {
            get { return _fillColor; }
            set
            {
                _fillColor = value;
                BackColor = value;
                Invalidate();
            }
        }

        public Color BorderColor
        {
            get { return _borderColor; }
            set
            {
                _borderColor = value;
                Invalidate();
            }
        }

        public int BorderWidth
        {
            get { return _borderWidth; }
            set
            {
                _borderWidth = Math.Max(0, value);
                Invalidate();
            }
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0)
            {
                return;
            }
            if (_cornerRadius <= 0)
            {
                Region previous = Region;
                Region = null;
                if (previous != null)
                {
                    previous.Dispose();
                }
                return;
            }
            using (GraphicsPath path = Theme.RoundRect(0f, 0f, Width, Height, _cornerRadius))
            {
                Region replacement = new Region(path);
                Region old = Region;
                Region = replacement;
                if (old != null)
                {
                    old.Dispose();
                }
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_borderWidth <= 0 || Width < 2 || Height < 2)
            {
                return;
            }
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float half = _borderWidth / 2f;
            using (GraphicsPath path = Theme.RoundRect(half, half, Width - _borderWidth, Height - _borderWidth, _cornerRadius - half))
            using (Pen pen = new Pen(_borderColor, _borderWidth))
            {
                e.Graphics.DrawPath(pen, path);
            }
        }
    }

    /// <summary>Small keycap-like badge for hotkey hints.</summary>
    public sealed class KeyCap : Control
    {
        public KeyCap()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            Size = new Size(32, 24);
            Font = Theme.FontSmallMedium;
            BackColor = Theme.Card;
            TabStop = false;
            AccessibleRole = AccessibleRole.StaticText;
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            AccessibleName = Text;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            using (GraphicsPath path = Theme.RoundRect(0.5f, 0.5f, Width - 1f, Height - 1f, 6f))
            using (SolidBrush fill = new SolidBrush(Theme.KeyCapFill))
            using (Pen border = new Pen(Theme.KeyCapBorder, 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                ClientRectangle,
                Theme.KeyCapText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }
    }

    /// <summary>Vector version of the application icon for the header.</summary>
    public sealed class LogoControl : Control
    {
        public LogoControl()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            Size = new Size(48, 48);
            BackColor = Theme.Bg;
            TabStop = false;
            AccessibleName = "Логотип Автокликер";
            AccessibleRole = AccessibleRole.Graphic;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            float s = Math.Min(Width, Height) / 48f;

            using (GraphicsPath bg = Theme.RoundRect(0f, 0f, 48f * s, 48f * s, 14f * s))
            using (LinearGradientBrush brush = new LinearGradientBrush(
                new RectangleF(0f, 0f, 48f * s, 48f * s),
                Color.FromArgb(94, 161, 255),
                Color.FromArgb(91, 92, 244),
                55f))
            {
                g.FillPath(brush, bg);
            }

            using (SolidBrush sheen = new SolidBrush(Color.FromArgb(26, 255, 255, 255)))
            using (GraphicsPath sheenPath = Theme.RoundRect(4f * s, 3f * s, 40f * s, 18f * s, 11f * s))
            {
                g.FillPath(sheen, sheenPath);
            }

            PointF[] points = new PointF[]
            {
                new PointF(15.0f * s, 9.0f * s),
                new PointF(15.0f * s, 31.0f * s),
                new PointF(20.4f * s, 26.3f * s),
                new PointF(24.7f * s, 35.5f * s),
                new PointF(28.4f * s, 33.8f * s),
                new PointF(24.1f * s, 25.4f * s),
                new PointF(31.2f * s, 25.4f * s)
            };

            PointF[] shadow = new PointF[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                shadow[i] = new PointF(points[i].X + 1.1f * s, points[i].Y + 1.5f * s);
            }
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(72, 11, 23, 72)))
            {
                g.FillPolygon(shadowBrush, shadow);
            }
            using (SolidBrush white = new SolidBrush(Color.White))
            {
                g.FillPolygon(white, points);
            }

            using (Pen spark = new Pen(Color.FromArgb(255, 211, 108), 1.8f * s))
            {
                spark.StartCap = LineCap.Round;
                spark.EndCap = LineCap.Round;
                g.DrawLine(spark, 33.8f * s, 11.0f * s, 36.9f * s, 7.6f * s);
                g.DrawLine(spark, 37.3f * s, 15.8f * s, 41.3f * s, 15.5f * s);
                g.DrawLine(spark, 29.3f * s, 6.8f * s, 29.6f * s, 3.5f * s);
            }
        }
    }

    /// <summary>Small glowing status indicator.</summary>
    public sealed class LedDot : Control
    {
        private Color _color = Theme.Accent;

        public LedDot()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            Size = new Size(12, 12);
            BackColor = Theme.Card;
            TabStop = false;
            AccessibleRole = AccessibleRole.Graphic;
            AccessibleName = "Индикатор состояния";
        }

        public Color Color
        {
            get { return _color; }
            set
            {
                if (_color != value)
                {
                    _color = value;
                    Invalidate();
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            using (SolidBrush glow = new SolidBrush(Color.FromArgb(46, _color)))
            {
                g.FillEllipse(glow, 0f, 0f, Width, Height);
            }
            float inset = Math.Max(2f, Width * 0.27f);
            using (SolidBrush dot = new SolidBrush(_color))
            {
                g.FillEllipse(dot, inset, inset, Width - inset * 2f, Height - inset * 2f);
            }
        }
    }

    public enum ButtonIcon
    {
        None,
        Play,
        Stop,
        Pause,
        Resume
    }

    /// <summary>Owner-drawn rounded button with optional vector icon and hotkey hint.</summary>
    public sealed class RoundButton : Button
    {
        private bool _hover;
        private bool _pressed;
        private Color _fillColor1 = Theme.AccentHi;
        private Color _fillColor2 = Theme.AccentLo;
        private Color _hoverColor1 = Theme.AccentHi;
        private Color _hoverColor2 = Theme.Accent;
        private Color _pressedColor1 = Theme.AccentLo;
        private Color _pressedColor2 = Color.FromArgb(42, 95, 205);
        private Color _borderColor = Color.Empty;
        private int _borderWidth = 0;
        private Color _textColor = Color.White;
        private int _cornerRadius = 13;
        private ButtonIcon _icon = ButtonIcon.None;
        private string _hint = "";

        public RoundButton()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            AutoSize = false;
            Cursor = Cursors.Hand;
            TabStop = true;
            BackColor = Theme.Card;
            Font = Theme.FontButton;
        }

        public Color FillColor1 { get { return _fillColor1; } set { _fillColor1 = value; Invalidate(); } }
        public Color FillColor2 { get { return _fillColor2; } set { _fillColor2 = value; Invalidate(); } }
        public Color HoverColor1 { get { return _hoverColor1; } set { _hoverColor1 = value; Invalidate(); } }
        public Color HoverColor2 { get { return _hoverColor2; } set { _hoverColor2 = value; Invalidate(); } }
        public Color PressedColor1 { get { return _pressedColor1; } set { _pressedColor1 = value; Invalidate(); } }
        public Color PressedColor2 { get { return _pressedColor2; } set { _pressedColor2 = value; Invalidate(); } }
        public Color BorderColor { get { return _borderColor; } set { _borderColor = value; Invalidate(); } }
        public int BorderWidth { get { return _borderWidth; } set { _borderWidth = value; Invalidate(); } }
        public Color TextColor { get { return _textColor; } set { _textColor = value; Invalidate(); } }
        public int CornerRadius { get { return _cornerRadius; } set { _cornerRadius = value; Invalidate(); } }
        public ButtonIcon Icon { get { return _icon; } set { _icon = value; Invalidate(); } }
        public string Hint { get { return _hint; } set { _hint = value ?? ""; Invalidate(); } }

        public void ApplySecondaryStyle()
        {
            FillColor1 = Theme.SecondaryFill;
            FillColor2 = Theme.SecondaryFill;
            HoverColor1 = Theme.SecondaryFillHover;
            HoverColor2 = Theme.SecondaryFillHover;
            PressedColor1 = Theme.SecondaryFillPressed;
            PressedColor2 = Theme.SecondaryFillPressed;
            BorderColor = Theme.SecondaryBorder;
            BorderWidth = 1;
            TextColor = Color.FromArgb(218, 228, 244);
        }

        public void ApplyPrimaryStyle()
        {
            FillColor1 = Color.FromArgb(91, 151, 255);
            FillColor2 = Color.FromArgb(58, 123, 245);
            HoverColor1 = Color.FromArgb(111, 167, 255);
            HoverColor2 = Color.FromArgb(74, 139, 255);
            PressedColor1 = Color.FromArgb(70, 130, 242);
            PressedColor2 = Color.FromArgb(45, 101, 220);
            BorderColor = Color.Empty;
            BorderWidth = 0;
            TextColor = Color.White;
        }

        public void ApplyDangerStyle()
        {
            FillColor1 = Color.FromArgb(247, 103, 113);
            FillColor2 = Color.FromArgb(207, 61, 77);
            HoverColor1 = Color.FromArgb(255, 122, 130);
            HoverColor2 = Color.FromArgb(224, 77, 91);
            PressedColor1 = Color.FromArgb(222, 82, 95);
            PressedColor2 = Color.FromArgb(181, 49, 65);
            BorderColor = Color.Empty;
            BorderWidth = 0;
            TextColor = Color.White;
        }

        public void ApplySmallSecondaryStyle()
        {
            ApplySecondaryStyle();
            BorderColor = Color.FromArgb(45, 62, 95);
            BorderWidth = 1;
            TextColor = Color.FromArgb(204, 217, 237);
            CornerRadius = 8;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled)
            {
                _hover = false;
                _pressed = false;
            }
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        private static Color Mix(Color from, Color to, float amount)
        {
            return Theme.Blend(from, to, amount);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color c1;
            Color c2;
            Color border;
            Color text;
            if (!Enabled)
            {
                c1 = Mix(_fillColor1, Theme.Card, 0.80f);
                c2 = Mix(_fillColor2, Theme.Card, 0.80f);
                border = _borderWidth > 0 ? Mix(_borderColor, Theme.Card, 0.55f) : Color.Empty;
                text = Color.FromArgb(111, 127, 150);
            }
            else if (_pressed)
            {
                c1 = _pressedColor1;
                c2 = _pressedColor2;
                border = _borderColor;
                text = _textColor;
            }
            else if (_hover)
            {
                c1 = _hoverColor1;
                c2 = _hoverColor2;
                border = _borderColor;
                text = _textColor;
            }
            else
            {
                c1 = _fillColor1;
                c2 = _fillColor2;
                border = _borderColor;
                text = _textColor;
            }

            RectangleF rect = new RectangleF(0f, 0f, Width, Height);
            using (GraphicsPath path = Theme.RoundRect(0.5f, 0.5f, Width - 1f, Height - 1f, _cornerRadius))
            {
                if (c1 == c2)
                {
                    using (SolidBrush fill = new SolidBrush(c1))
                    {
                        g.FillPath(fill, path);
                    }
                }
                else
                {
                    using (LinearGradientBrush fill = new LinearGradientBrush(rect, c1, c2, 90f))
                    {
                        g.FillPath(fill, path);
                    }
                }
                if (_borderWidth > 0 && border != Color.Empty)
                {
                    using (Pen pen = new Pen(border, _borderWidth))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }

            int iconW = _icon == ButtonIcon.None ? 0 : 12;
            int gapAfterIcon = _icon == ButtonIcon.None ? 0 : 8;
            Size textSize = TextRenderer.MeasureText(
                g,
                Text,
                Font,
                Size.Empty,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            int hintW = 0;
            int gapBeforeHint = 0;
            const int hintH = 21;
            if (!string.IsNullOrEmpty(_hint))
            {
                Size hintSize = TextRenderer.MeasureText(
                    g,
                    _hint,
                    Theme.FontSmallMedium,
                    Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                hintW = hintSize.Width + 14;
                gapBeforeHint = 9;
            }
            int totalW = iconW + gapAfterIcon + textSize.Width + gapBeforeHint + hintW;
            int x = (int)Math.Round((Width - totalW) / 2f);
            int centerY = Height / 2;

            if (_icon != ButtonIcon.None)
            {
                DrawIcon(g, _icon, new RectangleF(x, centerY - 6f, 12f, 12f), text);
                x += iconW + gapAfterIcon;
            }

            Rectangle textRect = new Rectangle(x, 0, textSize.Width + 2, Height);
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                textRect,
                text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            x += textSize.Width;

            if (hintW > 0)
            {
                x += gapBeforeHint;
                Rectangle hintRect = new Rectangle(x, centerY - hintH / 2, hintW, hintH);
                int alpha = Enabled ? 42 : 20;
                using (GraphicsPath hintPath = Theme.RoundRect(hintRect.X, hintRect.Y, hintRect.Width, hintRect.Height, 6f))
                using (SolidBrush hintFill = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255)))
                {
                    g.FillPath(hintFill, hintPath);
                }
                Color hintText = Enabled ? Color.FromArgb(244, 248, 255) : Color.FromArgb(121, 138, 163);
                TextRenderer.DrawText(
                    g,
                    _hint,
                    Theme.FontSmallMedium,
                    hintRect,
                    hintText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }

            if (Focused && ShowFocusCues)
            {
                using (Pen focus = new Pen(Color.FromArgb(170, 255, 255, 255), 1f))
                {
                    focus.DashStyle = DashStyle.Dot;
                    using (GraphicsPath focusPath = Theme.RoundRect(3f, 3f, Width - 6f, Height - 6f, Math.Max(2f, _cornerRadius - 3f)))
                    {
                        g.DrawPath(focus, focusPath);
                    }
                }
            }
        }

        private static void DrawIcon(Graphics g, ButtonIcon icon, RectangleF r, Color color)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush brush = new SolidBrush(color))
            {
                if (icon == ButtonIcon.Play || icon == ButtonIcon.Resume)
                {
                    PointF[] tri = new PointF[]
                    {
                        new PointF(r.X + 1.5f, r.Y + 0.5f),
                        new PointF(r.X + r.Width, r.Y + r.Height / 2f),
                        new PointF(r.X + 1.5f, r.Y + r.Height - 0.5f)
                    };
                    g.FillPolygon(brush, tri);
                }
                else if (icon == ButtonIcon.Stop)
                {
                    using (GraphicsPath sq = Theme.RoundRect(r.X + 1f, r.Y + 1f, r.Width - 2f, r.Height - 2f, 2.4f))
                    {
                        g.FillPath(brush, sq);
                    }
                }
                else if (icon == ButtonIcon.Pause)
                {
                    using (GraphicsPath b1 = Theme.RoundRect(r.X + 1.5f, r.Y + 0.5f, 3.2f, r.Height - 1f, 1.2f))
                    using (GraphicsPath b2 = Theme.RoundRect(r.X + 7.3f, r.Y + 0.5f, 3.2f, r.Height - 1f, 1.2f))
                    {
                        g.FillPath(brush, b1);
                        g.FillPath(brush, b2);
                    }
                }
            }
        }
    }

    /// <summary>Segmented radio option: a normal RadioButton with fully custom painting.</summary>
    public sealed class SegmentButton : RadioButton
    {
        private bool _hover;

        public SegmentButton()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            AutoSize = false;
            Cursor = Cursors.Hand;
            BackColor = Theme.Field;
            Font = Theme.FontRadio;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            base.OnCheckedChanged(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            _hover = false;
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            Color c1;
            Color c2;
            Color text;
            if (Checked)
            {
                if (Enabled)
                {
                    c1 = Color.FromArgb(91, 150, 255);
                    c2 = Color.FromArgb(58, 121, 241);
                    text = Color.White;
                }
                else
                {
                    c1 = Color.FromArgb(40, 62, 101);
                    c2 = Color.FromArgb(34, 54, 89);
                    text = Color.FromArgb(158, 177, 207);
                }
            }
            else
            {
                if (!Enabled)
                {
                    c1 = Color.FromArgb(15, 22, 37);
                    c2 = c1;
                    text = Color.FromArgb(80, 94, 116);
                }
                else if (_hover)
                {
                    c1 = Color.FromArgb(27, 41, 67);
                    c2 = c1;
                    text = Color.FromArgb(228, 237, 250);
                }
                else
                {
                    c1 = Color.FromArgb(16, 24, 40);
                    c2 = c1;
                    text = Theme.TextSecondary;
                }
            }

            RectangleF rect = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
            using (GraphicsPath path = Theme.RoundRect(1f, 1f, Width - 2f, Height - 2f, 8f))
            {
                if (c1 == c2)
                {
                    using (SolidBrush fill = new SolidBrush(c1))
                    {
                        g.FillPath(fill, path);
                    }
                }
                else
                {
                    using (LinearGradientBrush fill = new LinearGradientBrush(rect, c1, c2, 90f))
                    {
                        g.FillPath(fill, path);
                    }
                }
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                ClientRectangle,
                text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            if (Focused && ShowFocusCues)
            {
                using (Pen focus = new Pen(Color.FromArgb(180, 255, 255, 255), 1f))
                {
                    focus.DashStyle = DashStyle.Dot;
                    using (GraphicsPath focusPath = Theme.RoundRect(3f, 3f, Width - 6f, Height - 6f, 6f))
                    {
                        g.DrawPath(focus, focusPath);
                    }
                }
            }
        }
    }

    /// <summary>CheckBox with a custom switch appearance; keeps native keyboard and UIA behaviour.</summary>
    public sealed class ToggleSwitch : CheckBox
    {
        private bool _hover;

        public ToggleSwitch()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            AutoSize = false;
            Appearance = Appearance.Normal;
            Cursor = Cursors.Hand;
            Font = Theme.FontToggle;
            BackColor = Theme.Card;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            base.OnCheckedChanged(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            _hover = false;
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            const int trackW = 38;
            const int trackH = 22;
            int tx = 1;
            int ty = (Height - trackH) / 2;

            Color track1;
            Color track2;
            Color trackBorder;
            if (Checked)
            {
                if (Enabled)
                {
                    track1 = Color.FromArgb(92, 151, 255);
                    track2 = Color.FromArgb(57, 120, 242);
                    trackBorder = Color.FromArgb(116, 166, 255);
                }
                else
                {
                    track1 = Color.FromArgb(42, 65, 105);
                    track2 = Color.FromArgb(36, 56, 92);
                    trackBorder = Color.FromArgb(53, 75, 112);
                }
            }
            else
            {
                if (Enabled)
                {
                    track1 = _hover ? Color.FromArgb(48, 63, 91) : Color.FromArgb(40, 54, 80);
                    track2 = track1;
                    trackBorder = _hover ? Color.FromArgb(71, 91, 128) : Color.FromArgb(58, 76, 108);
                }
                else
                {
                    track1 = Color.FromArgb(30, 39, 56);
                    track2 = track1;
                    trackBorder = Color.FromArgb(42, 53, 72);
                }
            }

            RectangleF trackRect = new RectangleF(tx, ty, trackW, trackH);
            using (GraphicsPath track = Theme.RoundRect(trackRect, trackH / 2f))
            {
                if (track1 == track2)
                {
                    using (SolidBrush fill = new SolidBrush(track1))
                    {
                        g.FillPath(fill, track);
                    }
                }
                else
                {
                    using (LinearGradientBrush fill = new LinearGradientBrush(trackRect, track1, track2, 90f))
                    {
                        g.FillPath(fill, track);
                    }
                }
                using (Pen pen = new Pen(trackBorder, 1f))
                {
                    g.DrawPath(pen, track);
                }
            }

            float thumbSize = 16f;
            float thumbX = Checked ? tx + trackW - 2f - thumbSize : tx + 2f;
            float thumbY = ty + (trackH - thumbSize) / 2f;
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(50, 0, 0, 0)))
            {
                g.FillEllipse(shadow, thumbX, thumbY + 1.2f, thumbSize, thumbSize);
            }
            using (SolidBrush thumb = new SolidBrush(!Enabled ? Color.FromArgb(151, 162, 181) : Color.FromArgb(248, 251, 255)))
            {
                g.FillEllipse(thumb, thumbX, thumbY, thumbSize, thumbSize);
            }

            Color labelColor;
            if (!Enabled)
            {
                labelColor = Color.FromArgb(96, 110, 133);
            }
            else
            {
                labelColor = _hover ? Color.White : Color.FromArgb(208, 220, 238);
            }

            Rectangle textRect = new Rectangle(48, 0, Math.Max(0, Width - 48), Height);
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                textRect,
                labelColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            if (Focused && ShowFocusCues)
            {
                ControlPaint.DrawFocusRectangle(g, new Rectangle(0, 0, Width - 1, Height - 1), Color.White, BackColor);
            }
        }
    }

    /// <summary>
    /// Rounded numeric input with a real TextBox inside. Supports digits, optional negative
    /// values, clamping on leave, mouse wheel and Up/Down stepping.
    /// </summary>
    public sealed class NumberField : Control
    {
        private readonly TextBox _box;
        private int _minValue = 0;
        private int _maxValue = 999;
        private int _step = 1;
        private bool _allowNegative;
        private string _prefix = "";
        private string _suffix = "";
        private bool _error;
        private bool _hover;
        private bool _suppress;

        public event EventHandler ValueChanged;

        public NumberField()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = Theme.Card;
            Font = Theme.FontNumber;
            Cursor = Cursors.IBeam;
            TabStop = false;
            AccessibleRole = AccessibleRole.Grouping;

            _box = new TextBox();
            _box.BorderStyle = BorderStyle.None;
            _box.AutoSize = false;
            _box.BackColor = Theme.Field;
            _box.ForeColor = Theme.Text;
            _box.Font = Font;
            _box.TextAlign = HorizontalAlignment.Left;
            _box.MaxLength = 12;
            _box.TabStop = true;
            _box.Text = "0";
            _box.ShortcutsEnabled = true;
            _box.MouseEnter += delegate { _hover = true; Invalidate(); };
            _box.MouseLeave += delegate { _hover = false; Invalidate(); };
            _box.Enter += delegate { Invalidate(); };
            _box.Leave += delegate
            {
                Normalize();
                Invalidate();
            };
            _box.TextChanged += BoxTextChanged;
            _box.KeyPress += BoxKeyPress;
            _box.KeyDown += BoxKeyDown;
            _box.MouseWheel += BoxMouseWheel;
            Controls.Add(_box);
        }

        public int MinValue { get { return _minValue; } set { _minValue = value; Invalidate(); } }
        public int MaxValue { get { return _maxValue; } set { _maxValue = value; Invalidate(); } }
        public int Step { get { return _step; } set { _step = Math.Max(1, value); } }
        public bool AllowNegative { get { return _allowNegative; } set { _allowNegative = value; Invalidate(); } }
        public bool Error { get { return _error; } set { if (_error != value) { _error = value; Invalidate(); } } }

        public string Prefix
        {
            get { return _prefix; }
            set { _prefix = value ?? ""; LayoutBox(); Invalidate(); }
        }

        public string Suffix
        {
            get { return _suffix; }
            set { _suffix = value ?? ""; LayoutBox(); Invalidate(); }
        }

        public string EditAccessibleName
        {
            set
            {
                _box.AccessibleName = value;
                AccessibleName = value;
            }
        }

        public int Value
        {
            get { return ParseClamped(_box.Text); }
            set { SetValue(value, true); }
        }

        public void SetValue(int value, bool fireEvent)
        {
            int clamped = Clamp(value);
            string text = clamped.ToString(CultureInfo.InvariantCulture);
            bool changed = _box.Text != text;
            if (changed)
            {
                _suppress = true;
                _box.Text = text;
                _suppress = false;
            }
            if (fireEvent || changed)
            {
                OnValueChanged();
            }
        }

        public void SetValue(int value)
        {
            SetValue(value, true);
        }

        public void Normalize()
        {
            int value = ParseClamped(_box.Text);
            string text = value.ToString(CultureInfo.InvariantCulture);
            bool changed = _box.Text != text;
            if (changed)
            {
                _suppress = true;
                _box.Text = text;
                _suppress = false;
            }
            if (changed)
            {
                OnValueChanged();
            }
        }

        public void FocusEdit()
        {
            if (!_box.Focused)
            {
                _box.Focus();
            }
            _box.SelectAll();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                FocusEdit();
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            _box.Enabled = Enabled;
            _box.ForeColor = Enabled ? Theme.Text : Color.FromArgb(101, 114, 136);
            Cursor = Enabled ? Cursors.IBeam : Cursors.Default;
            Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            if (_box != null)
            {
                _box.Font = Font;
                LayoutBox();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutBox();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            LayoutBox();
        }

        private int MeasureSmall(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }
            return TextRenderer.MeasureText(
                text,
                Theme.FontSmallMedium,
                Size.Empty,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
        }

        private void LayoutBox()
        {
            if (_box == null || Width <= 0 || Height <= 0)
            {
                return;
            }
            const int leftPad = 13;
            const int rightPad = 11;
            int prefixW = MeasureSmall(_prefix);
            int suffixW = MeasureSmall(_suffix);
            int left = leftPad + (prefixW > 0 ? prefixW + 7 : 0);
            int right = rightPad + (suffixW > 0 ? suffixW + 7 : 0);
            int boxHeight = Math.Min(30, Math.Max(20, Height - 10));
            _box.SetBounds(
                left,
                (Height - boxHeight) / 2,
                Math.Max(8, Width - left - right),
                boxHeight);
        }

        private static string Sanitize(string raw, bool allowNegative)
        {
            StringBuilder digits = new StringBuilder();
            bool negative = false;
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c >= '0' && c <= '9')
                {
                    if (digits.Length < 10)
                    {
                        digits.Append(c);
                    }
                }
                else if (c == '-' && allowNegative && i == 0 && !negative)
                {
                    negative = true;
                }
            }
            return (negative ? "-" : "") + digits.ToString();
        }

        private int Clamp(long value)
        {
            if (value < _minValue)
            {
                return _minValue;
            }
            if (value > _maxValue)
            {
                return _maxValue;
            }
            return (int)value;
        }

        private int ParseClamped(string raw)
        {
            string text = (raw ?? "").Trim();
            if (text.Length == 0 || text == "-")
            {
                return Clamp(0);
            }
            long value;
            if (!long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value))
            {
                return Clamp(0);
            }
            return Clamp(value);
        }

        private void BoxTextChanged(object sender, EventArgs e)
        {
            if (_suppress)
            {
                return;
            }
            string raw = _box.Text ?? "";
            string clean = Sanitize(raw, _allowNegative);
            if (clean != raw)
            {
                int removedBeforeCaret = Math.Max(0, _box.SelectionStart - clean.Length);
                _suppress = true;
                _box.Text = clean;
                _suppress = false;
                _box.SelectionStart = Math.Max(0, clean.Length - removedBeforeCaret);
            }
            OnValueChanged();
        }

        private void BoxKeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar))
            {
                return;
            }
            if (e.KeyChar >= '0' && e.KeyChar <= '9')
            {
                return;
            }
            if (e.KeyChar == '-' && _allowNegative && _box.SelectionStart == 0 && _box.Text.IndexOf('-') < 0)
            {
                return;
            }
            e.Handled = true;
        }

        private void BoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)
            {
                int delta = (e.KeyCode == Keys.Up ? 1 : -1) * _step * (e.Shift ? 10 : 1);
                SetValue(Value + delta, true);
                _box.SelectionStart = _box.Text.Length;
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                Normalize();
                _box.SelectAll();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void BoxMouseWheel(object sender, MouseEventArgs e)
        {
            AdjustByWheel(e.Delta);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            AdjustByWheel(e.Delta);
            base.OnMouseWheel(e);
        }

        private void AdjustByWheel(int delta)
        {
            if (!Enabled || delta == 0)
            {
                return;
            }
            int dir = delta > 0 ? 1 : -1;
            SetValue(Value + dir * _step * (ModifierKeys == Keys.Shift ? 10 : 1), true);
            _box.SelectionStart = _box.Text.Length;
        }

        private void OnValueChanged()
        {
            EventHandler handler = ValueChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            bool focused = _box != null && _box.Focused;
            Color border = Theme.FieldBorder;
            float borderWidth = 1.2f;
            if (_error)
            {
                border = Theme.Red;
                borderWidth = 1.6f;
            }
            else if (focused)
            {
                border = Theme.Accent;
                borderWidth = 1.6f;
            }
            else if (_hover && Enabled)
            {
                border = Theme.FieldHover;
                borderWidth = 1.4f;
            }

            using (GraphicsPath path = Theme.RoundRect(0.7f, 0.7f, Width - 1.4f, Height - 1.4f, 10f))
            {
                using (SolidBrush fill = new SolidBrush(Theme.Field))
                {
                    g.FillPath(fill, path);
                }
                using (Pen pen = new Pen(border, borderWidth))
                {
                    g.DrawPath(pen, path);
                }
            }

            Color unitColor = _error ? Color.FromArgb(226, 134, 138) : Theme.TextMuted;
            if (!Enabled)
            {
                unitColor = Color.FromArgb(82, 96, 118);
            }

            if (_prefix.Length > 0)
            {
                Rectangle prefixRect = new Rectangle(13, 0, MeasureSmall(_prefix) + 2, Height);
                TextRenderer.DrawText(
                    g,
                    _prefix,
                    Theme.FontSmallMedium,
                    prefixRect,
                    unitColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }

            if (_suffix.Length > 0)
            {
                int sw = MeasureSmall(_suffix);
                Rectangle suffixRect = new Rectangle(Width - 12 - sw, 0, sw + 2, Height);
                TextRenderer.DrawText(
                    g,
                    _suffix,
                    Theme.FontSmallMedium,
                    suffixRect,
                    unitColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _box.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>Rounded progress track with a moving highlight for unlimited sessions.</summary>
    public sealed class ProgressStrip : Control
    {
        private double _value;
        private double _phase;

        public ProgressStrip()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = Theme.Card;
            TabStop = false;
            AccessibleRole = AccessibleRole.ProgressBar;
            AccessibleName = "Прогресс выполнения";
            Height = 8;
        }

        /// <summary>0..1 for a progress bar, or a negative value for an animated indeterminate bar.</summary>
        public double Value
        {
            get { return _value; }
            set
            {
                double v = value < 0 ? -1 : Math.Min(1.0, value);
                if (Math.Abs(v - _value) > 0.0001)
                {
                    _value = v;
                    Invalidate();
                }
            }
        }

        public double Phase
        {
            get { return _phase; }
            set { _phase = value; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            if (Width <= 1 || Height <= 1)
            {
                return;
            }

            RectangleF trackRect = new RectangleF(0f, 0f, Width, Height);
            using (GraphicsPath track = Theme.RoundRect(trackRect, Height / 2f))
            {
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(30, 44, 68)))
                {
                    g.FillPath(fill, track);
                }
                using (Pen edge = new Pen(Color.FromArgb(40, 57, 84), 1f))
                {
                    g.DrawPath(edge, track);
                }

                GraphicsState state = g.Save();
                g.SetClip(track, CombineMode.Intersect);

                if (_value > 0.0001)
                {
                    float fillW = Math.Max(Height, (float)(Width * _value));
                    RectangleF fillRect = new RectangleF(0f, 0f, fillW, Height);
                    using (GraphicsPath fillPath = Theme.RoundRect(fillRect, Height / 2f))
                    using (LinearGradientBrush brush = new LinearGradientBrush(fillRect, Color.FromArgb(92, 152, 255), Color.FromArgb(124, 145, 255), 0f))
                    {
                        g.FillPath(brush, fillPath);
                    }
                }
                else if (_value < 0)
                {
                    float pillW = Math.Max(Height * 3f, Width * 0.36f);
                    float x = (float)(-pillW + (Width + pillW) * _phase);
                    RectangleF pillRect = new RectangleF(x, 0f, pillW, Height);
                    using (GraphicsPath pillPath = Theme.RoundRect(pillRect, Height / 2f))
                    using (LinearGradientBrush brush = new LinearGradientBrush(pillRect, Color.FromArgb(80, 140, 255), Color.FromArgb(137, 151, 255), 0f))
                    {
                        g.FillPath(brush, pillPath);
                    }
                }

                g.Restore(state);
            }
        }
    }
}
