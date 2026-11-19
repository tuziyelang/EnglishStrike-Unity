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
        public const string PreferenceKey = PREF_KEY;

        public static ButtonLayoutData Load()
        {
            if (PlayerPrefs.HasKey(PREF_KEY))
            {
                try { return Sanitize(JsonUtility.FromJson<ButtonLayoutData>(PlayerPrefs.GetString(PREF_KEY))); }
                catch { /* fall through to defaults */ }
            }
            return Defaults();
        }

        public static void Save(ButtonLayoutData data)
        {
            PlayerPrefs.SetString(PREF_KEY, JsonUtility.ToJson(Sanitize(data)));
            PlayerPrefs.Save();
        }

        public static void ResetToDefaults()
        {
            PlayerPrefs.DeleteKey(PREF_KEY);
            PlayerPrefs.Save();
        }

        public static ButtonLayoutData Sanitize(ButtonLayoutData data)
        {
            var result = Defaults();
            foreach (var entry in result.buttons)
            {
                var saved = data?.buttons?.Find(b => b != null && b.id == entry.id);
                if (saved == null) continue;
                entry.size = FiniteClamp(saved.size, .05f, .2f, entry.size);
                float half = entry.size / 2;
                entry.x = FiniteClamp(saved.x, half, 1 - half, entry.x);
                entry.y = FiniteClamp(saved.y, half, .9f - half, entry.y);
                entry.alpha = FiniteClamp(saved.alpha, .2f, 1, .55f);
            }
            return result;
        }

        static float FiniteClamp(float value, float min, float max, float fallback) =>
            Mathf.Clamp(float.IsNaN(value) || float.IsInfinity(value) ? fallback : value, min, max);

        public static ButtonLayoutData Defaults()
        {
            var d = new ButtonLayoutData();
            // Matches the CoD-Mobile layout from the UI design
            d.buttons.Add(new ButtonLayoutData.ButtonEntry { id = "Fire", x = .865f, y = .30f, size = .115f });
            d.buttons.Add(new ButtonLayoutData.ButtonEntry { id = "Aim", x = .745f, y = .22f, size = .075f });
            d.buttons.Add(new ButtonLayoutData.ButtonEntry { id = "Jump", x = .885f, y = .55f, size = .070f });
            d.buttons.Add(new ButtonLayoutData.ButtonEntry { id = "Crouch", x = .755f, y = .08f, size = .070f });
            d.buttons.Add(new ButtonLayoutData.ButtonEntry { id = "Reload", x = .865f, y = .13f, size = .070f });
            d.buttons.Add(new ButtonLayoutData.ButtonEntry { id = "Sprint", x = .195f, y = .34f, size = .065f });
            foreach (var entry in d.buttons) entry.alpha = .55f;
            return d;
        }
    }
}
