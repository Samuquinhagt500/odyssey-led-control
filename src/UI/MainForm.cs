using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using OdysseyLed.Core;
using OdysseyLed.Hardware;

namespace OdysseyLed.UI
{
    public class MainForm : Form
    {
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 2;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private readonly Color _bgTop = Color.FromArgb(20, 22, 28);
        private readonly Color _bgBottom = Color.FromArgb(7, 8, 10);
        private readonly Color _accent = Color.FromArgb(232, 46, 38);

        private float _scale = 1f;
        private readonly AppSettings _settings;

        private bool _lidOn;
        private int _kbdLevel;
        private int _kbdMax = 3;

        private bool _busy;
        private bool _hoverLogo;
        private bool _hoverClose;
        private bool _hoverSwitch;
        private bool _hoverAllOff;
        private bool _pressedLogo;
        private int _hoverKbd = -1;
        private float _phase;
        private float _flash;

        private Rectangle _logoRect;
        private Rectangle _closeRect;
        private Rectangle _switchRect;
        private Rectangle _switchLabelRect;
        private Rectangle _allOffRect;
        private Rectangle _cardRect;
        private readonly Rectangle[] _kbdRects = new Rectangle[4];

        private Timer _timer;

        public MainForm() : this(false)
        {
        }

        internal MainForm(bool preview)
        {
            Text = AppInfo.DisplayName;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = true;
            DoubleBuffered = true;
            BackColor = _bgBottom;
            KeyPreview = true;

            try
            {
                using (Graphics graphics = Graphics.FromHwnd(IntPtr.Zero))
                    _scale = graphics.DpiX / 96f;
            }
            catch
            {
                _scale = 1f;
            }

            ClientSize = new Size(S(420), S(660));

            try
            {
                Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (icon != null) Icon = icon;
            }
            catch
            {
            }

            _settings = SettingsStore.Load();
            _lidOn = _settings.LidCaptured && _settings.LidOn;
            _kbdLevel = _settings.KeyboardCaptured ? _settings.KeyboardLevel : 0;

            if (!preview)
            {
                KeyboardState hardware;
                if (SamsungSabi.GetKeyboard(out hardware) == SabiStatus.Success)
                {
                    _kbdMax = Math.Max(1, Math.Min(3, hardware.MaxLevel));
                    _kbdLevel = Math.Max(0, Math.Min(_kbdMax, hardware.Level));
                    _settings.KeyboardLevel = _kbdLevel;
                    _settings.KeyboardCaptured = true;
                    SettingsStore.Save(_settings);
                }
            }

            LayoutRects();

            _timer = new Timer();
            _timer.Interval = 50;
            _timer.Tick += delegate
            {
                _phase += 0.09f;
                if (_flash > 0f) _flash -= 0.05f;

                if (_lidOn)
                {
                    if (Visible)
                    {
                        Invalidate(new Rectangle(
                            _logoRect.X - S(40), _logoRect.Y - S(40),
                            _logoRect.Width + S(80), _logoRect.Height + S(80)));
                    }
                }
                else if (_flash > 0f)
                {
                    Invalidate();
                }
            };
            _timer.Start();
        }

        public void SetPreviewState(bool lidOn, int keyboardLevel)
        {
            _lidOn = lidOn;
            _kbdLevel = Math.Max(0, Math.Min(3, keyboardLevel));
            _kbdMax = 3;
            Invalidate();
        }

        private int S(float value)
        {
            return (int)Math.Round(value * _scale);
        }

