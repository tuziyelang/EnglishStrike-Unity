using System;
using UnityEngine;

namespace EnglishStrike
{
    [Serializable]
    public sealed class Phrase
    {
        public string id;
        public string english;
        public string chinese;
        public string audioPath;
        public string audioStatus;
    }

    [Serializable]
    public sealed class CommandEntry
    {
        public string id;
        public string english;
        public string chinese;
        public string audioStatus;
    }

    [Serializable]
    public sealed class DialogueContent
    {
        public int schemaVersion;
        public string scope;
        public Phrase[] phrases;
        public CommandEntry[] commands;
        public string[] letters;
    }

    /// <summary>
    /// Loads the English learning content (welcome-unit1.json) at runtime and
    /// provides phrase/command lookup for radio, NPC and terminal interactions.
    /// Audio files are not recorded yet: callers must handle HasAudio == false
    /// by falling back to subtitle display (see VoicePlayer).
    /// </summary>
    public sealed class EnglishDialogue : MonoBehaviour
    {
        public const string ResourceName = "welcome-unit1";
        public DialogueContent Content { get; private set; }
        public bool Loaded => Content != null;

        void Awake() { Load(); }

        public void Load()
        {
            var asset = Resources.Load<TextAsset>(ResourceName);
            if (asset == null)
            {
                Debug.LogWarning("[EnglishDialogue] " + ResourceName + ".json not found under a Resources folder.");
                return;
            }
            try { Content = JsonUtility.FromJson<DialogueContent>(asset.text); }
            catch (Exception e) { Debug.LogError("[EnglishDialogue] JSON parse failed: " + e.Message); }
            if (Content != null && Content.schemaVersion != 1)
                Debug.LogWarning("[EnglishDialogue] Unexpected schemaVersion " + Content.schemaVersion);
        }

        public Phrase GetPhrase(string id)
        {
            if (Content?.phrases == null) return null;
            foreach (var p in Content.phrases)
                if (p != null && p.id == id) return p;
            return null;
        }

        public CommandEntry GetCommand(string id)
        {
            if (Content?.commands == null) return null;
            foreach (var c in Content.commands)
                if (c != null && c.id == id) return c;
            return null;
        }

        /// <summary>True when a recorded voice file exists for this phrase.</summary>
        public bool HasAudio(Phrase phrase)
        {
            if (phrase == null || string.IsNullOrEmpty(phrase.audioPath)) return false;
            if (phrase.audioStatus == "NOT_RECORDED") return false;
            return Resources.Load<AudioClip>(System.IO.Path.ChangeExtension(phrase.audioPath, null)) != null;
        }
    }
}
