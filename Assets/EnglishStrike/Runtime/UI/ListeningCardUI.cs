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
        public void Bind(Text speaker, Text question, Text hint, Text progress, Text hintCaption, Button replayControl, Button hintControl)
        {
            Unbind();
            speakerLabel = speaker; questionLabel = question; hintLabel = hint;
            progressLabel = progress; hintButtonLabel = hintCaption; replayButton = replayControl; hintButton = hintControl;
            replayButton.onClick.AddListener(Replay); hintButton.onClick.AddListener(ToggleHints);
        }
        public void ShowQuestion(string english, string chinese, int index, int count, bool hintsOn, Action onReplay, Action onHints)
        {
            replay = onReplay; hints = onHints;
            speakerLabel.text = "TOBY / LISTEN & SHOOT";
            questionLabel.text = english; hintLabel.text = hintsOn ? chinese : "Aim at the matching robot. Shoot to answer.";
            hintButtonLabel.text = hintsOn ? "HINT ON" : "HINT";
            progressLabel.text = count > 0 ? "QUESTION " + Mathf.Min(index + 1, count) + " / " + count : "AUDIO CHECK";
            gameObject.SetActive(true);
        }
        void Replay() { if (isActiveAndEnabled) replay?.Invoke(); }
        void ToggleHints() { if (isActiveAndEnabled) hints?.Invoke(); }
        void Unbind()
        {
            if (replayButton) replayButton.onClick.RemoveListener(Replay);
            if (hintButton) hintButton.onClick.RemoveListener(ToggleHints);
        }
        void OnDestroy() { Unbind(); replay = hints = null; }
        public void Hide() => gameObject.SetActive(false);
    }
}