        private void LayoutRects()
        {
            _closeRect = new Rectangle(S(378), S(16), S(28), S(28));
            _logoRect = new Rectangle(S(62), S(62), S(296), S(214));

            _cardRect = new Rectangle(S(34), S(358), S(352), S(128));
            int gap = S(8);
            int segmentWidth = (S(328) - gap * 3) / 4;
            for (int i = 0; i < 4; i++)
            {
                _kbdRects[i] = new Rectangle(
                    S(46) + i * (segmentWidth + gap), S(398), segmentWidth, S(62));
            }

            _allOffRect = new Rectangle(S(34), S(503), S(352), S(44));
            _switchLabelRect = new Rectangle(S(82), S(586), S(180), S(26));
            _switchRect = new Rectangle(S(276), S(587), S(48), S(24));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutRects();

            try
            {
                using (GraphicsPath path = RoundedRect(new Rectangle(0, 0, Width, Height), S(18)))
                {
                    Region old = Region;
                    Region = new Region(path);
                    if (old != null) old.Dispose();
                }
            }
            catch
            {
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (LinearGradientBrush background = new LinearGradientBrush(
                ClientRectangle, _bgTop, _bgBottom, LinearGradientMode.Vertical))
            {
                e.Graphics.FillRectangle(background, ClientRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            if (_lidOn)
            {
                float pulse = 0.55f + 0.45f * (float)Math.Sin(_phase);
                DrawRadialGlow(g, new RectangleF(
                    _logoRect.X - S(30), _logoRect.Y - S(20),
                    _logoRect.Width + S(60), _logoRect.Height + S(60)),
                    Color.FromArgb((int)(30 + 22 * pulse), 220, 35, 30));
            }

            using (Pen border = new Pen(Color.FromArgb(38, 41, 49), 1f))
            using (GraphicsPath path = RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), S(18)))
            {
                g.DrawPath(border, path);
            }

            using (Font titleFont = new Font("Segoe UI", 12f, FontStyle.Bold))
            using (Brush titleBrush = new SolidBrush(Color.FromArgb(112, 118, 130)))
            {
                DrawSpaced(g, "ODYSSEY", titleFont, titleBrush,
                    new RectangleF(0, S(24), ClientSize.Width, S(24)), S(6.5f));
            }

            using (Font subtitleFont = new Font("Segoe UI", 7f, FontStyle.Bold))
            using (Brush subtitleBrush = new SolidBrush(Color.FromArgb(70, 75, 86)))
            {
                DrawSpaced(g, "LED CONTROL", subtitleFont, subtitleBrush,
                    new RectangleF(0, S(45), ClientSize.Width, S(18)), S(3.2f));
            }

            float glow = 0.5f + 0.5f * (float)Math.Sin(_phase);
            LogoArt.Draw(g, _logoRect, _lidOn, _hoverLogo, glow);

            string status = _lidOn ? "LED DA TAMPA LIGADO" : "LED DA TAMPA DESLIGADO";
            using (Font statusFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (Brush statusBrush = new SolidBrush(_lidOn
                ? Color.FromArgb(255, 78, 66) : Color.FromArgb(124, 130, 142)))
            {
                DrawSpaced(g, status, statusFont, statusBrush,
                    new RectangleF(0, S(286), ClientSize.Width, S(22)), S(1.4f));
            }

            using (Font hintFont = new Font("Segoe UI", 8.5f))
            using (Brush hintBrush = new SolidBrush(Color.FromArgb(78, 83, 94)))
            {
                string hint = _lidOn ? "Clique no logo para desligar" : "Clique no logo para ligar";
                DrawCentered(g, hint, hintFont, hintBrush,
                    new RectangleF(0, S(311), ClientSize.Width, S(20)));
            }

            using (Pen line = new Pen(Color.FromArgb(30, 33, 40), 1f))
            {
                g.DrawLine(line, S(54), S(342), ClientSize.Width - S(54), S(342));
            }

            DrawKeyboardCard(g);
            DrawAllOffButton(g);
            DrawStartupRow(g);

            using (Font versionFont = new Font("Segoe UI", 7.3f))
            using (Brush versionBrush = new SolidBrush(Color.FromArgb(60, 64, 74)))
            {
                DrawCentered(g, AppInfo.DisplayName + " " + AppInfo.Version, versionFont, versionBrush,
                    new RectangleF(0, S(630), ClientSize.Width, S(18)));
            }

            if (_hoverClose)
            {
                using (SolidBrush hover = new SolidBrush(Color.FromArgb(32, 35, 42)))
                    g.FillEllipse(hover, _closeRect);
            }

            using (Font closeFont = new Font("Segoe UI", 12f))
            using (Brush closeBrush = new SolidBrush(_hoverClose
                ? Color.FromArgb(240, 242, 246) : Color.FromArgb(110, 115, 126)))
            {
                StringFormat format = new StringFormat();
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                g.DrawString("\u00D7", closeFont, closeBrush, _closeRect, format);
            }
        }

        private void DrawKeyboardCard(Graphics g)
        {
            using (GraphicsPath path = RoundedRect(_cardRect, S(12)))
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(22, 24, 30)))
                g.FillPath(fill, path);

            using (Pen border = new Pen(Color.FromArgb(34, 37, 45), 1f))
            using (GraphicsPath path = RoundedRect(_cardRect, S(12)))
                g.DrawPath(border, path);

            DrawKeyboardGlyph(g, new Rectangle(S(46), S(371), S(20), S(17)), _kbdLevel);

            using (Font headerFont = new Font("Segoe UI", 8.2f, FontStyle.Bold))
            using (Brush headerBrush = new SolidBrush(Color.FromArgb(140, 146, 158)))
            {
                StringFormat format = new StringFormat();
                format.LineAlignment = StringAlignment.Center;
                g.DrawString("TECLADO", headerFont, headerBrush,
                    new RectangleF(S(72), S(369), S(100), S(20)), format);
            }

            string state = _kbdLevel == 0
                ? "DESLIGADO"
                : "N\u00CDVEL " + _kbdLevel + " \u00B7 " + KeyboardLevels.Description(_kbdLevel).ToUpperInvariant();

            using (Font stateFont = new Font("Segoe UI", 8.2f, FontStyle.Bold))
            using (Brush stateBrush = new SolidBrush(_kbdLevel == 0
                ? Color.FromArgb(104, 110, 122) : Color.FromArgb(255, 94, 80)))
            {
                StringFormat format = new StringFormat();
                format.Alignment = StringAlignment.Far;
                format.LineAlignment = StringAlignment.Center;
                g.DrawString(state, stateFont, stateBrush,
                    new RectangleF(S(176), S(369), S(194), S(20)), format);
            }

            for (int i = 0; i < 4; i++)
                DrawKeyboardSegment(g, _kbdRects[i], i, _kbdLevel == i, _hoverKbd == i);
        }

