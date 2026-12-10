namespace OdysseyLed.Core
{
    /// <summary>Niveis de intensidade da retroiluminacao do teclado.</summary>
    public static class KeyboardLevels
    {
        public const int MinLevel = 0;
        public const int MaxLevel = 3;

        public static bool IsValid(int level)
        {
            return level >= MinLevel && level <= MaxLevel;
        }

        /// <summary>Nome sem acentos, seguro para a saida do console.</summary>
        public static string CliDescription(int level)
        {
            switch (level)
            {
                case 0: return "desligado";
                case 1: return "baixo";
                case 2: return "medio";
                case 3: return "maximo";
                default: return "desconhecido";
            }
        }

        /// <summary>Nome curto usado no CLI.</summary>
        public static string Description(int level)
        {
            switch (level)
            {
                case 0: return "desligado";
                case 1: return "baixo";
                case 2: return "m\u00E9dio";
                case 3: return "m\u00E1ximo";
                default: return "desconhecido";
            }
        }

        /// <summary>Rotulo exibido na interface.</summary>
        public static string Label(int level)
        {
            switch (level)
            {
                case 0: return "Off";
                case 1: return "Baixo";
                case 2: return "M\u00E9dio";
                case 3: return "M\u00E1ximo";
                default: return "";
            }
        }
    }
}
