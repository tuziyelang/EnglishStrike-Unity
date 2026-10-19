using System;
using System.Collections.Generic;
using UnityEngine;

namespace EnglishStrike
{
    /// <summary>
    /// Per-button layout customization: position, size, transparency.
    /// Persisted as JSON in PlayerPrefs. Island-War pattern.
    /// </summary>
    [Serializable]
    public class ButtonLayoutData
    {
        public List<ButtonEntry> buttons = new List<ButtonEntry>();
        [Serializable]
        public class ButtonEntry
        {
            public string id;
            public float x, y;      // center position (0-1 normalized)
            public float size;      // diameter (0-1 normalized)
            public float alpha = 1; // transparency 0-1
        }
    }

    public static class ButtonLayoutManager
    {
        const string PREF_KEY = "EnglishStrike_ButtonLayout_v1";

        public static ButtonLayoutData Load()
        {
            if (PlayerPrefs.HasKey(PREF_KEY))
            {
                try { return JsonUtility.FromJson<ButtonLayoutData>(PlayerPrefs.GetString(PREF_KEY)); }
                catch { /* fall through to defaults */ }
            }
            return Defaults();
        }

        public static void Save(ButtonLayoutData data)
        {
            PlayerPrefs.SetString(PREF_KEY, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static void ResetToDefaults()
        {
            PlayerPrefs.DeleteKey(PREF_KEY);
            PlayerPrefs.Save();
        }

        static ButtonLayoutData Defaults()
        {
            var d = new ButtonLayoutData();
            // Matches the CoD-Mobile layout from the UI design
            d.buttons.Add(new ButtonLayoutData.ButtonEntry { id = "Fire", x = .865f, y = .30f, size = .115f });
            d.buttons.Add(new ButtonLayoutData.ButtonEntry { id = "Aim", x = .745f, y = .22f, size = .075f });
            d.buttons.Add(new ButtonLayoutData.ButtonEntry { id = "Jump", x = .885f, y = .55f, size = .070f });
            d.buttons.Add(new ButtonLayoutData.ButtonEntry { id = "Crouch", x = .755f, y = .08f, size = .070f });
            d.buttons.Add(new ButtonLayoutData.ButtonEntry { id = "Reload", x = .865f, y = .13f, size = .070f });
            d.buttons.Add(new ButtonLayoutData.ButtonEntry { id = "Sprint", x = .195f, y = .34f, size = .065f });
            return d;
        }
    }
}