        private static void DrawKeyboardGlyph(Graphics g, Rectangle rect, int level)
        {
            int barWidth = Math.Max(2, rect.Width / 7);
            int gap = Math.Max(1, barWidth / 2 + 1);
            int total = barWidth * 4 + gap * 3;
            int x = rect.X + (rect.Width - total) / 2;
            int baseline = rect.Bottom - 1;

            for (int i = 0; i < 4; i++)
            {
                int height = 4 + i * 4;
                int y = baseline - height;
                Color color = i < level
                    ? Color.FromArgb(240, 62, 52)
                    : Color.FromArgb(58, 62, 72);

                using (SolidBrush brush = new SolidBrush(color))
                using (GraphicsPath path = RoundedRect(
                    new Rectangle(x + i * (barWidth + gap), y, barWidth, height), barWidth / 2))
                {
                    g.FillPath(brush, path);
                }
            }
        }

        private void DrawKeyboardSegment(Graphics g, Rectangle rect, int level, bool selected, bool hover)
        {
            using (GraphicsPath path = RoundedRect(rect, S(9)))
            {
                if (selected)
                {
                    using (LinearGradientBrush fill = new LinearGradientBrush(
                        rect, Color.FromArgb(58, 23, 23), Color.FromArgb(34, 16, 18),
                        LinearGradientMode.Vertical))
                    {
                        g.FillPath(fill, path);
                    }
                    using (Pen border = new Pen(Color.FromArgb(225, 52, 44), 1.2f))
                        g.DrawPath(border, path);
                }
                else
                {
                    Color fillColor = hover ? Color.FromArgb(35, 38, 46) : Color.FromArgb(27, 29, 36);
                    using (SolidBrush fill = new SolidBrush(fillColor))
                        g.FillPath(fill, path);
                    using (Pen border = new Pen(hover
                        ? Color.FromArgb(65, 70, 82) : Color.FromArgb(44, 48, 58), 1f))
                        g.DrawPath(border, path);
                }
            }

            using (Font numberFont = new Font("Segoe UI", 12.5f, FontStyle.Bold))
            using (Brush numberBrush = new SolidBrush(selected
                ? Color.FromArgb(255, 124, 110) : Color.FromArgb(198, 203, 213)))
            {
                DrawCentered(g, level.ToString(), numberFont, numberBrush,
                    new RectangleF(rect.X, rect.Y + S(7), rect.Width, S(24)));
            }

            using (Font labelFont = new Font("Segoe UI", 7f, FontStyle.Bold))
            using (Brush labelBrush = new SolidBrush(selected
                ? Color.FromArgb(248, 176, 168) : Color.FromArgb(112, 118, 130)))
            {
                DrawCentered(g, KeyboardLevels.Label(level), labelFont, labelBrush,
                    new RectangleF(rect.X, rect.Y + S(34), rect.Width, S(18)));
            }
        }

