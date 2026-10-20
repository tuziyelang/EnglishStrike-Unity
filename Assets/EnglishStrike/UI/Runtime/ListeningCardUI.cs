// English Strike: Listening task card UI (redesign per Art Reference 04).
// Top-center card, never blocks the crosshair: question line, big play button,
// up to 4 word options (A/B/C/D), progress dots, replay button.
// Feedback: correct = green flash + stars; wrong = gentle orange shake + retry.
// This is pure view code. Question flow / scoring / saves stay in
// ListeningCombatDirector, which drives this card through the public API.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EnglishStrike.UI
{
    public sealed class ListeningCardUI : MonoBehaviour
    {
        [Header("Card root")]
        [SerializeField] GameObject cardRoot;
        [SerializeField] TMP_Text titleLabel;        // "LISTENING TASK"
        [SerializeField] TMP_Text questionLabel;     // e.g. "What word did you hear?"
        [SerializeField] Button playButton;          // plays the prompt audio
        [SerializeField] Button replayButton;        // replay (limited by director)

        [Header("Options (A-D)")]
        [SerializeField] Button[] optionButtons;     // up to 4
        [SerializeField] TMP_Text[] optionLabels;
        [SerializeField] Image[] optionBackgrounds;

        [Header("Progress")]
        [SerializeField] Image[] progressDots;       // one per question in the round
        [SerializeField] TMP_Text progressLabel;     // e.g. "QUESTION 2 / 5"

        [Header("Feedback")]
        [SerializeField] GameObject correctPanel;    // green check + "GREAT!"
        [SerializeField] TMP_Text rewardLabel;       // e.g. "+20 XP · SHIELD +1"
        [SerializeField] GameObject tryAgainPanel;   // gentle "TRY AGAIN"

        [Header("Hint (Chinese help, OFF by default)")]
        [SerializeField] Button hintButton;
        [SerializeField] TMP_Text hintLabel;

        [Header("Colors")]
        [SerializeField] Color optionNormal = new Color(0.12f, 0.16f, 0.22f, 0.92f);
        [SerializeField] Color optionCorrect = new Color(0.15f, 0.65f, 0.3f);
        [SerializeField] Color optionWrong = new Color(0.9f, 0.45f, 0.15f);

        public event Action OnPlayPressed;
        public event Action OnReplayPressed;
        public event Action<int> OnOptionChosen;     // index into options
        public event Action OnHintPressed;

        List<string> currentOptions = new List<string>();
        bool locked;

        void Awake()
        {
            playButton.onClick.AddListener(() => OnPlayPressed?.Invoke());
            replayButton.onClick.AddListener(() => OnReplayPressed?.Invoke());
            hintButton.onClick.AddListener(() => OnHintPressed?.Invoke());
            for (int i = 0; i < optionButtons.Length; i++)
            {
                int idx = i;
                optionButtons[i].onClick.AddListener(() =>
                {
                    if (!locked) OnOptionChosen?.Invoke(idx);
                });
            }
            cardRoot.SetActive(false);
        }

        /// <summary>Show a new question. options: 2-4 English words/phrases.</summary>
        public void ShowQuestion(string question, IReadOnlyList<string> options,
            int questionIndex, int questionCount, string hintZh)
        {
            cardRoot.SetActive(true);
            locked = false;
            correctPanel.SetActive(false);
            tryAgainPanel.SetActive(false);
            questionLabel.text = question;
            progressLabel.text = $"QUESTION {questionIndex + 1} / {questionCount}";

            currentOptions.Clear();
            for (int i = 0; i < optionButtons.Length; i++)
            {
                bool has = i < options.Count;
                optionButtons[i].gameObject.SetActive(has);
                if (has)
                {
                    currentOptions.Add(options[i]);
                    optionLabels[i].text = options[i];
                    optionBackgrounds[i].color = optionNormal;
                    optionButtons[i].interactable = true;
                }
            }

            for (int i = 0; i < progressDots.Length; i++)
            {
                bool has = i < questionCount;
                progressDots[i].gameObject.SetActive(has);
                if (has)
                    progressDots[i].color = i < questionIndex ? optionCorrect
                        : i == questionIndex ? Color.white : new Color(1, 1, 1, 0.25f);
            }

            // Chinese help stays hidden until the player taps the hint button.
            hintLabel.text = hintZh ?? "";
            hintLabel.gameObject.SetActive(false);
            hintButton.gameObject.SetActive(!string.IsNullOrEmpty(hintZh));
        }

        public void ShowHint()
        {
            hintLabel.gameObject.SetActive(true);
            hintButton.gameObject.SetActive(false);
        }

        /// <summary>Correct answer feedback. rewardText may be empty.</summary>
        public void ShowCorrect(int chosenIndex, string rewardText)
        {
            locked = true;
            if (chosenIndex >= 0 && chosenIndex < optionBackgrounds.Length)
                optionBackgrounds[chosenIndex].color = optionCorrect;
            correctPanel.SetActive(true);
            rewardLabel.text = rewardText ?? "";
        }

        /// <summary>Wrong answer: gentle feedback, card stays open for retry.</summary>
        public void ShowTryAgain(int chosenIndex)
        {
            if (chosenIndex >= 0 && chosenIndex < optionBackgrounds.Length)
                optionBackgrounds[chosenIndex].color = optionWrong;
            if (chosenIndex >= 0 && chosenIndex < optionButtons.Length)
                optionButtons[chosenIndex].interactable = false; // can't re-pick same wrong one
            tryAgainPanel.SetActive(true);
        }

        public void HideTryAgain() => tryAgainPanel.SetActive(false);

        public void HideCard() => cardRoot.SetActive(false);

        public void SetReplayEnabled(bool enabled) => replayButton.interactable = enabled;
    }
}
