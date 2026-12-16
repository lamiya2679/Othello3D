// GameSettings.cs - player settings saved with PlayerPrefs.
using UnityEngine;

namespace OthelloArena
{
    public static class GameSettings
    {
        static float F(string k, float d) => PlayerPrefs.GetFloat("othello." + k, d);
        static int I(string k, int d) => PlayerPrefs.GetInt("othello." + k, d);
        static string S(string k, string d) => PlayerPrefs.GetString("othello." + k, d);
        static void Set(string k, float v) { PlayerPrefs.SetFloat("othello." + k, v); PlayerPrefs.Save(); }
        static void Set(string k, int v) { PlayerPrefs.SetInt("othello." + k, v); PlayerPrefs.Save(); }
        static void Set(string k, string v) { PlayerPrefs.SetString("othello." + k, v); PlayerPrefs.Save(); }

        public static float MasterVolume { get => F("master", 0.8f); set => Set("master", value); }
        public static float MusicVolume { get => F("music", 0.45f); set => Set("music", value); }
        public static float SfxVolume { get => F("sfx", 0.9f); set => Set("sfx", value); }
        public static bool ShowHints { get => I("hints", 1) == 1; set => Set("hints", value ? 1 : 0); }
        public static bool CameraMotion { get => I("cammotion", 1) == 1; set => Set("cammotion", value ? 1 : 0); }
        public static bool UsePython { get => I("python", 1) == 1; set => Set("python", value ? 1 : 0); }
        public static int Quality { get => I("quality", 2); set => Set("quality", value); }
        public static float AnimSpeed { get => F("animspeed", 1f); set => Set("animspeed", value); }
        public static int Depth { get => I("depth", 4); set => Set("depth", value); }
        public static string PythonDirOverride { get => S("pythondir", ""); set => Set("pythondir", value); }

        // human avatar
        public static string PlayerName { get => S("name", "Player"); set => Set("name", value); }
        public static Gender AvatarGender { get => (Gender)I("gender", 1); set => Set("gender", (int)value); }
        public static int AvatarOutfit { get => I("outfit", 0); set => Set("outfit", value); }
    }
}
