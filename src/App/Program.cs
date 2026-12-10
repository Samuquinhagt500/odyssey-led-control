using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using OdysseyLed.Core;
using OdysseyLed.Hardware;
using OdysseyLed.UI;

namespace OdysseyLed
{
    internal static class Program
    {
        private const uint AttachParentProcess = 0xFFFFFFFF;
        private const int StdOutputHandle = -11;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(uint processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetStdHandle(int handle);

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length == 0) return RunGui();

            // Quando iniciado pelo Explorer nao existe console; quando iniciado
            // pelo cmd/PowerShell os handles ja sao herdados. So anexamos quando
            // o handle padrao e invalido, para nao quebrar pipes e redirecionamentos.
            EnsureConsole();

            string mode = args[0] == null ? string.Empty : args[0].Trim().ToLowerInvariant();

            if (mode == "--preview") return Preview(args);

            try
            {
                if (mode == "on" || mode == "off" || mode == "toggle")
                    return SetLidFromCli(mode);

                if (mode == "--kbd" || mode == "kbd" || mode.StartsWith("--kbd="))
                    return KeyboardFromCli(args);

                if (mode == "--all" || mode == "all" || mode.StartsWith("--all="))
                    return AllFromCli(args);

                if (mode == "--startup")
                    return ApplyStartup();

                if (mode == "--status" || mode == "status")
                    return StatusFromCli();

                if (mode == "--version" || mode == "-v" || mode == "version")
                {
                    Say(AppInfo.DisplayName + " " + AppInfo.Version);
                    return 0;
                }

                if (mode == "--help" || mode == "-h" || mode == "/?" || mode == "help")
                {
                    PrintUsage();
                    return 0;
                }

                return Fail(1, "Argumento invalido. Use --help para ver as opcoes.");
            }
            catch (Exception ex)
            {
                return Fail(4, "Erro inesperado: " + ex.Message);
            }
        }

