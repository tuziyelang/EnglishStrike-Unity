using System;
using System.Collections.Generic;

namespace EnglishStrike
{
    [Serializable] public sealed class GameSettings
    {
        public float sensitivity = 0.13f;
        public float effectsVolume = 0.75f;
        public float voiceVolume = 0.85f;
        public int quality = 1;
        public int targetFps = 30;
        public bool chineseHelp = false;
    }
    [Serializable] public sealed class WordProgress
    {
        public string id;
        public int correct;
        public int incorrect;
        public string lastWrongAnswer;
    }
    [Serializable] public sealed class SaveData
    {
        public int schemaVersion = 1;
        public string levelId = "A_CombatLab";
        public float x = 0, y = 0.1f, z = -16;
        public float yaw;
        public float health = 100;
        public int magazine = 24, reserve = 144;
        public int experience;
        public bool extracted;
        public string equippedWeapon = "XR24";
        public int rotaryMagazine = 60, rotaryReserve = 180;
        public List<string> defeated = new List<string>();
        public bool grade3RouteStarted;
        public List<WordProgress> english = new List<WordProgress>();
        public ListeningProgress listening = new ListeningProgress();
        public GameSettings settings = new GameSettings();
        public void Validate()
        {
            if (schemaVersion != 1) throw new InvalidOperationException("Unsupported save schema");
            if (settings == null) settings = new GameSettings();
            if (defeated == null) defeated = new List<string>();
            if (english == null) english = new List<WordProgress>();
            if (listening == null) listening = new ListeningProgress();
            listening.Validate();
            if (float.IsNaN(x) || float.IsInfinity(x) || float.IsNaN(y) || float.IsInfinity(y) ||
                float.IsNaN(z) || float.IsInfinity(z)) { x = 0; y = 0.1f; z = -16; }
            if (float.IsNaN(yaw) || float.IsInfinity(yaw)) yaw = 0;
            health = float.IsNaN(health) ? 100 : Math.Max(1, Math.Min(100, health));
            magazine = Math.Max(0, Math.Min(24, magazine));
            reserve = Math.Max(0, Math.Min(9999, reserve));
            rotaryMagazine = Math.Max(0, Math.Min(60, rotaryMagazine));
            rotaryReserve = Math.Max(0, Math.Min(9999, rotaryReserve));
            experience = Math.Max(0, experience);
            settings.sensitivity = float.IsNaN(settings.sensitivity) ? .13f : Math.Max(.04f, Math.Min(.35f, settings.sensitivity));
            settings.quality = Math.Max(0, Math.Min(2, settings.quality));
            settings.targetFps = settings.targetFps == 60 ? 60 : 30;
            settings.effectsVolume = ClampVolume(settings.effectsVolume);
            settings.voiceVolume = ClampVolume(settings.voiceVolume);
        }
        static float ClampVolume(float value) => float.IsNaN(value) ? .8f : Math.Max(0, Math.Min(1, value));
    }
}
