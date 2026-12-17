using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace AutoClicker
{
    public sealed partial class MainForm : Form
    {
        private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("ru-RU");
        private const int HotkeyStartId = 0x4101;
        private const int HotkeyPickId = 0x4102;
        private const int HotkeyStopId = 0x4103;
        private const int HotkeyPauseId = 0x4104;
        private static readonly Keys[] HotkeyKeys = new Keys[] { Keys.F6, Keys.F7, Keys.F8, Keys.F9 };
        private static readonly string[] HotkeyNames = new string[] { "F6", "F7", "F8", "F9" };
        private const int PickDurationMs = 3000;

        private readonly string _settingsPath;
        private readonly ClickEngine _engine = new ClickEngine();
        private readonly Timer _uiTimer = new Timer();
        private readonly Timer _saveTimer = new Timer();
        private readonly bool[] _hotkeyRegistered = new bool[4];
        private readonly long[] _lastHotkeyHandledAt = new long[4];
        private readonly ToolTip _tips = new ToolTip();

        private AppSettings _settings;
        private bool _loading;
        private bool _picking;
        private Stopwatch _pickWatch;
        private string _validationMessage;
        private NumberField _invalidField;
        private string _idleNotice;
        private long _idleNoticeUntil;
        private bool _saveError;
        private bool _hotkeysActive;
        private bool _closing;
        private string _statusKey = "";

        public MainForm(string settingsPath)
        {
            _settingsPath = settingsPath;
            _settings = AppSettings.Load(_settingsPath);
            _loading = true;
            BuildUi();
            ApplySettingsToUi(_settings);
            _loading = false;

            _uiTimer.Interval = 40;
            _uiTimer.Tick += OnUiTimer;
            _saveTimer.Interval = 500;
            _saveTimer.Tick += OnSaveTimer;
            _uiTimer.Start();

            UpdatePreview();
            RefreshRuntimeUi();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyWindowChrome();
            RegisterHotKeys();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            UnregisterHotKeys();
            base.OnHandleDestroyed(e);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _closing = true;
            _uiTimer.Stop();
            _saveTimer.Stop();
            _picking = false;
            _engine.Stop();
            _engine.WaitForIdle(1200);
            SaveSettingsNow();
            UnregisterHotKeys();
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _uiTimer.Dispose();
            _saveTimer.Dispose();
            _tips.Dispose();
            base.OnFormClosed(e);
        }

        private void ApplyWindowChrome()
        {
            try
            {
                int dark = 1;
                Native.DwmSetWindowAttribute(Handle, 20, ref dark, 4);
                Native.DwmSetWindowAttribute(Handle, 19, ref dark, 4);
                // Match the native caption to the app background on Windows 11.
                int caption = 0x001C100B; // COLORREF: #0B101C
                Native.DwmSetWindowAttribute(Handle, 35, ref caption, 4);
                int captionText = 0x00FCF7F3; // COLORREF: #F3F7FC
                Native.DwmSetWindowAttribute(Handle, 36, ref captionText, 4);
                int border = 0x002E1C14; // COLORREF: #141C2E
                Native.DwmSetWindowAttribute(Handle, 34, ref border, 4);
            }
            catch
            {
                // DWM attributes are cosmetic and unavailable on older Windows versions.
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                int index = id - HotkeyStartId;
                if (index >= 0 && index < 4)
                {
                    HandleHotkey(index);
                    return;
                }
            }
            base.WndProc(ref m);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (_picking && e.KeyCode == Keys.Escape)
            {
                CancelPick();
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }

            int index = -1;
            if (e.KeyCode == Keys.F6) index = 0;
            else if (e.KeyCode == Keys.F7) index = 1;
            else if (e.KeyCode == Keys.F8) index = 2;
            else if (e.KeyCode == Keys.F9) index = 3;

            if (index >= 0)
            {
                // Works when this window has focus even if the global hotkey is
                // already owned by another program. A WM_HOTKEY delivered for the
                // same press is de-duplicated in HandleHotkey.
                HandleHotkey(index);
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }
            base.OnKeyDown(e);
        }

        private void RegisterHotKeys()
        {
            if (!IsHandleCreated || _hotkeysActive)
            {
                return;
            }
            _hotkeysActive = true;
            for (int i = 0; i < 4; i++)
            {
                _hotkeyRegistered[i] = Native.RegisterHotKey(
                    Handle,
                    HotkeyStartId + i,
                    Native.MOD_NOREPEAT,
                    (uint)HotkeyKeys[i]);
            }
            UpdateHotkeyFooter();
        }

        private void UnregisterHotKeys()
        {
            if (!_hotkeysActive)
            {
                return;
            }
            for (int i = 0; i < 4; i++)
            {
                if (_hotkeyRegistered[i])
                {
                    Native.UnregisterHotKey(Handle, HotkeyStartId + i);
                    _hotkeyRegistered[i] = false;
                }
            }
            _hotkeysActive = false;
        }

        private void UpdateHotkeyFooter()
        {
            if (_lblFooterRight == null || _lblFooterRight.IsDisposed)
            {
                return;
            }
            List<string> failed = new List<string>();
            if (_hotkeysActive)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (!_hotkeyRegistered[i])
                    {
                        failed.Add(HotkeyNames[i]);
                    }
                }
            }

            if (failed.Count > 0)
            {
                string joined = string.Join(", ", failed.ToArray());
                bool single = failed.Count == 1;
                _lblFooterRight.Text = joined + (single ? " занята" : " заняты") + " — кнопки работают";
                _lblFooterRight.ForeColor = Theme.Amber;
                _tips.SetToolTip(
                    _lblFooterRight,
                    "Глобальная клавиша" + (single ? " " : "и ") + joined + " уже заняты другой программой. Управляйте кликером кнопками; остальные горячие клавиши работают.");
            }
            else if (_saveError)
            {
                _lblFooterRight.Text = "Настройки не сохраняются";
                _lblFooterRight.ForeColor = Theme.Amber;
                _tips.SetToolTip(_lblFooterRight, "Не удалось записать файл настроек: " + _settingsPath);
            }
            else
            {
                _lblFooterRight.Text = "Настройки сохраняются автоматически";
                _lblFooterRight.ForeColor = Theme.TextMuted;
                _tips.SetToolTip(_lblFooterRight, "Файл настроек: " + _settingsPath);
            }
        }

        private void HandleHotkey(int index)
        {
            if (_closing)
            {
                return;
            }
            long now = Stopwatch.GetTimestamp();
            if (now - _lastHotkeyHandledAt[index] < (long)(Stopwatch.Frequency * 0.06))
            {
                return;
            }
            _lastHotkeyHandledAt[index] = now;
            switch (index)
            {
                case 0:
                    if (_picking)
                    {
                        CancelPick();
                    }
                    else if (_engine.State == ClickerState.Idle)
                    {
                        TryStart();
                    }
                    else
                    {
                        _engine.Stop();
                        RefreshRuntimeUi();
                    }
                    break;
                case 1:
                    if (_engine.State == ClickerState.Idle)
                    {
                        if (_picking)
                        {
                            FinishPick();
                        }
                        else
                        {
                            CaptureCurrentCursor();
                        }
                    }
                    break;
                case 2:
                    if (_picking)
                    {
                        CancelPick();
                    }
                    else if (_engine.State != ClickerState.Idle)
                    {
                        _engine.Stop();
                        RefreshRuntimeUi();
                    }
                    break;
                case 3:
                    if (!_picking && (_engine.State == ClickerState.Running || _engine.State == ClickerState.Paused))
                    {
                        _engine.TogglePause();
                        RefreshRuntimeUi();
                    }
                    break;
            }
        }

        private void OnPrimaryButton()
        {
            if (_picking)
            {
                return;
            }
            if (_engine.State == ClickerState.Idle)
            {
                TryStart();
            }
            else
            {
                _engine.Stop();
                RefreshRuntimeUi();
            }
        }

        private void OnPauseButton()
        {
            if (_picking)
            {
                return;
            }
            if (_engine.State == ClickerState.Running || _engine.State == ClickerState.Paused)
            {
                _engine.TogglePause();
                RefreshRuntimeUi();
            }
        }

        private void OnResetButton()
        {
            if (_engine.State != ClickerState.Idle || _picking)
            {
                return;
            }
            _engine.ResetStats();
            ClearValidation();
            _idleNotice = null;
            UpdatePreview();
            RefreshRuntimeUi();
        }

        private void OnPickButton()
        {
            if (_picking)
            {
                CancelPick();
                return;
            }
            if (_engine.State == ClickerState.Idle)
            {
                BeginPick();
            }
        }

        private void BeginPick()
        {
            if (_engine.State != ClickerState.Idle || _picking)
            {
                return;
            }
            ClearValidation();
            _idleNotice = null;
            _picking = true;
            _pickWatch = Stopwatch.StartNew();
            RefreshRuntimeUi();
        }

        private void CancelPick()
        {
            if (!_picking)
            {
                return;
            }
            _picking = false;
            if (_pickWatch != null)
            {
                _pickWatch.Stop();
                _pickWatch = null;
            }
            RefreshRuntimeUi();
        }

        private void FinishPick()
        {
            if (_engine.State != ClickerState.Idle)
            {
                CancelPick();
                return;
            }
            CaptureCurrentCursor();
        }

        private void CaptureCurrentCursor()
        {
            if (_engine.State != ClickerState.Idle)
            {
                return;
            }
            Native.POINT point;
            if (!Native.GetCursorPos(out point))
            {
                _picking = false;
                ShowValidation("Не удалось получить позицию курсора. Попробуйте ещё раз.", null);
                return;
            }
            _picking = false;
            if (_pickWatch != null)
            {
                _pickWatch.Stop();
                _pickWatch = null;
            }

            _rbFixed.Checked = true;
            _numX.SetValue(point.X);
            _numY.SetValue(point.Y);
            ClearValidation();
            _idleNotice = "Точка выбрана: " + point.X + ", " + point.Y;
            _idleNoticeUntil = Stopwatch.GetTimestamp() + (long)(Stopwatch.Frequency * 3.0);
            UpdatePreview();
            RefreshRuntimeUi();
            ScheduleSave();
        }

        private void NormalizeAllFields()
        {
            _numHours.Normalize();
            _numMinutes.Normalize();
            _numSeconds.Normalize();
            _numMillis.Normalize();
            _numJitter.Normalize();
            _numRepeat.Normalize();
            _numX.Normalize();
            _numY.Normalize();
            _numDelay.Normalize();
        }

        private void TryStart()
        {
            if (_picking || _engine.State != ClickerState.Idle)
            {
                return;
            }
            ClearValidation();
            _idleNotice = null;
            NormalizeAllFields();

            long interval = CurrentIntervalMs();
            if (interval < 1)
            {
                ShowValidation("Интервал должен быть не меньше 1 мс. Увеличьте значение в миллисекундах.", _numMillis);
                return;
            }

            if (_swLimit.Checked)
            {
                if (_numRepeat.Value < 1)
                {
                    ShowValidation("Количество повторов должно быть не меньше 1.", _numRepeat);
                    return;
                }
            }

            TargetOption target = _rbFixed.Checked ? TargetOption.Fixed : TargetOption.Cursor;
            int x = _numX.Value;
            int y = _numY.Value;
            if (target == TargetOption.Fixed)
            {
                Rectangle bounds = Native.GetVirtualScreenBounds();
                if (x < bounds.Left || x >= bounds.Right || y < bounds.Top || y >= bounds.Bottom)
                {
                    ShowValidation("Точка (" + x + ", " + y + ") за пределами рабочего стола. Проверьте X и Y или выберите точку заново.", _numX);
                    return;
                }
            }

            ClickSettings settings = new ClickSettings();
            settings.IntervalMs = interval;
            settings.JitterMs = _numJitter.Value;
            settings.Button = _rbRight.Checked ? MouseButtonOption.Right : (_rbMiddle.Checked ? MouseButtonOption.Middle : MouseButtonOption.Left);
            settings.ClickType = _rbDouble.Checked ? ClickKind.Double : ClickKind.Single;
            settings.Infinite = !_swLimit.Checked;
            settings.RepeatActions = _swLimit.Checked ? _numRepeat.Value : 1;
            settings.Target = target;
            settings.X = x;
            settings.Y = y;
            settings.StartDelayMs = _swDelay.Checked ? _numDelay.Value * 1000 : 0;
            settings.RestoreCursor = target == TargetOption.Fixed && _swRestore.Checked;
            settings.DoubleClickGapMs = 40;

            try
            {
                if (_engine.Start(settings))
                {
                    ClearValidation();
                    _idleNotice = null;
                    SaveSettingsNow();
                }
            }
            catch (Exception ex)
            {
                ShowValidation(ex.Message, null);
                return;
            }
            RefreshRuntimeUi();
        }

        private void ClearValidation()
        {
            _validationMessage = null;
            if (_invalidField != null)
            {
                _invalidField.Error = false;
                _invalidField = null;
            }
        }

        private void ShowValidation(string message, NumberField field)
        {
            _validationMessage = message;
            if (_invalidField != null && _invalidField != field)
            {
                _invalidField.Error = false;
            }
            _invalidField = field;
            if (field != null)
            {
                field.Error = true;
            }
            _idleNotice = null;
            RefreshRuntimeUi();
            if (field != null)
            {
                field.FocusEdit();
            }
        }

        private void OnSettingChanged(object sender, EventArgs e)
        {
            if (_loading)
            {
                return;
            }
            ClearValidation();
            _idleNotice = null;
            UpdatePreview();
            RefreshRuntimeUi();
            ScheduleSave();
        }

        private void TopMostChanged(object sender, EventArgs e)
        {
            if (_loading)
            {
                return;
            }
            TopMost = _swTopMost.Checked;
            _idleNotice = null;
            ScheduleSave();
        }

        private void ScheduleSave()
        {
            if (_loading)
            {
                return;
            }
            _saveTimer.Stop();
            _saveTimer.Start();
        }

        private void OnSaveTimer(object sender, EventArgs e)
        {
            _saveTimer.Stop();
            SaveSettingsNow();
        }

        private void SaveSettingsNow()
        {
            if (_loading || _swTopMost == null)
            {
                return;
            }
            try
            {
                _settings = ReadSettingsFromUi();
                _settings.Save(_settingsPath);
                _saveError = false;
            }
            catch
            {
                _saveError = true;
            }
            if (!_closing)
            {
                UpdateHotkeyFooter();
            }
        }

        private void OnUiTimer(object sender, EventArgs e)
        {
            if (_closing)
            {
                return;
            }
            if (_picking && _pickWatch != null && _pickWatch.ElapsedMilliseconds >= PickDurationMs)
            {
                FinishPick();
                return;
            }
            ClickSnapshot snapshot = _engine.Snapshot();
            if (snapshot.State == ClickerState.Running)
            {
                _progress.Phase = (_progress.Phase + 0.028) % 1.0;
            }
            RefreshRuntimeUi(snapshot);
        }

        private void RefreshRuntimeUi()
        {
            RefreshRuntimeUi(_engine.Snapshot());
        }

        private static void SetText(Label label, string text)
        {
            if (label.Text != text)
            {
                label.Text = text;
            }
        }

        private static string Plural(long count, string one, string few, string many)
        {
            long mod10 = count % 10;
            long mod100 = count % 100;
            if (mod10 == 1 && mod100 != 11)
            {
                return one;
            }
            if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14))
            {
                return few;
            }
            return many;
        }

        private static string FormatElapsed(long milliseconds)
        {
            if (milliseconds < 60000)
            {
                return (milliseconds / 1000.0).ToString("0.00", Culture) + " с";
            }
            long totalSeconds = milliseconds / 1000;
            if (totalSeconds < 3600)
            {
                return (totalSeconds / 60).ToString("00") + ":" + (totalSeconds % 60).ToString("00");
            }
            return (totalSeconds / 3600).ToString("00") + ":" + ((totalSeconds % 3600) / 60).ToString("00") + ":" + (totalSeconds % 60).ToString("00");
        }

        private void SetStatusVisual(string key, string text, Color fill, Color border, Color dotColor, Color textColor)
        {
            if (_statusKey != key || _lblStatus.Text != text)
            {
                _statusKey = key;
                _statusPill.FillColor = fill;
                _statusPill.BorderColor = border;
                _statusDot.BackColor = fill;
                _statusDot.Color = dotColor;
                _lblStatus.BackColor = fill;
                _lblStatus.ForeColor = textColor;
                _lblStatus.Text = text;
                _statusPill.Invalidate();
                _statusDot.Invalidate();
                _lblStatus.Invalidate();
            }
            if (_lblStatus.AccessibleDescription != text)
            {
                _lblStatus.AccessibleDescription = text;
            }
            if (_tips.GetToolTip(_lblStatus) != text)
            {
                _tips.SetToolTip(_lblStatus, text);
            }
        }

        private void SetPrimaryButton(string text, ButtonIcon icon, string accessibleName, bool enabled, bool active)
        {
            bool danger = active;
            if (danger != _primaryIsDanger)
            {
                if (danger)
                {
                    _btnPrimary.ApplyDangerStyle();
                }
                else
                {
                    _btnPrimary.ApplyPrimaryStyle();
                }
                _primaryIsDanger = danger;
            }
            if (_lastPrimaryText != text)
            {
                _lastPrimaryText = text;
                _btnPrimary.Text = text;
                _btnPrimary.AccessibleName = accessibleName;
            }
            if (_btnPrimary.Icon != icon)
            {
                _btnPrimary.Icon = icon;
            }
            SetEnabledSafe(_btnPrimary, enabled);
        }

        private void SetPauseButton(string text, ButtonIcon icon, string accessibleName, bool enabled)
        {
            if (_lastPauseText != text)
            {
                _lastPauseText = text;
                _btnPause.Text = text;
                _btnPause.AccessibleName = accessibleName;
            }
            if (_btnPause.Icon != icon)
            {
                _btnPause.Icon = icon;
            }
            SetEnabledSafe(_btnPause, enabled);
        }

        private void RefreshRuntimeUi(ClickSnapshot snap)
        {
            ClickerState state = snap.State;
            bool idle = state == ClickerState.Idle;
            bool picking = _picking;

            if (picking && _pickWatch != null && _pickWatch.ElapsedMilliseconds >= PickDurationMs)
            {
                FinishPick();
                return;
            }
            if (_idleNotice != null && Stopwatch.GetTimestamp() >= _idleNoticeUntil)
            {
                _idleNotice = null;
            }

            Color infoFill = Color.FromArgb(20, 34, 58);
            Color infoBorder = Color.FromArgb(42, 66, 105);
            Color infoText = Color.FromArgb(214, 228, 251);
            Color greenFill = Color.FromArgb(17, 45, 41);
            Color greenBorder = Color.FromArgb(30, 76, 66);
            Color greenText = Color.FromArgb(145, 240, 211);
            Color amberFill = Color.FromArgb(50, 41, 25);
            Color amberBorder = Color.FromArgb(88, 69, 37);
            Color amberText = Color.FromArgb(255, 217, 161);
            Color errorFill = Color.FromArgb(58, 30, 37);
            Color errorBorder = Color.FromArgb(94, 46, 55);
            Color errorText = Color.FromArgb(255, 192, 198);
            Color stoppedFill = Color.FromArgb(26, 38, 61);
            Color stoppedBorder = Color.FromArgb(44, 61, 92);
            Color stoppedText = Color.FromArgb(198, 213, 236);

            // ----- Status pill -----
            if (_validationMessage != null)
            {
                SetStatusVisual("validation", _validationMessage, errorFill, errorBorder, Theme.Red, errorText);
            }
            else if (picking)
            {
                double remaining = _pickWatch == null ? 0 : Math.Max(0.0, (PickDurationMs - _pickWatch.ElapsedMilliseconds) / 1000.0);
                SetStatusVisual(
                    "pick",
                    "Выбор точки: " + remaining.ToString("0.0", Culture) + " с",
                    amberFill,
                    amberBorder,
                    Theme.Amber,
                    amberText);
            }
            else if (state == ClickerState.Countdown)
            {
                double remaining = Math.Max(0.0, snap.RemainingMs / 1000.0);
                SetStatusVisual(
                    "countdown",
                    "Запуск через " + remaining.ToString("0.0", Culture) + " с",
                    amberFill,
                    amberBorder,
                    Theme.Amber,
                    amberText);
            }
            else if (state == ClickerState.Running)
            {
                SetStatusVisual("running", "Клики выполняются", greenFill, greenBorder, Theme.Green, greenText);
            }
            else if (state == ClickerState.Paused)
            {
                SetStatusVisual("paused", "Пауза", amberFill, amberBorder, Theme.Amber, amberText);
            }
            else if (snap.Outcome == "faulted")
            {
                string error = string.IsNullOrEmpty(snap.OutcomeMessage) ? "Не удалось отправить ввод." : snap.OutcomeMessage;
                SetStatusVisual("fault", "Ошибка: " + error, errorFill, errorBorder, Theme.Red, errorText);
            }
            else if (_idleNotice != null)
            {
                SetStatusVisual("picked", _idleNotice, greenFill, greenBorder, Theme.Green, greenText);
            }
            else if (snap.Outcome == "completed")
            {
                SetStatusVisual(
                    "completed",
                    "Готово: " + snap.ActionsDone.ToString("N0", Culture) + " " + Plural(snap.ActionsDone, "повтор", "повтора", "повторов"),
                    greenFill,
                    greenBorder,
                    Theme.Green,
                    greenText);
            }
            else if (snap.Outcome == "stopped")
            {
                SetStatusVisual("stopped", "Остановлено", stoppedFill, stoppedBorder, Color.FromArgb(127, 154, 196), stoppedText);
            }
            else
            {
                SetStatusVisual("ready", "Готов к работе", infoFill, infoBorder, Theme.Accent, infoText);
            }

            // ----- Counters -----
            bool hasRunData = !idle || snap.Outcome.Length > 0;
            long totalActions = hasRunData ? snap.TotalActions : (_swLimit.Checked ? (long)_numRepeat.Value : -1);
            long actionsDone = hasRunData ? snap.ActionsDone : 0;
            long clicksDone = hasRunData ? snap.ClicksDone : 0;
            long elapsedMs = hasRunData ? snap.ElapsedMs : 0;

            SetText(_lblDone, clicksDone.ToString("N0", Culture));

            if (totalActions > 0)
            {
                double ratio = Math.Min(1.0, (double)actionsDone / totalActions);
                _progress.Value = ratio;
                SetText(
                    _lblProgress,
                    "Повторов: " + actionsDone.ToString("N0", Culture) + " из " + totalActions.ToString("N0", Culture));
            }
            else
            {
                _progress.Value = (state == ClickerState.Running || state == ClickerState.Paused) ? -1 : 0;
                SetText(_lblProgress, "Без ограничения — жмите «Стоп»");
            }
            if (_progress.Value < 0 && state == ClickerState.Running)
            {
                _progress.Invalidate();
            }
            SetText(_lblTime, FormatElapsed(elapsedMs));
            string speed = "—";
            if (elapsedMs >= 30 && clicksDone > 0)
            {
                speed = (clicksDone * 1000.0 / elapsedMs).ToString("0.0", Culture) + "/с";
            }
            SetText(_lblSpeed, speed);

            // ----- Action buttons -----
            if (picking)
            {
                SetPrimaryButton("Старт", ButtonIcon.Play, "Старт (F6) — недоступно во время выбора точки", false, false);
            }
            else if (state == ClickerState.Idle)
            {
                SetPrimaryButton("Старт", ButtonIcon.Play, "Старт (F6)", true, false);
            }
            else if (state == ClickerState.Countdown)
            {
                SetPrimaryButton("Отмена", ButtonIcon.Stop, "Отменить запуск (F6)", true, true);
            }
            else
            {
                SetPrimaryButton("Стоп", ButtonIcon.Stop, "Стоп (F6)", true, true);
            }

            bool canPause = state == ClickerState.Running || state == ClickerState.Paused;
            if (state == ClickerState.Paused)
            {
                SetPauseButton("Продолжить", ButtonIcon.Resume, "Продолжить (F9)", canPause);
            }
            else
            {
                SetPauseButton("Пауза", ButtonIcon.Pause, "Пауза (F9)", canPause);
            }
            SetEnabledSafe(_btnReset, idle && !picking);

            // ----- Editing controls -----
            ApplySettingsEnabledState(idle && !picking);
            SetEnabledSafe(_btnPick, idle);
            string pickText = picking ? "Отмена (Esc)" : "Выбрать (F7)";
            if (_btnPick.Text != pickText)
            {
                _btnPick.Text = pickText;
                _btnPick.AccessibleName = picking ? "Отменить выбор точки (Esc)" : "Выбрать точку (F7)";
            }
        }
    }
}