        private void DrawAllOffButton(Graphics g)
        {
            using (GraphicsPath path = RoundedRect(_allOffRect, S(10)))
            {
                using (SolidBrush fill = new SolidBrush(_hoverAllOff
                    ? Color.FromArgb(38, 21, 23) : Color.FromArgb(25, 27, 34)))
                {
                    g.FillPath(fill, path);
                }
                using (Pen border = new Pen(_hoverAllOff
                    ? Color.FromArgb(135, 45, 40) : Color.FromArgb(58, 42, 45), 1f))
                {
                    g.DrawPath(border, path);
                }
            }

            int iconSize = S(16);
            int iconX = _allOffRect.X + S(21);
            int iconY = _allOffRect.Y + (_allOffRect.Height - iconSize) / 2;
            Rectangle iconRect = new Rectangle(iconX, iconY, iconSize, iconSize);

            using (Pen iconPen = new Pen(Color.FromArgb(255, 92, 78), S(1.5f)))
            {
                iconPen.StartCap = LineCap.Round;
                iconPen.EndCap = LineCap.Round;
                g.DrawArc(iconPen, iconRect, -62f, 304f);
                g.DrawLine(iconPen,
                    iconX + iconSize / 2f, iconY - S(1),
                    iconX + iconSize / 2f, iconY + iconSize / 2f + S(1));
            }

            using (Font font = new Font("Segoe UI", 9.4f, FontStyle.Bold))
            using (Brush brush = new SolidBrush(_hoverAllOff
                ? Color.FromArgb(250, 218, 214) : Color.FromArgb(196, 201, 211)))
            {
                DrawCentered(g, "Desligar todos os LEDs", font, brush,
                    new RectangleF(_allOffRect.X + S(28), _allOffRect.Y,
                        _allOffRect.Width - S(28), _allOffRect.Height));
            }
        }

        private void DrawStartupRow(Graphics g)
        {
            using (Pen line = new Pen(Color.FromArgb(30, 33, 40), 1f))
            {
                g.DrawLine(line, S(54), S(568), ClientSize.Width - S(54), S(568));
            }

            bool startup = StartupEntry.IsEnabled();
            using (Font font = new Font("Segoe UI", 9.5f))
            using (Brush brush = new SolidBrush(Color.FromArgb(176, 181, 192)))
            {
                StringFormat format = new StringFormat();
                format.LineAlignment = StringAlignment.Center;
                g.DrawString("Iniciar com o Windows", font, brush, _switchLabelRect, format);
            }

            DrawSwitch(g, _switchRect, startup, _hoverSwitch);
        }

