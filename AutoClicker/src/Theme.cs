using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace AutoClicker
{
    /// <summary>Colours, fonts and drawing helpers shared by all custom-painted controls.</summary>
    internal static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(11, 16, 28);          // #0B101C
        public static readonly Color Card = Color.FromArgb(20, 28, 46);        // #141C2E
        public static readonly Color CardBorder = Color.FromArgb(35, 48, 73);  // #233049
        public static readonly Color Tile = Color.FromArgb(15, 23, 39);        // #0F1727
        public static readonly Color TileBorder = Color.FromArgb(39, 52, 77);  // #27344D
        public static readonly Color Field = Color.FromArgb(13, 20, 34);       // #0D1422
        public static readonly Color FieldBorder = Color.FromArgb(41, 55, 82); // #293752
        public static readonly Color FieldHover = Color.FromArgb(66, 88, 128);
        public static readonly Color Text = Color.FromArgb(243, 247, 252);
        public static readonly Color TextSecondary = Color.FromArgb(154, 168, 191);
        public static readonly Color TextMuted = Color.FromArgb(108, 124, 148);
        public static readonly Color Accent = Color.FromArgb(79, 141, 255);
        public static readonly Color AccentHi = Color.FromArgb(112, 166, 255);
        public static readonly Color AccentLo = Color.FromArgb(51, 112, 235);
        public static readonly Color Green = Color.FromArgb(65, 211, 158);
        public static readonly Color Amber = Color.FromArgb(255, 183, 90);
        public static readonly Color Red = Color.FromArgb(255, 111, 117);
        public static readonly Color DangerHi = Color.FromArgb(248, 98, 110);
        public static readonly Color DangerLo = Color.FromArgb(205, 57, 73);
        public static readonly Color SecondaryFill = Color.FromArgb(29, 41, 65);
        public static readonly Color SecondaryFillHover = Color.FromArgb(38, 55, 86);
        public static readonly Color SecondaryFillPressed = Color.FromArgb(21, 31, 51);
        public static readonly Color SecondaryBorder = Color.FromArgb(47, 64, 98);
        public static readonly Color KeyCapFill = Color.FromArgb(28, 40, 66);
        public static readonly Color KeyCapBorder = Color.FromArgb(49, 66, 99);
        public static readonly Color KeyCapText = Color.FromArgb(192, 207, 231);

        public static readonly Font FontTitle = new Font("Segoe UI Semibold", 20f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontSection = new Font("Segoe UI Semibold", 12f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontBody = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontBodyMedium = new Font("Segoe UI Semibold", 9f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontStatus = new Font("Segoe UI Semibold", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontSmall = new Font("Segoe UI", 8.25f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontSmallMedium = new Font("Segoe UI Semibold", 8.25f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontTiny = new Font("Segoe UI", 7.75f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontNumber = new Font("Segoe UI Semibold", 11.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontButton = new Font("Segoe UI Semibold", 10.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontButtonSmall = new Font("Segoe UI Semibold", 8.75f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontBigNumber = new Font("Segoe UI Semibold", 39f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontStatValue = new Font("Segoe UI Semibold", 13f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontRadio = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontToggle = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);

        public static GraphicsPath RoundRect(RectangleF rect, float radius)
        {
            return RoundRect(rect.X, rect.Y, rect.Width, rect.Height, radius);
        }

        public static GraphicsPath RoundRect(float x, float y, float w, float h, float radius)
        {
            var path = new GraphicsPath();
            if (w <= 0f || h <= 0f)
            {
                return path;
            }
            float r = Math.Min(radius, Math.Min(w, h) / 2f);
            if (r <= 0.01f)
            {
                path.AddRectangle(new RectangleF(x, y, w, h));
                return path;
            }
            float d = r * 2f;
            path.AddArc(x, y, d, d, 180f, 90f);
            path.AddArc(x + w - d, y, d, d, 270f, 90f);
            path.AddArc(x + w - d, y + h - d, d, d, 0f, 90f);
            path.AddArc(x, y + h - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static Color Blend(Color a, Color b, float amount)
        {
            if (amount < 0f) amount = 0f;
            if (amount > 1f) amount = 1f;
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * amount),
                (int)Math.Round(a.R + (b.R - a.R) * amount),
                (int)Math.Round(a.G + (b.G - a.G) * amount),
                (int)Math.Round(a.B + (b.B - a.B) * amount));
        }

        public static Color Alpha(Color color, int alpha)
        {
            return Color.FromArgb(alpha, color.R, color.G, color.B);
        }
    }
}
