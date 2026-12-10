using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;
using OdysseyLed;
using OdysseyLed.UI;

// ============================================================================
//  Odyssey LED Control - instalador (por usuario, sem administrador)
//  Uso: OdysseyLidLedSetup.exe            interface
//       OdysseyLidLedSetup.exe /silent    instala sem interface
//       OdysseyLidLedSetup.exe /uninstall desinstala
// ============================================================================

static class SetupInfo
{
    public const string AppName = AppInfo.DisplayName;
    public const string ExeName = AppInfo.ExeName;
    public const string UninstallName = "Uninstall.exe";
    public const string Version = AppInfo.Version;
    public const string RunValue = AppInfo.RunValue;
    public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + AppInfo.UninstallKeyName;
    public const string LegacyShortcutName = AppInfo.LegacyShortcutName;

    public static string InstallDir
    {
        get
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Programs\" + AppInfo.DataFolderName);
        }
    }

    public static string ExePath { get { return Path.Combine(InstallDir, ExeName); } }
    public static string UninstallPath { get { return Path.Combine(InstallDir, UninstallName); } }
    public static string StartMenuPath
    {
        get
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                AppName + ".lnk");
        }
    }
    public static string DesktopPath
    {
        get
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                AppName + ".lnk");
        }
    }

    public static string LegacyStartMenuPath
    {
        get
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                LegacyShortcutName + ".lnk");
        }
    }

    public static string LegacyDesktopPath
    {
        get
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                LegacyShortcutName + ".lnk");
        }
    }

    public static bool IsInstalled
    {
        get
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(UninstallKey, false))
                {
                    if (k == null) return false;
                }
                return File.Exists(ExePath);
            }
            catch
            {
                return false;
            }
        }
    }

    public static bool StartupEnabled
    {
        get
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    return k != null && k.GetValue(RunValue) != null;
                }
            }
            catch
            {
                return false;
            }
        }
        set
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run"))
            {
                if (value)
                    k.SetValue(RunValue, "\"" + ExePath + "\" --startup");
                else
                    k.DeleteValue(RunValue, false);
            }
        }
    }
}

static class Shortcut
{
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink
    {
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown),
     Guid("000214F9-0000-0000-C000-000000000046")]
    private interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszFile, int cch, IntPtr pfd, uint fFlags);
        void GetIDList(out IntPtr ppidl);
        void SetIDList(IntPtr pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszName, int cch);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszDir, int cch);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszArgs, int cch);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
        void GetHotkey(out short pwHotkey);
        void SetHotkey(short wHotkey);
        void GetShowCmd(out int piShowCmd);
        void SetShowCmd(int iShowCmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszIconPath, int cch, out int piIcon);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
        void Resolve(IntPtr hwnd, uint fFlags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown),
     Guid("0000010b-0000-0000-C000-000000000046")]
    private interface IPersistFile
    {
        void GetClassID(out Guid pClassID);
        [PreserveSig] int IsDirty();
        void Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);
        void Save([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, [MarshalAs(UnmanagedType.Bool)] bool fRemember);
        void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string pszFileName);
        void GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string ppszFileName);
    }

    public static void Create(string lnkPath, string target, string description)
    {
        IShellLinkW link = (IShellLinkW)new ShellLink();
        link.SetPath(target);
        link.SetWorkingDirectory(Path.GetDirectoryName(target));
        link.SetDescription(description);
        link.SetIconLocation(target, 0);
        ((IPersistFile)link).Save(lnkPath, true);
    }
}

static class Installer
{
    public static bool IsAppRunning()
    {
        try
        {
            return Process.GetProcessesByName("OdysseyLidLed").Length > 0;
        }
        catch
        {
            return false;
        }
    }