        private static int RunGui()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }

        private static int SetLidFromCli(string mode)
        {
            AppSettings settings = SettingsStore.Load();

            bool target;
            if (mode == "on") target = true;
            else if (mode == "off") target = false;
            else target = !(settings.LidCaptured && settings.LidOn);

            SabiStatus status = SamsungSabi.SetLid(target);
            if (status != SabiStatus.Success)
                return Fail(StatusToExitCode(status), StatusMessage(status, "LED da tampa"));

            settings.LidOn = target;
            settings.LidCaptured = true;
            SettingsStore.Save(settings);

            Say(target ? "LED da tampa: ligado." : "LED da tampa: desligado.");
            return 0;
        }

        private static int KeyboardFromCli(string[] args)
        {
            string value = null;

            if (args[0].StartsWith("--kbd=", StringComparison.OrdinalIgnoreCase))
                value = args[0].Substring(6);
            else if (args.Length > 1 && !args[1].StartsWith("-"))
                value = args[1];

            if (string.IsNullOrEmpty(value))
            {
                KeyboardState state;
                SabiStatus read = SamsungSabi.GetKeyboard(out state);
                if (read != SabiStatus.Success)
                    return Fail(StatusToExitCode(read), StatusMessage(read, "teclado"));

                Say("Teclado: nivel " + state.Level + " de " + state.MaxLevel +
                    " (" + KeyboardLevels.CliDescription(state.Level) + ").");
                return 0;
            }

            int level;
            if (!TryParseKeyboardLevel(value, out level))
                return Fail(1, "Nivel do teclado invalido. Use 0, 1, 2 ou 3.");

            return SetKeyboardLevel(level, true);
        }

        private static bool TryParseKeyboardLevel(string value, out int level)
        {
            if (int.TryParse(value, out level))
                return KeyboardLevels.IsValid(level);

            string text = value.Trim().ToLowerInvariant();
            if (text == "off" || text == "desligado") { level = 0; return true; }
            if (text == "low" || text == "baixo") { level = 1; return true; }
            if (text == "medium" || text == "medio") { level = 2; return true; }
            if (text == "high" || text == "max" || text == "maximo") { level = 3; return true; }

            level = 0;
            return false;
        }

        private static int AllFromCli(string[] args)
        {
            string value = null;

            if (args[0].StartsWith("--all=", StringComparison.OrdinalIgnoreCase))
                value = args[0].Substring(6);
            else if (args.Length > 1)
                value = args[1];

            if (string.IsNullOrEmpty(value) ||
                (!value.Equals("off", StringComparison.OrdinalIgnoreCase) && value != "0"))
            {
                return Fail(1, "Uso: OdysseyLidLed.exe --all off");
            }

            AppSettings settings = SettingsStore.Load();
            SabiStatus lidStatus = SamsungSabi.SetLid(false);
            SabiStatus keyboardStatus = SamsungSabi.SetKeyboard(0);

            if (lidStatus == SabiStatus.Success)
            {
                settings.LidOn = false;
                settings.LidCaptured = true;
            }
            if (keyboardStatus == SabiStatus.Success)
            {
                settings.KeyboardLevel = 0;
                settings.KeyboardCaptured = true;
            }
            if (lidStatus == SabiStatus.Success || keyboardStatus == SabiStatus.Success)
                SettingsStore.Save(settings);

            if (lidStatus != SabiStatus.Success)
                return Fail(StatusToExitCode(lidStatus), StatusMessage(lidStatus, "LED da tampa"));

            if (keyboardStatus != SabiStatus.Success)
                return Fail(StatusToExitCode(keyboardStatus), StatusMessage(keyboardStatus, "teclado"));

            Say("Todos os LEDs: desligados.");
            return 0;
        }

        private static int SetKeyboardLevel(int level, bool save)
        {
            SabiStatus status = SamsungSabi.SetKeyboard(level);
            if (status != SabiStatus.Success)
                return Fail(StatusToExitCode(status), StatusMessage(status, "teclado"));

            if (save)
            {
                AppSettings settings = SettingsStore.Load();
                settings.KeyboardLevel = level;
                settings.KeyboardCaptured = true;
                SettingsStore.Save(settings);
            }

            Say("Teclado: nivel " + level + " (" + KeyboardLevels.CliDescription(level) + ").");
            return 0;
        }

        private static int StatusFromCli()
        {
            AppSettings settings = SettingsStore.Load();

            string lid;
            if (!settings.LidCaptured) lid = "desconhecido";
            else lid = settings.LidOn ? "ligado" : "desligado";

            Say("LED da tampa: " + lid + ".");
            Say("Iniciar com o Windows: " + (StartupEntry.IsEnabled() ? "sim" : "nao") + ".");

            KeyboardState state;
            SabiStatus status = SamsungSabi.GetKeyboard(out state);
            if (status == SabiStatus.Success)
                Say("Teclado: nivel " + state.Level + " de " + state.MaxLevel +
                    " (" + KeyboardLevels.CliDescription(state.Level) + ").");
            else
                Say("Teclado: indisponivel (" + StatusMessage(status, "teclado") + ")");

            Say("Preferencias: " + SettingsStore.FilePath);
            return 0;
        }

        private static int ApplyStartup()
        {
            if (!SettingsStore.Exists) return 0;

            AppSettings settings = SettingsStore.Load();
            int result = 0;

            if (settings.LidCaptured)
            {
                SabiStatus lid = SamsungSabi.SetLid(settings.LidOn);
                if (lid != SabiStatus.Success) result = StatusToExitCode(lid);
            }

            if (settings.KeyboardCaptured)
            {
                SabiStatus keyboard = SamsungSabi.SetKeyboard(settings.KeyboardLevel);
                if (keyboard != SabiStatus.Success && result == 0)
                    result = StatusToExitCode(keyboard);
            }

            return result;
        }

        private static int Preview(string[] args)
        {
            if (args.Length < 2) return 2;

            string path = args[1];
            bool lidOn = args.Length > 2 && args[2].Equals("on", StringComparison.OrdinalIgnoreCase);
            int keyboardLevel = 0;

            if (args.Length > 3)
            {
                int parsed;
                if (int.TryParse(args[3], out parsed) && parsed >= 0 && parsed <= 3)
                    keyboardLevel = parsed;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using (MainForm form = new MainForm(true))
            {
                form.SetPreviewState(lidOn, keyboardLevel);
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-4000, -4000);
                form.ShowInTaskbar = false;
                form.Show();
                Application.DoEvents();

                string directory = Path.GetDirectoryName(Path.GetFullPath(path));
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

                using (Bitmap bitmap = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(bitmap, new Rectangle(0, 0, form.Width, form.Height));
                    bitmap.Save(path, ImageFormat.Png);
                }
            }

            return 0;
        }

        private static int StatusToExitCode(SabiStatus status)
        {
            switch (status)
            {
                case SabiStatus.Success: return 0;
                case SabiStatus.InvalidArgument: return 1;
                case SabiStatus.InterfaceNotFound: return 2;
                case SabiStatus.DeviceOpenFailed: return 3;
                default: return 4;
            }
        }

        private static string StatusMessage(SabiStatus status, string target)
        {
            switch (status)
            {
                case SabiStatus.InterfaceNotFound:
                    return "Interface do driver Samsung (ACPI\\SAM0426) nao encontrada.";
                case SabiStatus.DeviceOpenFailed:
                    return "Nao foi possivel abrir o dispositivo Samsung.";
                case SabiStatus.InvalidArgument:
                    return "Valor invalido para " + target + ".";
                default:
                    return "O firmware recusou o comando do " + target + ".";
            }
        }

        private static void PrintUsage()
        {
            Say(AppInfo.DisplayName + " " + AppInfo.Version);
            Say("");
            Say("Uso:");
            Say("  OdysseyLidLed.exe                 abre a interface");
            Say("  OdysseyLidLed.exe on|off|toggle   controla o LED da tampa");
            Say("  OdysseyLidLed.exe --kbd 0..3      nivel do teclado (0=off, 3=maximo)");
            Say("  OdysseyLidLed.exe --kbd           consulta o nivel atual do teclado");
            Say("  OdysseyLidLed.exe --all off       desliga todos os LEDs");
            Say("  OdysseyLidLed.exe --startup       aplica as preferencias salvas");
            Say("  OdysseyLidLed.exe --status        mostra o estado conhecido");
            Say("  OdysseyLidLed.exe --version       mostra a versao");
            Say("");
            Say("Exemplos:");
            Say("  OdysseyLidLed.exe --kbd=2");
            Say("  OdysseyLidLed.exe --all off");
        }

        private static void Say(string message)
        {
            try { Console.WriteLine(message); }
            catch { }
        }

        private static int Fail(int code, string message)
        {
            try { Console.Error.WriteLine(message); }
            catch { }
            return code;
        }

        private static void EnsureConsole()
        {
            try
            {
                IntPtr handle = GetStdHandle(StdOutputHandle);
                if (handle == IntPtr.Zero || handle == new IntPtr(-1))
                    AttachConsole(AttachParentProcess);
            }
            catch
            {
            }
        }
    }
}
