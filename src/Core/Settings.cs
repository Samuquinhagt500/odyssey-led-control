using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace OdysseyLed.Core
{
    [DataContract]
    public sealed class AppSettings
    {
        [DataMember(Name = "lidOn", Order = 1)]
        public bool LidOn { get; set; }

        [DataMember(Name = "lidCaptured", Order = 2)]
        public bool LidCaptured { get; set; }

        [DataMember(Name = "keyboardLevel", Order = 3)]
        public int KeyboardLevel { get; set; }

        [DataMember(Name = "keyboardCaptured", Order = 4)]
        public bool KeyboardCaptured { get; set; }

        [DataMember(Name = "startWithWindows", Order = 5)]
        public bool StartWithWindows { get; set; }

        [DataMember(Name = "savedAt", Order = 6)]
        public string SavedAt { get; set; }
    }

    /// <summary>
    /// Preferencias locais do usuario, gravadas em
    /// %LOCALAPPDATA%\OdysseyLidLed\settings.json.
    /// </summary>
    public static class SettingsStore
    {
        public static string DirectoryPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    AppInfo.DataFolderName);
            }
        }

        public static string FilePath
        {
            get { return Path.Combine(DirectoryPath, "settings.json"); }
        }

        public static string LegacyStatePath
        {
            get { return Path.Combine(DirectoryPath, "state.txt"); }
        }

        public static bool Exists
        {
            get { return File.Exists(FilePath) || File.Exists(LegacyStatePath); }
        }

        public static AppSettings Load()
        {
            AppSettings settings = null;

            try
            {
                if (File.Exists(FilePath))
                {
                    using (FileStream stream = File.OpenRead(FilePath))
                    {
                        DataContractJsonSerializer serializer =
                            new DataContractJsonSerializer(typeof(AppSettings));
                        settings = serializer.ReadObject(stream) as AppSettings;
                    }
                }
            }
            catch
            {
                settings = null;
            }

            if (settings == null)
            {
                settings = new AppSettings();
                settings.KeyboardLevel = 0;
                settings.KeyboardCaptured = false;

                bool legacyLidOn;
                settings.LidCaptured = TryLoadLegacyLid(out legacyLidOn);
                settings.LidOn = legacyLidOn;
            }

            if (settings.KeyboardLevel < KeyboardLevels.MinLevel)
                settings.KeyboardLevel = KeyboardLevels.MinLevel;
            if (settings.KeyboardLevel > KeyboardLevels.MaxLevel)
                settings.KeyboardLevel = KeyboardLevels.MaxLevel;
            settings.StartWithWindows = StartupEntry.IsEnabled();
            return settings;
        }

        public static void Save(AppSettings settings)
        {
            if (settings == null) throw new ArgumentNullException("settings");

            if (settings.KeyboardLevel < KeyboardLevels.MinLevel)
                settings.KeyboardLevel = KeyboardLevels.MinLevel;
            if (settings.KeyboardLevel > KeyboardLevels.MaxLevel)
                settings.KeyboardLevel = KeyboardLevels.MaxLevel;
            settings.SavedAt = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");

            Directory.CreateDirectory(DirectoryPath);

            byte[] json;
            DataContractJsonSerializer serializer =
                new DataContractJsonSerializer(typeof(AppSettings));
            using (MemoryStream stream = new MemoryStream())
            {
                serializer.WriteObject(stream, settings);
                json = stream.ToArray();
            }

            string temp = FilePath + ".tmp";
            File.WriteAllBytes(temp, json);

            try
            {
                if (File.Exists(FilePath))
                    File.Replace(temp, FilePath, null);
                else
                    File.Move(temp, FilePath);
            }
            catch
            {
                File.Copy(temp, FilePath, true);
                try { File.Delete(temp); } catch { }
            }
        }

        private static bool TryLoadLegacyLid(out bool on)
        {
            on = false;
            try
            {
                if (!File.Exists(LegacyStatePath)) return false;
                string text = File.ReadAllText(LegacyStatePath).Trim();
                if (text == "1" || text.Equals("on", StringComparison.OrdinalIgnoreCase))
                {
                    on = true;
                    return true;
                }
                if (text == "0" || text.Equals("off", StringComparison.OrdinalIgnoreCase))
                    return true;
                return false;
            }
            catch
            {
                return false;
            }
        }
    }
}
