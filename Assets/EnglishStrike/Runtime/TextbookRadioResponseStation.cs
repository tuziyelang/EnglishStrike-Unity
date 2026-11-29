using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EnglishStrike
{
    [Serializable]
    public sealed class TextbookRadioReplyProp
    {
        public Collider collider;
        public string phraseId;
    }

    /// <summary>
    /// Optional, inspector-wired two-prop radio exchange.
    /// Player aims at a real scene prop: Q previews its voiced response,
    /// E submits; T repeats the textbook question. No enemy word labels.
    /// Wrong replies do not damage the player or advance a learning score.
    /// This script does not auto-generate any low-detail geometry.
    /// </summary>
    public sealed class TextbookRadioResponseStation : MonoBehaviour
    {
        [SerializeField] string challengeId = "unit1-how-are-you";
        [SerializeField] bool startOnEnable;
        [SerializeField, Min(0.5f)] float reachMeters = 3f;
        [SerializeField] TextbookRadioReplyProp[] replyProps;

        static TextbookRadioResponseStation radioOwner;
        public static bool RadioOwned => radioOwner && radioOwner.ownsRadio;

        GameSession game;
        TextbookRadioChallenge challenge;
        bool ownsRadio, completed;
        int wrongAttempts;
        Coroutine feedback;
        public bool Completed => completed;
        public int WrongAttempts => wrongAttempts;

        void Start()
        {
            game = GameSession.Current;
            if (startOnEnable) Begin();
        }

        public bool Begin()
        {
            if (ownsRadio || completed || game == null || game.Paused ||
                (RadioOwned && radioOwner != this) ||
                game.dialogue == null || game.voice == null) return false;

            var catalog = TextbookRadioChallengeCatalog.Load();
            var candidate = catalog?.Find(challengeId);
            if (!TextbookRadioChallengeCatalog.IsGrounded(candidate, game.dialogue) ||
                !PropsMatch(candidate))
            {
                Debug.LogWarning("[TextbookRadioResponse] Task or scene reply props not configured: " + challengeId);
                return false;
            }

            challenge = candidate;
            radioOwner = this;
            ownsRadio = true;
            game.routeVocabulary?.SetExternalRadioActive(true);
            game.listening?.SuspendForExternalRadio();
            ReplayQuestion();
            return true;
        }

        bool PropsMatch(TextbookRadioChallenge candidate)
        {
            if (replyProps == null || replyProps.Length != candidate.replies.Length) return false;
            for (int i = 0; i < replyProps.Length; i++)
            {
                if (replyProps[i] == null || !replyProps[i].collider ||
                    TextbookRadioChallengeCatalog.Judge(candidate, replyProps[i].phraseId) ==
                    RadioReplyJudgement.NotAnOption) return false;
                for (int j = 0; j < i; j++)
                    if (replyProps[j].phraseId == replyProps[i].phraseId ||
                        replyProps[j].collider == replyProps[i].collider) return false;
            }
            return true;
        }

        public void ReplayQuestion()
        {
            if (!ownsRadio || completed || !game || game.Paused) return;
            if (!game.voice.PlayPhrase(challenge.questionPhraseId) && game.hud)
                game.hud.ShowRouteVocabulary(game.dialogue.GetPhrase(challenge.questionPhraseId),
                    null, ReplayQuestion);
        }

        void Update()
        {
            if (!ownsRadio || completed || game == null || game.Paused ||
                Application.isMobilePlatform || Keyboard.current == null) return;

            if (Keyboard.current.tKey.wasPressedThisFrame) ReplayQuestion();
            if (Keyboard.current.qKey.wasPressedThisFrame) PreviewFocusedReply();
            if (Keyboard.current.eKey.wasPressedThisFrame) SubmitFocusedReply();
        }

        int FocusedReply()
        {
            if (!game || !game.player || !game.player.viewCamera) return -1;
            var camera = game.player.viewCamera;
            if (!Physics.Raycast(new Ray(camera.transform.position, camera.transform.forward),
                out var hit, Mathf.Max(0.5f, reachMeters), ~0,
                QueryTriggerInteraction.Collide)) return -1;
            for (int i = 0; i < replyProps.Length; i++)
            {
                var target = replyProps[i].collider;
                if (hit.collider == target || hit.collider.transform.IsChildOf(target.transform))
                    return i;
            }
            return -1;
        }

        // Public methods allow an eventual Android HUD to call the same behavior.
        public bool PreviewFocusedReply()
        {
            if (!ownsRadio || completed || !game || game.Paused) return false;
            int choice = FocusedReply();
            return choice >= 0 && game.voice.PlayPhrase(replyProps[choice].phraseId);
        }

        public RadioReplyJudgement SubmitFocusedReply()
        {
            if (!ownsRadio || completed || !game || game.Paused)
                return RadioReplyJudgement.NotAnOption;

            int choice = FocusedReply();
            if (choice < 0) return RadioReplyJudgement.NotAnOption;

            var phraseId = replyProps[choice].phraseId;
            var result = TextbookRadioChallengeCatalog.Judge(challenge, phraseId);
            if (result == RadioReplyJudgement.NotAnOption) return result;

            if (feedback != null) StopCoroutine(feedback);
            game.voice.PlayPhrase(phraseId);

            if (result == RadioReplyJudgement.Incorrect)
            {
                wrongAttempts++;
                feedback = StartCoroutine(ReplayAfterWrongReply());
                Debug.Log("[TextbookRadioResponse] Retry, no health penalty: " + challenge.id);
                return result;
            }

            completed = true;
            if (game.weapon && game.weapon.Ammo != null && challenge.ammoReward > 0)
                game.weapon.Ammo.AddReserve(challenge.ammoReward);
            feedback = StartCoroutine(FinishAfterVoice());
            Debug.Log("[TextbookRadioResponse] Correct contextual choice: " + challenge.id +
                      " (NOT a verified oral-language mastery result)");
            return result;
        }

        IEnumerator ReplayAfterWrongReply()
        {
            yield return WaitForVoiceOrTimeout();
            if (ownsRadio && !completed) ReplayQuestion();
            feedback = null;
        }

        IEnumerator FinishAfterVoice()
        {
            yield return WaitForVoiceOrTimeout();
            ReleaseRadio();
            feedback = null;
        }

        IEnumerator WaitForVoiceOrTimeout()
        {
            float elapsed = 0;
            while (game && game.voice && game.voice.IsPlaying && elapsed < 5f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.2f);
        }

        void OnDisable() { ReleaseRadio(); }

        void ReleaseRadio()
        {
            if (!ownsRadio) return;
            ownsRadio = false;
            if (radioOwner == this) radioOwner = null;
            game?.routeVocabulary?.SetExternalRadioActive(false);
            if (game && game.hud) game.hud.HideRadio();
            if (game && game.listening) game.listening.Resume();
        }
    }
}
