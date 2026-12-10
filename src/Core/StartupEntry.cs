using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace OdysseyLed.Core
{
    /// <summary>Entrada de inicializacao automatica em HKCU (sem administrador).</summary>
    public static class StartupEntry
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    return key != null && key.GetValue(AppInfo.RunValue) != null;
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetEnabled(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (enabled)
                    key.SetValue(AppInfo.RunValue,
                        "\"" + Application.ExecutablePath + "\" --startup");
                else
                    key.DeleteValue(AppInfo.RunValue, false);
            }
        }
    }
}