    public static void Install(bool desktop, bool startup, bool launch)
    {
        if (IsAppRunning())
            throw new InvalidOperationException("Feche o aplicativo " + SetupInfo.AppName + " antes de instalar.");

        string dir = SetupInfo.InstallDir;
        Directory.CreateDirectory(dir);

        // extrai o aplicativo embutido
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Payload.exe"))
        {
            if (s == null) throw new InvalidOperationException("Payload do aplicativo nao encontrado.");
            using (FileStream f = File.Create(SetupInfo.ExePath))
                s.CopyTo(f);
        }

        // copia o proprio instalador como desinstalador
        string self = Application.ExecutablePath;
        if (!string.Equals(self, SetupInfo.UninstallPath, StringComparison.OrdinalIgnoreCase))
            File.Copy(self, SetupInfo.UninstallPath, true);

        // atalhos (remove os nomes usados pela versao 1.0)
        Shortcut.Create(SetupInfo.StartMenuPath, SetupInfo.ExePath, SetupInfo.AppName);
        if (desktop)
            Shortcut.Create(SetupInfo.DesktopPath, SetupInfo.ExePath, SetupInfo.AppName);
        else
            TryDelete(SetupInfo.DesktopPath);

        TryDelete(SetupInfo.LegacyStartMenuPath);
        TryDelete(SetupInfo.LegacyDesktopPath);

        // inicializacao com o Windows
        SetupInfo.StartupEnabled = startup;

        // registro de desinstalacao
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(SetupInfo.UninstallKey))
        {
            k.SetValue("DisplayName", SetupInfo.AppName);
            k.SetValue("DisplayVersion", SetupInfo.Version);
            k.SetValue("Publisher", "OdysseyLidLed");
            k.SetValue("InstallLocation", dir);
            k.SetValue("DisplayIcon", SetupInfo.ExePath);
            k.SetValue("UninstallString", "\"" + SetupInfo.UninstallPath + "\" /uninstall");
            k.SetValue("QuietUninstallString", "\"" + SetupInfo.UninstallPath + "\" /silent-uninstall");
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);

            long size = 0;
            try
            {
                foreach (string file in Directory.GetFiles(dir))
                    size += new FileInfo(file).Length;
            }
            catch
            {
            }
            k.SetValue("EstimatedSize", (int)Math.Max(1, size / 1024), RegistryValueKind.DWord);
        }

        if (launch) Process.Start(SetupInfo.ExePath);
    }

    public static void Uninstall()
    {
        if (IsAppRunning())
            throw new InvalidOperationException("Feche o aplicativo " + SetupInfo.AppName + " antes de desinstalar.");

        SetupInfo.StartupEnabled = false;
        TryDelete(SetupInfo.DesktopPath);
        TryDelete(SetupInfo.StartMenuPath);
        TryDelete(SetupInfo.LegacyDesktopPath);
        TryDelete(SetupInfo.LegacyStartMenuPath);
        try
        {
            Registry.CurrentUser.DeleteSubKeyTree(SetupInfo.UninstallKey, false);
        }
        catch
        {
        }

        string dir = SetupInfo.InstallDir;
        try
        {
            foreach (string file in Directory.GetFiles(dir))
            {
                if (!string.Equals(file, SetupInfo.UninstallPath, StringComparison.OrdinalIgnoreCase))
                    TryDelete(file);
            }
        }
        catch
        {
        }

        string self = SetupInfo.UninstallPath;
        string args = "/c ping 127.0.0.1 -n 3 >nul & del /f /q \"" + self + "\" & rmdir /s /q \"" + dir + "\"";
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", args);
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            Process.Start(psi);
        }
        catch
        {
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch
        {
        }
    }
}

static class SetupProgram
{
    [STAThread]
    private static int Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0].Trim().ToLowerInvariant() : "";

        if (mode == "--preview")
        {
            string path = args.Length > 1 ? args[1] : "setup_preview.png";
            return Preview(path);
        }

        if (mode == "/silent")
        {
            try
            {
                Installer.Install(true, true, false);
                return 0;
            }
            catch
            {
                return 1;
            }
        }

        if (mode == "/silent-uninstall")
        {
            try
            {
                Installer.Uninstall();
                return 0;
            }
            catch
            {
                return 1;
            }
        }

        if (mode == "/uninstall")
        {
            DialogResult r = MessageBox.Show(
                "Remover o " + SetupInfo.AppName + " deste computador?",
                SetupInfo.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r == DialogResult.Yes)
            {
                try
                {
                    Installer.Uninstall();
                    MessageBox.Show(SetupInfo.AppName + " removido.", SetupInfo.AppName,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Nao foi possivel remover:\n\n" + ex.Message,
                        SetupInfo.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            return 0;
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new SetupForm());
        return 0;
    }

    private static int Preview(string path)
    {
        Application.EnableVisualStyles();
        SetupForm form = new SetupForm();
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-4000, -4000);
        form.ShowInTaskbar = false;
        form.Show();
        Application.DoEvents();
        using (Bitmap bmp = new Bitmap(form.Width, form.Height))
        {
            form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
            bmp.Save(path, ImageFormat.Png);
        }
        form.Close();
        return 0;
    }
}

