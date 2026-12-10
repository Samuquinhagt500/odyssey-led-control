using System;

namespace OdysseyLed
{
    /// <summary>Informacoes compartilhadas pelo aplicativo e pelo instalador.</summary>
    public static class AppInfo
    {
        public const string DisplayName = "Odyssey LED Control";
        public const string Version = "1.1.0";

        // Nomes mantidos por compatibilidade com a versao 1.0.
        public const string ExeName = "OdysseyLidLed.exe";
        public const string RunValue = "OdysseyLidLed";
        public const string DataFolderName = "OdysseyLidLed";
        public const string UninstallKeyName = "OdysseyLidLed";

        public const string LegacyShortcutName = "Odyssey Lid LED";
        public const string ShortcutName = DisplayName;
    }
}