        private void DrawSwitch(Graphics g, Rectangle rect, bool on, bool hover)
        {
            using (GraphicsPath path = RoundedRect(rect, rect.Height))
            {
                Color track = on ? Color.FromArgb(200, 38, 32) : Color.FromArgb(36, 39, 47);
                if (hover) track = on ? Color.FromArgb(220, 48, 40) : Color.FromArgb(44, 48, 58);

                using (SolidBrush brush = new SolidBrush(track))
                    g.FillPath(brush, path);
                using (Pen pen = new Pen(on
                    ? Color.FromArgb(255, 92, 78) : Color.FromArgb(52, 56, 66), 1f))
                {
                    g.DrawPath(pen, path);
                }
            }

            int knob = rect.Height - S(6);
            int x = on ? rect.Right - knob - S(3) : rect.Left + S(3);
            int y = rect.Top + S(3);
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(245, 246, 248)))
                g.FillEllipse(brush, x, y, knob, knob);
        }

        private static void DrawRadialGlow(Graphics g, RectangleF rect, Color center)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(rect);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = center;
                    brush.SurroundColors = new Color[] { Color.FromArgb(0, center.R, center.G, center.B) };
                    brush.FocusScales = new PointF(0.15f, 0.15f);
                    g.FillEllipse(brush, rect);
                }
            }
        }

        private static GraphicsPath RoundedRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            if (diameter > rect.Width) diameter = rect.Width;
            if (diameter > rect.Height) diameter = rect.Height;

            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void DrawCentered(Graphics g, string text, Font font, Brush brush, RectangleF rect)
        {
            StringFormat format = new StringFormat();
            format.Alignment = StringAlignment.Center;
            format.LineAlignment = StringAlignment.Center;
            g.DrawString(text, font, brush, rect, format);
        }

        private static void DrawSpaced(Graphics g, string text, Font font, Brush brush,
            RectangleF rect, float spacing)
        {
            StringFormat format = StringFormat.GenericTypographic;
            float total = 0f;
            float[] widths = new float[text.Length];

            for (int i = 0; i < text.Length; i++)
            {
                widths[i] = g.MeasureString(text.Substring(i, 1), font, PointF.Empty, format).Width;
                total += widths[i];
            }
            total += spacing * Math.Max(0, text.Length - 1);

            float x = rect.X + (rect.Width - total) / 2f;
            float y = rect.Y + (rect.Height - font.GetHeight(g)) / 2f;

            for (int i = 0; i < text.Length; i++)
            {
                g.DrawString(text.Substring(i, 1), font, brush, x, y, format);
                x += widths[i] + spacing;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            bool hoverLogo = _logoRect.Contains(e.Location);
            bool hoverClose = _closeRect.Contains(e.Location);
            bool hoverSwitch = _switchRect.Contains(e.Location) ||
                _switchLabelRect.Contains(e.Location);
            bool hoverAllOff = _allOffRect.Contains(e.Location);

            int hoverKbd = -1;
            for (int i = 0; i < 4; i++)
            {
                if (_kbdRects[i].Contains(e.Location))
                {
                    hoverKbd = i;
                    break;
                }
            }

            if (hoverLogo != _hoverLogo || hoverClose != _hoverClose ||
                hoverSwitch != _hoverSwitch || hoverAllOff != _hoverAllOff ||
                hoverKbd != _hoverKbd)
            {
                _hoverLogo = hoverLogo;
                _hoverClose = hoverClose;
                _hoverSwitch = hoverSwitch;
                _hoverAllOff = hoverAllOff;
                _hoverKbd = hoverKbd;

                Cursor = (hoverLogo || hoverClose || hoverSwitch || hoverAllOff || hoverKbd >= 0)
                    ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverLogo = _hoverClose = _hoverSwitch = _hoverAllOff = false;
            _hoverKbd = -1;
            Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            _pressedLogo = _logoRect.Contains(e.Location);
            if (_pressedLogo) return;

            if (_closeRect.Contains(e.Location) ||
                _switchRect.Contains(e.Location) || _switchLabelRect.Contains(e.Location) ||
                _allOffRect.Contains(e.Location))
                return;

            for (int i = 0; i < 4; i++)
            {
                if (_kbdRects[i].Contains(e.Location)) return;
            }

            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;

            if (_pressedLogo)
            {
                _pressedLogo = false;
                if (_logoRect.Contains(e.Location)) ToggleLid();
                return;
            }

            if (_closeRect.Contains(e.Location))
            {
                Close();
                return;
            }

            if (_switchRect.Contains(e.Location) || _switchLabelRect.Contains(e.Location))
            {
                ToggleStartup();
                return;
            }

            for (int i = 0; i < 4; i++)
            {
                if (_kbdRects[i].Contains(e.Location))
                {
                    SetKeyboardLevel(i);
                    return;
                }
            }

            if (_allOffRect.Contains(e.Location)) SetAllOff();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) ToggleLid();
            else if (e.KeyCode == Keys.D0 || e.KeyCode == Keys.NumPad0) SetKeyboardLevel(0);
            else if (e.KeyCode == Keys.D1 || e.KeyCode == Keys.NumPad1) SetKeyboardLevel(1);
            else if (e.KeyCode == Keys.D2 || e.KeyCode == Keys.NumPad2) SetKeyboardLevel(2);
            else if (e.KeyCode == Keys.D3 || e.KeyCode == Keys.NumPad3) SetKeyboardLevel(3);
            else if (e.KeyCode == Keys.Delete || e.KeyCode == Keys.Back) SetAllOff();
            else if (e.KeyCode == Keys.Escape) Close();
        }

        private void ToggleLid()
        {
            if (_busy) return;

            _busy = true;
            Cursor = Cursors.WaitCursor;
            try
            {
                bool target = !_lidOn;
                SabiStatus status = SamsungSabi.SetLid(target);
                if (status == SabiStatus.Success)
                {
                    _lidOn = target;
                    _settings.LidOn = target;
                    _settings.LidCaptured = true;
                    SettingsStore.Save(_settings);
                    _flash = 1f;
                }
                else
                {
                    ShowHardwareError(status, "LED da tampa");
                }
            }
            catch (Exception ex)
            {
                ShowUnexpectedError(ex);
            }
            finally
            {
                _busy = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        private void SetKeyboardLevel(int level)
        {
            if (_busy) return;
            if (level < 0 || level > _kbdMax || level > 3) return;

            _busy = true;
            Cursor = Cursors.WaitCursor;
            try
            {
                SabiStatus status = SamsungSabi.SetKeyboard(level);
                if (status == SabiStatus.Success)
                {
                    _kbdLevel = level;
                    _settings.KeyboardLevel = level;
                    _settings.KeyboardCaptured = true;
                    SettingsStore.Save(_settings);
                }
                else
                {
                    ShowHardwareError(status, "teclado");
                }
            }
            catch (Exception ex)
            {
                ShowUnexpectedError(ex);
            }
            finally
            {
                _busy = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        private void SetAllOff()
        {
            if (_busy) return;

            _busy = true;
            Cursor = Cursors.WaitCursor;
            bool changed = false;
            SabiStatus lidStatus = SabiStatus.Success;
            SabiStatus keyboardStatus = SabiStatus.Success;

            try
            {
                lidStatus = SamsungSabi.SetLid(false);
                if (lidStatus == SabiStatus.Success)
                {
                    _lidOn = false;
                    _settings.LidOn = false;
                    _settings.LidCaptured = true;
                    changed = true;
                }

                keyboardStatus = SamsungSabi.SetKeyboard(0);
                if (keyboardStatus == SabiStatus.Success)
                {
                    _kbdLevel = 0;
                    _settings.KeyboardLevel = 0;
                    _settings.KeyboardCaptured = true;
                    changed = true;
                }

                if (changed) SettingsStore.Save(_settings);
            }
            catch (Exception ex)
            {
                ShowUnexpectedError(ex);
            }
            finally
            {
                _busy = false;
                Cursor = Cursors.Default;
                Invalidate();
            }

            if (lidStatus != SabiStatus.Success) ShowHardwareError(lidStatus, "LED da tampa");
            else if (keyboardStatus != SabiStatus.Success) ShowHardwareError(keyboardStatus, "teclado");
        }

        private void ToggleStartup()
        {
            try
            {
                bool enabled = !StartupEntry.IsEnabled();
                StartupEntry.SetEnabled(enabled);
                _settings.StartWithWindows = enabled;
                SettingsStore.Save(_settings);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Nao foi possivel alterar a inicializacao automatica.\n\n" + ex.Message,
                    AppInfo.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            Invalidate();
        }

        private void ShowHardwareError(SabiStatus status, string target)
        {
            string message;
            switch (status)
            {
                case SabiStatus.InterfaceNotFound:
                    message = "O driver Samsung (ACPI\\SAM0426) nao foi encontrado.\n" +
                        "Instale o Samsung System Event Controller.";
                    break;
                case SabiStatus.DeviceOpenFailed:
                    message = "Nao foi possivel abrir o dispositivo Samsung.";
                    break;
                case SabiStatus.InvalidArgument:
                    message = "Valor invalido para " + target + ".";
                    break;
                default:
                    message = "O firmware recusou o comando do " + target + ".";
                    break;
            }

            MessageBox.Show(this, message, AppInfo.DisplayName,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void ShowUnexpectedError(Exception ex)
        {
            MessageBox.Show(this, "Ocorreu um erro inesperado:\n\n" + ex.Message,
                AppInfo.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _timer != null)
            {
                _timer.Dispose();
                _timer = null;
            }
            base.Dispose(disposing);
        }
    }
}

