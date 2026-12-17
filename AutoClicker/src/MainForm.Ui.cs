using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace AutoClicker
{
    public sealed partial class MainForm
    {
        private RoundedPanel _cardSettings;
        private RoundedPanel _cardControl;
        private RoundedPanel _cardHotkeys;
        private RoundedPanel _statusPill;
        private RoundedPanel _tileTime;
        private RoundedPanel _tileSpeed;
        private RoundedPanel _segButtons;
        private RoundedPanel _segType;
        private RoundedPanel _segTarget;

        private Label _lblTitle;
        private Label _lblSubtitle;
        private Label _lblPreview;
        private Label _lblInterval;
        private Label _lblJitter;
        private Label _lblJitterHint;
        private Label _lblMouseLabel;
        private Label _lblTypeLabel;
        private Label _lblRepeatLabel;
        private Label _lblPositionLabel;
        private Label _lblDelayHint;
        private Label _lblRestoreHint;
        private Label _lblFooterCaption;
        private Label _lblFooterRight;
        private Label _lblStatus;
        private Label _lblDoneCaption;
        private Label _lblDone;
        private Label _lblProgress;
        private Label _lblTimeCaption;
        private Label _lblTime;
        private Label _lblSpeedCaption;
        private Label _lblSpeed;
        private Label _lblTip;
        private Label[] _hotkeyDescLabels;
        private KeyCap[] _hotkeyKeyCaps;

        private ToggleSwitch _swTopMost;
        private ToggleSwitch _swLimit;
        private ToggleSwitch _swDelay;
        private ToggleSwitch _swRestore;

        private NumberField _numHours;
        private NumberField _numMinutes;
        private NumberField _numSeconds;
        private NumberField _numMillis;
        private NumberField _numJitter;
        private NumberField _numRepeat;
        private NumberField _numX;
        private NumberField _numY;
        private NumberField _numDelay;

        private SegmentButton _rbLeft;
        private SegmentButton _rbRight;
        private SegmentButton _rbMiddle;
        private SegmentButton _rbSingle;
        private SegmentButton _rbDouble;
        private SegmentButton _rbCursor;
        private SegmentButton _rbFixed;

        private RoundButton _btnPick;
        private RoundButton _btnPrimary;
        private RoundButton _btnPause;
        private RoundButton _btnReset;

        private ProgressStrip _progress;
        private LedDot _statusDot;
        private LogoControl _logo;

        private readonly Color _footerFill = Color.FromArgb(18, 26, 42);
        private readonly Color _footerBorder = Color.FromArgb(33, 45, 67);
        private bool _primaryIsDanger;
        private string _lastPrimaryText = "";
        private string _lastPauseText = "";

        private const TextFormatFlags NoPad = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;

        private static int MeasureText(string text, Font font)
        {
            return TextRenderer.MeasureText(text, font, Size.Empty, NoPad).Width;
        }

        private Label AddLabel(Control parent, string text, Font font, Color color, int x, int y, int w, int h, ContentAlignment align, Color backColor)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = font;
            label.ForeColor = color;
            label.BackColor = backColor;
            label.AutoSize = false;
            label.UseMnemonic = false;
            label.TextAlign = align;
            label.AutoEllipsis = false;
            label.TabStop = false;
            label.SetBounds(x, y, w, h);
            parent.Controls.Add(label);
            return label;
        }

        private NumberField AddNumberField(Control parent, int x, int y, int w, int h, string prefix, string suffix, int min, int max, int step, bool allowNegative, string accessibleName, Color backColor)
        {
            NumberField field = new NumberField();
            field.Prefix = prefix;
            field.Suffix = suffix;
            field.MinValue = min;
            field.MaxValue = max;
            field.Step = step;
            field.AllowNegative = allowNegative;
            field.BackColor = backColor;
            field.EditAccessibleName = accessibleName;
            field.SetBounds(x, y, w, h);
            parent.Controls.Add(field);
            return field;
        }

        private SegmentButton AddSegment(RoundedPanel container, string text, int x, int y, int w, int h, int tabIndex)
        {
            SegmentButton button = new SegmentButton();
            button.Text = text;
            button.BackColor = Theme.Field;
            button.TabIndex = tabIndex;
            button.SetBounds(x, y, w, h);
            container.Controls.Add(button);
            return button;
        }

        private void BuildUi()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Автокликер";
            ClientSize = new Size(1000, 760);
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.FontBody;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            ShowIcon = true;
            KeyPreview = true;
            DoubleBuffered = true;
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
            }

            _tips.InitialDelay = 350;
            _tips.ReshowDelay = 100;
            _tips.AutoPopDelay = 12000;
            _tips.ShowAlways = false;

            // ---------- Header ----------
            _logo = new LogoControl();
            _logo.Location = new Point(28, 22);
            _logo.Size = new Size(48, 48);
            Controls.Add(_logo);

            _lblTitle = AddLabel(this, "Автокликер", Theme.FontTitle, Theme.Text, 90, 16, 420, 38, ContentAlignment.MiddleLeft, Theme.Bg);
            _lblSubtitle = AddLabel(this, "Точные клики с гибкими правилами и глобальными горячими клавишами", Theme.FontBody, Theme.TextMuted, 92, 55, 640, 20, ContentAlignment.MiddleLeft, Theme.Bg);

            _swTopMost = new ToggleSwitch();
            _swTopMost.Text = "Поверх всех окон";
            _swTopMost.BackColor = Theme.Bg;
            _swTopMost.Font = Theme.FontToggle;
            _swTopMost.SetBounds(780, 32, 192, 28);
            _swTopMost.AccessibleName = "Поверх всех окон";
            Controls.Add(_swTopMost);
            _tips.SetToolTip(_swTopMost, "Окно автокликера останется поверх других окон.");

            // ---------- Left card: settings ----------
            _cardSettings = new RoundedPanel();
            _cardSettings.CornerRadius = 20;
            _cardSettings.FillColor = Theme.Card;
            _cardSettings.BorderColor = Theme.CardBorder;
            _cardSettings.SetBounds(28, 96, 620, 560);
            Controls.Add(_cardSettings);

            AddLabel(_cardSettings, "Параметры клика", Theme.FontSection, Theme.Text, 26, 21, 300, 26, ContentAlignment.MiddleLeft, Theme.Card);
            _lblPreview = AddLabel(_cardSettings, "≈ 10 кликов/с", Theme.FontBodyMedium, Theme.Accent, 326, 21, 268, 26, ContentAlignment.MiddleRight, Theme.Card);

            _lblInterval = AddLabel(_cardSettings, "Интервал между кликами", Theme.FontBody, Theme.TextSecondary, 26, 59, 360, 18, ContentAlignment.MiddleLeft, Theme.Card);
            _numHours = AddNumberField(_cardSettings, 26, 84, 134, 46, "", "ч", 0, 23, 1, false, "Часы интервала", Theme.Card);
            _numMinutes = AddNumberField(_cardSettings, 170, 84, 134, 46, "", "м", 0, 59, 1, false, "Минуты интервала", Theme.Card);
            _numSeconds = AddNumberField(_cardSettings, 314, 84, 134, 46, "", "с", 0, 59, 1, false, "Секунды интервала", Theme.Card);
            _numMillis = AddNumberField(_cardSettings, 458, 84, 136, 46, "", "мс", 0, 999, 1, false, "Миллисекунды интервала", Theme.Card);
            _tips.SetToolTip(_numMillis, "Минимальный интервал — 1 мс. Например: 0 ч 0 м 0 с 100 мс = 10 кликов в секунду.");

            _lblJitter = AddLabel(_cardSettings, "Случайный разброс интервала", Theme.FontBody, Theme.TextSecondary, 26, 145, 360, 18, ContentAlignment.MiddleLeft, Theme.Card);
            _numJitter = AddNumberField(_cardSettings, 26, 168, 156, 42, "", "мс", 0, 60000, 5, false, "Случайный разброс, миллисекунды", Theme.Card);
            _lblJitterHint = AddLabel(_cardSettings, "Каждый интервал отклоняется на случайную величину.\r\n0 — выключено.", Theme.FontSmall, Theme.TextMuted, 198, 168, 396, 42, ContentAlignment.MiddleLeft, Theme.Card);
            _tips.SetToolTip(_numJitter, "Например, при интервале 100 мс и разбросе 20 мс задержка будет случайной в диапазоне 80–120 мс. Интервал не опускается ниже 1 мс.");

            _lblMouseLabel = AddLabel(_cardSettings, "Кнопка мыши", Theme.FontBody, Theme.TextSecondary, 26, 225, 300, 18, ContentAlignment.MiddleLeft, Theme.Card);
            _lblTypeLabel = AddLabel(_cardSettings, "Тип клика", Theme.FontBody, Theme.TextSecondary, 370, 225, 224, 18, ContentAlignment.MiddleLeft, Theme.Card);

            _segButtons = new RoundedPanel();
            _segButtons.CornerRadius = 11;
            _segButtons.FillColor = Theme.Field;
            _segButtons.BorderColor = Theme.FieldBorder;
            _segButtons.SetBounds(26, 248, 326, 42);
            _cardSettings.Controls.Add(_segButtons);
            _rbLeft = AddSegment(_segButtons, "Левая", 4, 4, 103, 34, 0);
            _rbRight = AddSegment(_segButtons, "Правая", 111, 4, 103, 34, 1);
            _rbMiddle = AddSegment(_segButtons, "Средняя", 218, 4, 103, 34, 2);
            _rbLeft.Checked = true;
            _tips.SetToolTip(_rbLeft, "Левая кнопка мыши.");
            _tips.SetToolTip(_rbRight, "Правая кнопка мыши.");
            _tips.SetToolTip(_rbMiddle, "Средняя кнопка мыши.");

            _segType = new RoundedPanel();
            _segType.CornerRadius = 11;
            _segType.FillColor = Theme.Field;
            _segType.BorderColor = Theme.FieldBorder;
            _segType.SetBounds(370, 248, 224, 42);
            _cardSettings.Controls.Add(_segType);
            _rbSingle = AddSegment(_segType, "Одинарный", 4, 4, 106, 34, 0);
            _rbDouble = AddSegment(_segType, "Двойной", 114, 4, 106, 34, 1);
            _rbSingle.Checked = true;
            _tips.SetToolTip(_rbSingle, "Один клик за повтор.");
            _tips.SetToolTip(_rbDouble, "Пара кликов с короткой паузой 40 мс за один повтор.");

            _lblRepeatLabel = AddLabel(_cardSettings, "Повторение", Theme.FontBody, Theme.TextSecondary, 26, 305, 300, 18, ContentAlignment.MiddleLeft, Theme.Card);
            _swLimit = new ToggleSwitch();
            _swLimit.Text = "Ограничить число кликов";
            _swLimit.BackColor = Theme.Card;
            _swLimit.Font = Theme.FontToggle;
            _swLimit.SetBounds(26, 333, 282, 28);
            _cardSettings.Controls.Add(_swLimit);
            _tips.SetToolTip(_swLimit, "Выключено — клики идут до нажатия «Стоп». Включите, чтобы задать точное число повторов.");
            _numRepeat = AddNumberField(_cardSettings, 438, 327, 156, 42, "", "раз", 1, 1000000000, 1, false, "Количество повторов", Theme.Card);
            _tips.SetToolTip(_numRepeat, "Сколько раз повторить действие. При двойном клике один повтор — это пара кликов.");

            _lblPositionLabel = AddLabel(_cardSettings, "Позиция клика", Theme.FontBody, Theme.TextSecondary, 26, 385, 260, 18, ContentAlignment.MiddleLeft, Theme.Card);
            _btnPick = new RoundButton();
            _btnPick.Text = "Выбрать (F7)";
            _btnPick.Font = Theme.FontButtonSmall;
            _btnPick.Icon = ButtonIcon.None;
            _btnPick.Hint = "";
            _btnPick.CornerRadius = 8;
            _btnPick.BackColor = Theme.Card;
            _btnPick.ApplySmallSecondaryStyle();
            _btnPick.SetBounds(466, 378, 128, 28);
            _btnPick.AccessibleName = "Выбрать точку (F7)";
            _cardSettings.Controls.Add(_btnPick);
            _tips.SetToolTip(_btnPick, "После нажатия будет 3 секунды, чтобы навести курсор на нужную точку. F7 выбирает точку сразу, Esc — отмена.");

            _segTarget = new RoundedPanel();
            _segTarget.CornerRadius = 11;
            _segTarget.FillColor = Theme.Field;
            _segTarget.BorderColor = Theme.FieldBorder;
            _segTarget.SetBounds(26, 416, 282, 42);
            _cardSettings.Controls.Add(_segTarget);
            _rbCursor = AddSegment(_segTarget, "Текущий курсор", 4, 4, 135, 34, 0);
            _rbFixed = AddSegment(_segTarget, "Фиксированная точка", 143, 4, 135, 34, 1);
            _rbCursor.Checked = true;
            _tips.SetToolTip(_rbCursor, "Кликать там, где в этот момент находится курсор.");
            _tips.SetToolTip(_rbFixed, "Кликать в заданных координатах X, Y.");

            _numX = AddNumberField(_cardSettings, 318, 416, 134, 42, "X", "", -100000, 100000, 1, true, "Координата X", Theme.Card);
            _numY = AddNumberField(_cardSettings, 462, 416, 132, 42, "Y", "", -100000, 100000, 1, true, "Координата Y", Theme.Card);
            _tips.SetToolTip(_numX, "Координата X фиксированной точки в пикселях рабочего стола.");
            _tips.SetToolTip(_numY, "Координата Y фиксированной точки в пикселях рабочего стола.");

            _swDelay = new ToggleSwitch();
            _swDelay.Text = "Задержка старта";
            _swDelay.BackColor = Theme.Card;
            _swDelay.Font = Theme.FontToggle;
            _swDelay.SetBounds(26, 477, 170, 28);
            _cardSettings.Controls.Add(_swDelay);
            _tips.SetToolTip(_swDelay, "Отсчёт перед первым кликом — успейте навести курсор на цель.");
            _numDelay = AddNumberField(_cardSettings, 202, 468, 84, 42, "", "с", 0, 60, 1, false, "Задержка старта, секунды", Theme.Card);
            _tips.SetToolTip(_numDelay, "Сколько секунд отсчитывать перед первым кликом (0–60).");

            _swRestore = new ToggleSwitch();
            _swRestore.Text = "Возвращать курсор";
            _swRestore.BackColor = Theme.Card;
            _swRestore.Font = Theme.FontToggle;
            _swRestore.SetBounds(320, 477, 274, 28);
            _cardSettings.Controls.Add(_swRestore);
            _tips.SetToolTip(_swRestore, "После каждого клика в фиксированной точке возвращать курсор туда, где он был раньше.");

            _lblDelayHint = AddLabel(_cardSettings, "Отсчёт перед первым кликом", Theme.FontSmall, Theme.TextMuted, 26, 518, 250, 18, ContentAlignment.MiddleLeft, Theme.Card);
            _lblRestoreHint = AddLabel(_cardSettings, "Вернуть мышь на место после клика", Theme.FontSmall, Theme.TextMuted, 320, 518, 274, 18, ContentAlignment.MiddleLeft, Theme.Card);

            // ---------- Right card: control & stats ----------
            _cardControl = new RoundedPanel();
            _cardControl.CornerRadius = 20;
            _cardControl.FillColor = Theme.Card;
            _cardControl.BorderColor = Theme.CardBorder;
            _cardControl.SetBounds(668, 96, 304, 560);
            Controls.Add(_cardControl);

            AddLabel(_cardControl, "Управление", Theme.FontSection, Theme.Text, 24, 21, 256, 26, ContentAlignment.MiddleLeft, Theme.Card);

            Color initialStatusFill = Color.FromArgb(20, 34, 58);
            _statusPill = new RoundedPanel();
            _statusPill.CornerRadius = 14;
            _statusPill.FillColor = initialStatusFill;
            _statusPill.BorderColor = Color.FromArgb(42, 66, 105);
            _statusPill.SetBounds(24, 62, 256, 54);
            _cardControl.Controls.Add(_statusPill);
            _statusDot = new LedDot();
            _statusDot.BackColor = initialStatusFill;
            _statusDot.Color = Theme.Accent;
            _statusDot.SetBounds(16, 21, 12, 12);
            _statusPill.Controls.Add(_statusDot);
            _lblStatus = AddLabel(_statusPill, "Готов к работе", Theme.FontStatus, Color.FromArgb(214, 228, 251), 38, 8, 206, 38, ContentAlignment.MiddleLeft, initialStatusFill);
            _lblStatus.AutoEllipsis = true;

            _lblDoneCaption = AddLabel(_cardControl, "ВЫПОЛНЕНО КЛИКОВ", Theme.FontSmallMedium, Theme.TextMuted, 24, 141, 256, 18, ContentAlignment.MiddleCenter, Theme.Card);
            _lblDone = AddLabel(_cardControl, "0", Theme.FontBigNumber, Theme.Text, 24, 157, 256, 74, ContentAlignment.MiddleCenter, Theme.Card);

            _progress = new ProgressStrip();
            _progress.BackColor = Theme.Card;
            _progress.SetBounds(24, 244, 256, 8);
            _cardControl.Controls.Add(_progress);
            _lblProgress = AddLabel(_cardControl, "Без ограничения — жмите «Стоп»", Theme.FontSmall, Theme.TextMuted, 24, 259, 256, 18, ContentAlignment.MiddleCenter, Theme.Card);

            _tileTime = new RoundedPanel();
            _tileTime.CornerRadius = 12;
            _tileTime.FillColor = Theme.Tile;
            _tileTime.BorderColor = Theme.TileBorder;
            _tileTime.SetBounds(24, 291, 124, 80);
            _cardControl.Controls.Add(_tileTime);
            _lblTimeCaption = AddLabel(_tileTime, "ВРЕМЯ", Theme.FontSmallMedium, Theme.TextMuted, 12, 10, 100, 16, ContentAlignment.MiddleLeft, Theme.Tile);
            _lblTime = AddLabel(_tileTime, "0,00 с", Theme.FontStatValue, Theme.Text, 12, 32, 102, 32, ContentAlignment.MiddleLeft, Theme.Tile);

            _tileSpeed = new RoundedPanel();
            _tileSpeed.CornerRadius = 12;
            _tileSpeed.FillColor = Theme.Tile;
            _tileSpeed.BorderColor = Theme.TileBorder;
            _tileSpeed.SetBounds(156, 291, 124, 80);
            _cardControl.Controls.Add(_tileSpeed);
            _lblSpeedCaption = AddLabel(_tileSpeed, "СКОРОСТЬ", Theme.FontSmallMedium, Theme.TextMuted, 12, 10, 100, 16, ContentAlignment.MiddleLeft, Theme.Tile);
            _lblSpeed = AddLabel(_tileSpeed, "—", Theme.FontStatValue, Theme.Text, 12, 32, 102, 32, ContentAlignment.MiddleLeft, Theme.Tile);

            _btnPrimary = new RoundButton();
            _btnPrimary.Text = "Старт";
            _btnPrimary.Icon = ButtonIcon.Play;
            _btnPrimary.Hint = "F6";
            _btnPrimary.Font = Theme.FontButton;
            _btnPrimary.CornerRadius = 14;
            _btnPrimary.BackColor = Theme.Card;
            _btnPrimary.ApplyPrimaryStyle();
            _btnPrimary.SetBounds(24, 393, 256, 56);
            _cardControl.Controls.Add(_btnPrimary);
            _tips.SetToolTip(_btnPrimary, "Запуск и остановка. Глобальная клавиша F6.");

            _btnPause = new RoundButton();
            _btnPause.Text = "Пауза";
            _btnPause.Icon = ButtonIcon.Pause;
            _btnPause.Hint = "F9";
            _btnPause.Font = Theme.FontButtonSmall;
            _btnPause.CornerRadius = 11;
            _btnPause.BackColor = Theme.Card;
            _btnPause.ApplySecondaryStyle();
            _btnPause.SetBounds(24, 461, 136, 44);
            _cardControl.Controls.Add(_btnPause);
            _tips.SetToolTip(_btnPause, "Пауза и продолжение. Таймер на паузе останавливается. Глобальная клавиша F9.");

            _btnReset = new RoundButton();
            _btnReset.Text = "Сброс";
            _btnReset.Icon = ButtonIcon.None;
            _btnReset.Hint = "";
            _btnReset.Font = Theme.FontButtonSmall;
            _btnReset.CornerRadius = 11;
            _btnReset.BackColor = Theme.Card;
            _btnReset.ApplySecondaryStyle();
            _btnReset.SetBounds(168, 461, 112, 44);
            _cardControl.Controls.Add(_btnReset);
            _tips.SetToolTip(_btnReset, "Сбросить счётчики, прогресс и сообщение о результате. Настройки не изменяются.");

            _lblTip = AddLabel(_cardControl, "F8 — аварийная остановка в любой момент", Theme.FontSmall, Theme.TextMuted, 24, 519, 256, 18, ContentAlignment.MiddleCenter, Theme.Card);

            // ---------- Footer: hotkeys ----------
            _cardHotkeys = new RoundedPanel();
            _cardHotkeys.CornerRadius = 16;
            _cardHotkeys.FillColor = _footerFill;
            _cardHotkeys.BorderColor = _footerBorder;
            _cardHotkeys.SetBounds(28, 674, 944, 62);
            Controls.Add(_cardHotkeys);

            _lblFooterCaption = AddLabel(_cardHotkeys, "ГОРЯЧИЕ КЛАВИШИ", Theme.FontSmallMedium, Theme.TextMuted, 24, 0, 140, 62, ContentAlignment.MiddleLeft, _footerFill);
            string[] keyTexts = new string[] { "F6", "F7", "F8", "F9" };
            string[] descriptions = new string[] { "Старт / Стоп", "Взять точку", "Аварийный стоп", "Пауза / продолжить" };
            _hotkeyKeyCaps = new KeyCap[4];
            _hotkeyDescLabels = new Label[4];
            for (int i = 0; i < 4; i++)
            {
                KeyCap cap = new KeyCap();
                cap.Text = keyTexts[i];
                cap.BackColor = _footerFill;
                _cardHotkeys.Controls.Add(cap);
                _hotkeyKeyCaps[i] = cap;

                Label desc = AddLabel(_cardHotkeys, descriptions[i], Theme.FontSmall, Color.FromArgb(174, 188, 209), 0, 0, 100, 62, ContentAlignment.MiddleLeft, _footerFill);
                _hotkeyDescLabels[i] = desc;
            }
            _lblFooterRight = AddLabel(_cardHotkeys, "Настройки сохраняются автоматически", Theme.FontSmall, Theme.TextMuted, 0, 0, 224, 62, ContentAlignment.MiddleRight, _footerFill);
            _lblFooterRight.AutoEllipsis = true;
            LayoutFooter();

            WireEvents();
            ResumeLayout(true);
        }

        private void LayoutFooter()
        {
            if (_cardHotkeys == null || _hotkeyKeyCaps == null)
            {
                return;
            }
            const int pad = 24;
            const int keyW = 32;
            const int keyH = 24;
            const int keyGap = 8;
            const int rightW = 232;
            int h = _cardHotkeys.Height;
            int captionW = MeasureText(_lblFooterCaption.Text, _lblFooterCaption.Font);
            _lblFooterCaption.SetBounds(pad, 0, captionW + 2, h);
            int x = pad + captionW + 16;
            int rightX = _cardHotkeys.Width - pad - rightW;
            int gap = 14;
            int[] widths = new int[4];
            int itemsWidth = 0;
            for (int i = 0; i < 4; i++)
            {
                widths[i] = keyW + keyGap + MeasureText(_hotkeyDescLabels[i].Text, _hotkeyDescLabels[i].Font);
                itemsWidth += widths[i];
            }
            int available = rightX - 14 - x;
            int gapsTotal = itemsWidth + gap * 3;
            if (gapsTotal > available)
            {
                int gapRoom = available - itemsWidth;
                gap = Math.Max(4, gapRoom / 3);
            }
            for (int i = 0; i < 4; i++)
            {
                _hotkeyKeyCaps[i].SetBounds(x, (h - keyH) / 2, keyW, keyH);
                _hotkeyDescLabels[i].SetBounds(x + keyW + keyGap, 0, widths[i] - keyW - keyGap + 2, h);
                x += widths[i] + gap;
            }
            _lblFooterRight.SetBounds(rightX, 0, rightW, h);
        }

        private void WireEvents()
        {
            _numHours.ValueChanged += OnSettingChanged;
            _numMinutes.ValueChanged += OnSettingChanged;
            _numSeconds.ValueChanged += OnSettingChanged;
            _numMillis.ValueChanged += OnSettingChanged;
            _numJitter.ValueChanged += OnSettingChanged;
            _numRepeat.ValueChanged += OnSettingChanged;
            _numX.ValueChanged += OnSettingChanged;
            _numY.ValueChanged += OnSettingChanged;
            _numDelay.ValueChanged += OnSettingChanged;

            _rbLeft.CheckedChanged += OnSettingChanged;
            _rbRight.CheckedChanged += OnSettingChanged;
            _rbMiddle.CheckedChanged += OnSettingChanged;
            _rbSingle.CheckedChanged += OnSettingChanged;
            _rbDouble.CheckedChanged += OnSettingChanged;
            _rbCursor.CheckedChanged += OnSettingChanged;
            _rbFixed.CheckedChanged += OnSettingChanged;

            _swLimit.CheckedChanged += OnSettingChanged;
            _swDelay.CheckedChanged += OnSettingChanged;
            _swRestore.CheckedChanged += OnSettingChanged;
            _swTopMost.CheckedChanged += TopMostChanged;

            _btnPick.Click += delegate { OnPickButton(); };
            _btnPrimary.Click += delegate { OnPrimaryButton(); };
            _btnPause.Click += delegate { OnPauseButton(); };
            _btnReset.Click += delegate { OnResetButton(); };
        }

        private void ApplySettingsToUi(AppSettings s)
        {
            _numHours.SetValue(s.Hours);
            _numMinutes.SetValue(s.Minutes);
            _numSeconds.SetValue(s.Seconds);
            _numMillis.SetValue(s.Milliseconds);
            _numJitter.SetValue(s.JitterMs);
            _numRepeat.SetValue(s.RepeatCount);
            _numX.SetValue(s.X);
            _numY.SetValue(s.Y);
            _numDelay.SetValue(s.StartDelaySeconds);

            _rbLeft.Checked = s.Button == MouseButtonOption.Left;
            _rbRight.Checked = s.Button == MouseButtonOption.Right;
            _rbMiddle.Checked = s.Button == MouseButtonOption.Middle;
            _rbSingle.Checked = s.ClickType == ClickKind.Single;
            _rbDouble.Checked = s.ClickType == ClickKind.Double;
            _rbCursor.Checked = s.Target == TargetOption.Cursor;
            _rbFixed.Checked = s.Target == TargetOption.Fixed;

            _swLimit.Checked = !s.Infinite;
            _swDelay.Checked = s.StartDelayEnabled;
            _swRestore.Checked = s.RestoreCursor;
            _swTopMost.Checked = s.TopMost;
            TopMost = s.TopMost;
        }

        private AppSettings ReadSettingsFromUi()
        {
            AppSettings s = new AppSettings();
            s.Hours = _numHours.Value;
            s.Minutes = _numMinutes.Value;
            s.Seconds = _numSeconds.Value;
            s.Milliseconds = _numMillis.Value;
            s.JitterMs = _numJitter.Value;
            s.Button = _rbRight.Checked ? MouseButtonOption.Right : (_rbMiddle.Checked ? MouseButtonOption.Middle : MouseButtonOption.Left);
            s.ClickType = _rbDouble.Checked ? ClickKind.Double : ClickKind.Single;
            s.Infinite = !_swLimit.Checked;
            s.RepeatCount = _numRepeat.Value;
            s.Target = _rbFixed.Checked ? TargetOption.Fixed : TargetOption.Cursor;
            s.X = _numX.Value;
            s.Y = _numY.Value;
            s.StartDelayEnabled = _swDelay.Checked;
            s.StartDelaySeconds = _numDelay.Value;
            s.RestoreCursor = _swRestore.Checked;
            s.TopMost = _swTopMost.Checked;
            return s;
        }

        private long CurrentIntervalMs()
        {
            return (long)_numHours.Value * 3600000L
                + (long)_numMinutes.Value * 60000L
                + (long)_numSeconds.Value * 1000L
                + _numMillis.Value;
        }

        private void UpdatePreview()
        {
            if (_lblPreview == null)
            {
                return;
            }
            long interval = CurrentIntervalMs();
            if (interval < 1)
            {
                _lblPreview.Text = "Интервал не задан";
                _lblPreview.ForeColor = Theme.Amber;
                return;
            }
            double perAction = _rbDouble.Checked ? 2.0 : 1.0;
            double cps = 1000.0 / interval * perAction;
            string formatted;
            if (cps < 0.1)
            {
                formatted = "≈ < 0,1 кликов/с";
            }
            else if (cps < 100.0)
            {
                formatted = "≈ " + cps.ToString("0.#", Culture) + " кликов/с";
            }
            else
            {
                formatted = "≈ " + cps.ToString("0", Culture) + " кликов/с";
            }
            _lblPreview.Text = formatted;
            _lblPreview.ForeColor = Theme.Accent;
        }

        private static void SetEnabledSafe(Control control, bool enabled)
        {
            if (control != null && control.Enabled != enabled)
            {
                control.Enabled = enabled;
            }
        }

        private void ApplySettingsEnabledState(bool editable)
        {
            SetEnabledSafe(_numHours, editable);
            SetEnabledSafe(_numMinutes, editable);
            SetEnabledSafe(_numSeconds, editable);
            SetEnabledSafe(_numMillis, editable);
            SetEnabledSafe(_numJitter, editable);
            SetEnabledSafe(_rbLeft, editable);
            SetEnabledSafe(_rbRight, editable);
            SetEnabledSafe(_rbMiddle, editable);
            SetEnabledSafe(_rbSingle, editable);
            SetEnabledSafe(_rbDouble, editable);
            SetEnabledSafe(_swLimit, editable);
            SetEnabledSafe(_numRepeat, editable && _swLimit.Checked);
            SetEnabledSafe(_rbCursor, editable);
            SetEnabledSafe(_rbFixed, editable);
            bool fixedTarget = _rbFixed.Checked;
            SetEnabledSafe(_numX, editable && fixedTarget);
            SetEnabledSafe(_numY, editable && fixedTarget);
            SetEnabledSafe(_swDelay, editable);
            SetEnabledSafe(_numDelay, editable && _swDelay.Checked);
            SetEnabledSafe(_swRestore, editable && fixedTarget);
        }
    }
}
