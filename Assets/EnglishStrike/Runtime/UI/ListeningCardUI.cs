using System;
using UnityEngine;
using UnityEngine.UI;

namespace EnglishStrike.UI
{
    /// <summary>Audio, hints and feedback only. Answers are exclusively physical robot shots.</summary>
    public sealed class ListeningCardUI : MonoBehaviour
    {
        [SerializeField] Text speakerLabel, questionLabel, hintLabel, progressLabel, hintButtonLabel;
        [SerializeField] Button replayButton, hintButton;
        Action replay, hints;
        bool keyboardLabels;
        public void UseKeyboardLabels() => keyboardLabels = true;
        public void Bind(Text speaker, Text question, Text hint, Text progress, Text hintCaption, Button replayControl, Button hintControl)
        {
            Unbind();
            speakerLabel = speaker; questionLabel = question; hintLabel = hint;
            progressLabel = progress; hintButtonLabel = hintCaption; replayButton = replayControl; hintButton = hintControl;
            replayButton.onClick.AddListener(Replay); hintButton.onClick.AddListener(ToggleHints);
        }
        public void ShowQuestion(string english, string chinese, int index, int count, bool hintsOn, Action onReplay, Action onHints,
            bool textPrompt = false)
        {
            replay = onReplay; hints = onHints;
            hintButton.gameObject.SetActive(true);
            speakerLabel.text = textPrompt ? "Read & shoot" : keyboardLabels ? "Listening" : "TOBY / LISTEN & SHOOT";
            questionLabel.text = keyboardLabels && english?.StartsWith("VOICE NOT READY", StringComparison.Ordinal) == true ? "Audio unavailable" : english;
            hintLabel.text = hintsOn ? chinese : keyboardLabels ? string.Empty : "Aim at the matching robot. Shoot to answer.";
            hintButtonLabel.text = keyboardLabels ? (hintsOn ? "H  Hide hint" : "H  Hint") : hintsOn ? "HINT ON" : "HINT";
            progressLabel.text = count > 0 ? (keyboardLabels ? "" : "QUESTION ") + Mathf.Min(index + 1, count) + " / " + count : "AUDIO CHECK";
            gameObject.SetActive(true);
        }
        public void ShowVocabulary(string word, string chinese, string theme, Action onReplay)
        {
            replay = onReplay;
            hints = null;
            speakerLabel.text = theme ?? "Vocabulary";
            questionLabel.text = word;
            hintLabel.text = chinese ?? string.Empty;
            progressLabel.text = theme == null ? string.Empty : "G3";
            hintButton.gameObject.SetActive(false);
            gameObject.SetActive(true);
        }
        public void Replay() { if (isActiveAndEnabled) replay?.Invoke(); }
        public void ToggleHints() { if (isActiveAndEnabled) hints?.Invoke(); }
        void Unbind()
        {
            if (replayButton) replayButton.onClick.RemoveListener(Replay);
            if (hintButton) hintButton.onClick.RemoveListener(ToggleHints);
        }
        void OnDestroy() { Unbind(); replay = hints = null; }
        public void Hide() => gameObject.SetActive(false);
    }
}