class SetupForm : Form
{
    private const int WM_NCLBUTTONDOWN = 0xA1;
    private const int HTCAPTION = 2;

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private float _scale = 1f;
    private bool _installed;
    private bool _justInstalled;
    private bool _busy;

    private bool _optDesktop = true;
    private bool _optStartup = true;
    private bool _optLaunch = true;

    private Rectangle _logoRect;
    private Rectangle _closeRect;
    private Rectangle _primaryRect;
    private Rectangle _secondaryRect;
    private Rectangle _rowDesktop;
    private Rectangle _rowStartup;
    private Rectangle _rowLaunch;

    private bool _hoverPrimary;
    private bool _hoverSecondary;
    private bool _hoverClose;
    private int _hoverRow = -1;

    private readonly Color _bgTop = Color.FromArgb(20, 22, 28);
    private readonly Color _bgBottom = Color.FromArgb(7, 8, 10);
    private readonly Color _accent = Color.FromArgb(232, 46, 38);
    private string _status;

    public SetupForm()
    {
        Text = SetupInfo.AppName + " - Instalador";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;
        DoubleBuffered = true;
        BackColor = _bgBottom;
        KeyPreview = true;

        try
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) _scale = g.DpiX / 96f;
        }
        catch
        {
            _scale = 1f;
        }

        ClientSize = new Size(S(480), S(580));
        _installed = SetupInfo.IsInstalled;
        _status = _installed ? "Ja instalado." : "Pronto para instalar.";

        if (SetupInfo.StartupEnabled) _optStartup = true;
        else _optStartup = _installed ? false : true;
        _optDesktop = File.Exists(SetupInfo.DesktopPath) || !_installed;

        try
        {
            Icon ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (ico != null) Icon = ico;
        }
        catch
        {
        }

        LayoutRects();
    }

    private int S(float v)
    {
        return (int)Math.Round(v * _scale);
    }

    private void LayoutRects()
    {
        _logoRect = new Rectangle(S(165), S(30), S(150), S(108));
        _closeRect = new Rectangle(S(438), S(16), S(28), S(28));
        _primaryRect = new Rectangle(S(40), S(440), S(400), S(46));
        _secondaryRect = new Rectangle(S(40), S(498), S(400), S(36));
        _rowDesktop = new Rectangle(S(50), S(266), S(380), S(34));
        _rowStartup = new Rectangle(S(50), S(304), S(380), S(34));
        _rowLaunch = new Rectangle(S(50), S(342), S(380), S(34));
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
        using (LinearGradientBrush bg = new LinearGradientBrush(
            ClientRectangle, _bgTop, _bgBottom, LinearGradientMode.Vertical))
        {
            e.Graphics.FillRectangle(bg, ClientRectangle);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        DrawRadialGlow(g, new RectangleF(S(130), S(0), S(220), S(180)),
            Color.FromArgb(26, 220, 35, 30));

        using (Pen border = new Pen(Color.FromArgb(38, 41, 49), 1f))
        using (GraphicsPath path = RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), S(18)))
            g.DrawPath(border, path);

        LogoArt.Draw(g, _logoRect, true, false, 0.5f);

        using (Font title = new Font("Segoe UI", 16f, FontStyle.Bold))
        using (Brush b = new SolidBrush(Color.FromArgb(236, 238, 243)))
            DrawCentered(g, SetupInfo.AppName, title, b, new RectangleF(0, S(150), ClientSize.Width, S(28)));

        using (Font sub = new Font("Segoe UI", 9.5f))
        using (Brush b = new SolidBrush(Color.FromArgb(120, 126, 139)))
            DrawCentered(g, "INSTALADOR", sub, b, new RectangleF(0, S(180), ClientSize.Width, S(20)));

        using (Font info = new Font("Segoe UI", 8.8f))
        using (Brush b = new SolidBrush(Color.FromArgb(142, 148, 160)))
        {
            string txt = "Instala o controle do LED do logo e do teclado para o usuario atual.\nNao precisa de administrador.";
            RectangleF r = new RectangleF(S(30), S(212), ClientSize.Width - S(60), S(44));
            StringFormat sf = new StringFormat();
            sf.Alignment = StringAlignment.Center;
            g.DrawString(txt, info, b, r, sf);
        }

        // cartao com opcoes
        Rectangle card = new Rectangle(S(34), S(256), ClientSize.Width - S(68), S(128));
        using (GraphicsPath cp = RoundedRect(card, S(12)))
        using (SolidBrush cb = new SolidBrush(Color.FromArgb(22, 24, 30)))
            g.FillPath(cb, cp);
        using (Pen cp = new Pen(Color.FromArgb(34, 37, 45), 1f))
        using (GraphicsPath p = RoundedRect(card, S(12)))
            g.DrawPath(cp, p);

        DrawCheckRow(g, _rowDesktop, "Criar atalho na area de trabalho", _optDesktop, _hoverRow == 0);
        DrawCheckRow(g, _rowStartup, "Iniciar com o Windows", _optStartup, _hoverRow == 1);
        DrawCheckRow(g, _rowLaunch, "Abrir o aplicativo ao concluir", _optLaunch, _hoverRow == 2);

        using (Font st = new Font("Segoe UI", 9f))
        using (Brush b = new SolidBrush(_justInstalled ? Color.FromArgb(90, 200, 130) : Color.FromArgb(120, 126, 139)))
            DrawCentered(g, _status, st, b, new RectangleF(0, S(402), ClientSize.Width, S(22)));

        string primary = _justInstalled ? "Abrir aplicativo" : (_installed ? "Reinstalar" : "Instalar");
        DrawButton(g, _primaryRect, primary, true, _hoverPrimary);

        if (_installed && !_justInstalled)
        {
            DrawButton(g, _secondaryRect, "Desinstalar", false, _hoverSecondary);
        }
        else if (_justInstalled)
        {
            DrawButton(g, _secondaryRect, "Fechar", false, _hoverSecondary);
        }

        using (Font ver = new Font("Segoe UI", 7.5f))
        using (Brush b = new SolidBrush(Color.FromArgb(60, 64, 74)))
            DrawCentered(g, "Versao " + SetupInfo.Version, ver, b,
                new RectangleF(0, ClientSize.Height - S(28), ClientSize.Width, S(18)));

        if (_hoverClose)
        {
            using (SolidBrush hb = new SolidBrush(Color.FromArgb(32, 35, 42)))
                g.FillEllipse(hb, _closeRect);
        }
        using (Font closeFont = new Font("Segoe UI", 12f))
        using (Brush cb = new SolidBrush(_hoverClose ? Color.FromArgb(240, 242, 246) : Color.FromArgb(110, 115, 126)))
        {
            StringFormat cf = new StringFormat();
            cf.Alignment = StringAlignment.Center;
            cf.LineAlignment = StringAlignment.Center;
            g.DrawString("\u00D7", closeFont, cb, _closeRect, cf);
        }
    }

    private void DrawCheckRow(Graphics g, Rectangle row, string label, bool check, bool hover)
    {
        if (hover)
        {
            using (SolidBrush hb = new SolidBrush(Color.FromArgb(12, 255, 255, 255)))
            using (GraphicsPath hp = RoundedRect(new Rectangle(row.X + S(6), row.Y + S(2),
                row.Width - S(12), row.Height - S(4)), S(7)))
                g.FillPath(hb, hp);
        }

        Rectangle box = new Rectangle(row.X + S(14), row.Y + S(7), S(20), S(20));
        using (GraphicsPath bp = RoundedRect(box, S(6)))
        {
            using (SolidBrush bb = new SolidBrush(check ? _accent : Color.FromArgb(30, 33, 40)))
                g.FillPath(bb, bp);
            using (Pen bp2 = new Pen(check ? Color.FromArgb(255, 120, 105) : Color.FromArgb(55, 59, 69), 1f))
                g.DrawPath(bp2, bp);
        }
        if (check)
        {
            using (Pen tick = new Pen(Color.White, S(2.2f)))
            {
                tick.StartCap = LineCap.Round;
                tick.EndCap = LineCap.Round;
                g.DrawLine(tick, box.X + S(5), box.Y + S(10), box.X + S(9), box.Y + S(14));
                g.DrawLine(tick, box.X + S(9), box.Y + S(14), box.X + S(15), box.Y + S(6));
            }
        }

        using (Font f = new Font("Segoe UI", 9.2f))
        using (Brush b = new SolidBrush(Color.FromArgb(188, 193, 203)))
        {
            StringFormat sf = new StringFormat();
            sf.LineAlignment = StringAlignment.Center;
            g.DrawString(label, f, b, new RectangleF(box.Right + S(12), row.Y, row.Width - S(50), row.Height), sf);
        }
    }

    private void DrawButton(Graphics g, Rectangle r, string text, bool primary, bool hover)
    {
        using (GraphicsPath p = RoundedRect(r, S(10)))
        {
            if (primary)
            {
                Color c1 = hover ? Color.FromArgb(250, 70, 58) : Color.FromArgb(226, 44, 36);
                Color c2 = hover ? Color.FromArgb(210, 36, 30) : Color.FromArgb(178, 22, 18);
                using (LinearGradientBrush b = new LinearGradientBrush(r, c1, c2, LinearGradientMode.Vertical))
                    g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(90, 255, 120, 100), 1f))
                    g.DrawPath(pen, p);
            }
            else
            {
                using (SolidBrush b = new SolidBrush(hover ? Color.FromArgb(34, 37, 45) : Color.FromArgb(26, 28, 35)))
                    g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(48, 52, 62), 1f))
                    g.DrawPath(pen, p);
            }
        }

        using (Font f = new Font("Segoe UI", primary ? 10.5f : 9.2f, FontStyle.Bold))
        using (Brush b = new SolidBrush(primary ? Color.White : Color.FromArgb(180, 185, 196)))
            DrawCentered(g, text, f, b, r);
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

    private static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        GraphicsPath p = new GraphicsPath();
        int d = radius * 2;
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static void DrawCentered(Graphics g, string text, Font font, Brush brush, RectangleF rect)
    {
        StringFormat sf = new StringFormat();
        sf.Alignment = StringAlignment.Center;
        sf.LineAlignment = StringAlignment.Center;
        g.DrawString(text, font, brush, rect, sf);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool hp = _primaryRect.Contains(e.Location);
        bool hs = _secondaryRect.Contains(e.Location) && (_installed);
        bool hc = _closeRect.Contains(e.Location);
        int row = -1;
        if (_rowDesktop.Contains(e.Location)) row = 0;
        else if (_rowStartup.Contains(e.Location)) row = 1;
        else if (_rowLaunch.Contains(e.Location)) row = 2;

        if (hp != _hoverPrimary || hs != _hoverSecondary || hc != _hoverClose || row != _hoverRow)
        {
            _hoverPrimary = hp;
            _hoverSecondary = hs;
            _hoverClose = hc;
            _hoverRow = row;
            Cursor = (hp || hs || hc || row >= 0) ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverPrimary = _hoverSecondary = _hoverClose = false;
        _hoverRow = -1;
        Cursor = Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (_primaryRect.Contains(e.Location) || _secondaryRect.Contains(e.Location) ||
            _closeRect.Contains(e.Location) || _rowDesktop.Contains(e.Location) ||
            _rowStartup.Contains(e.Location) || _rowLaunch.Contains(e.Location))
            return;

        ReleaseCapture();
        SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || _busy) return;

        if (_closeRect.Contains(e.Location)) { Close(); return; }

        if (_rowDesktop.Contains(e.Location)) { _optDesktop = !_optDesktop; Invalidate(); return; }
        if (_rowStartup.Contains(e.Location)) { _optStartup = !_optStartup; Invalidate(); return; }
        if (_rowLaunch.Contains(e.Location)) { _optLaunch = !_optLaunch; Invalidate(); return; }

        if (_secondaryRect.Contains(e.Location) && _installed)
        {
            if (_justInstalled) { Close(); return; }
            if (AskUninstall()) DoUninstall();
            return;
        }

        if (_primaryRect.Contains(e.Location))
        {
            if (_justInstalled)
            {
                try { Process.Start(SetupInfo.ExePath); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, SetupInfo.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error); }
                return;
            }
            DoInstall();
        }
    }

    private bool AskUninstall()
    {
        return MessageBox.Show(this,
            "Remover o " + SetupInfo.AppName + " deste computador?",
            SetupInfo.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }

    private void DoInstall()
    {
        _busy = true;
        Cursor = Cursors.WaitCursor;
        try
        {
            Installer.Install(_optDesktop, _optStartup, _optLaunch);
            _installed = true;
            _justInstalled = true;
            _status = "Instalado com sucesso.";
        }
        catch (Exception ex)
        {
            _status = "Falha na instalacao.";
            MessageBox.Show(this, "Nao foi possivel instalar:\n\n" + ex.Message,
                SetupInfo.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _busy = false;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    private void DoUninstall()
    {
        _busy = true;
        Cursor = Cursors.WaitCursor;
        try
        {
            Installer.Uninstall();
            MessageBox.Show(this, SetupInfo.AppName + " removido.", SetupInfo.AppName,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Nao foi possivel remover:\n\n" + ex.Message,
                SetupInfo.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _busy = false;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) Close();
    }
}
