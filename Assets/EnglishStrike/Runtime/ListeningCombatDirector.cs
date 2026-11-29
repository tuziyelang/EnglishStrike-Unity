using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EnglishStrike
{
    public sealed class ListeningCombatDirector : MonoBehaviour
    {
        public ListeningCombatModel Model { get; private set; }
        public IReadOnlyList<EnglishTarget> Targets => targets;
        public bool Complete => Model != null && Model.State == ListeningCombatModel.Phase.Complete;
        public string InitializationError { get; private set; }
        readonly List<EnglishTarget> targets = new List<EnglishTarget>();
        GameSession session;
        Coroutine sequence;
        string feedback;
        int previousCorrectSlot = -1;
        // Listening-mode hint flag is session-local and defaults to OFF, so the
        // English question text is hidden even for old saves with chineseHelp=true.
        bool hintsOn;
        bool textPrompt;
        public bool ShowingTextPrompt => textPrompt;

        public void Initialize(GameSession game)
        {
            session = game;
            try
            {
                var asset = Resources.Load<TextAsset>("listening-rounds");
                if (!asset || !session.dialogue.Loaded) throw new InvalidOperationException("Listening content is missing");
                var deck = JsonUtility.FromJson<ListeningDeck>(asset.text);
                var phrases = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var phrase in session.dialogue.Content.phrases) phrases.Add(phrase.id, phrase.english);
                Model = new ListeningCombatModel(deck, session.Data, phrases);
                var robots = Array.FindAll(FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                    robot => !robot.routeCombatant);
                Array.Sort(robots, (a, b) => string.CompareOrdinal(a.stableId, b.stableId));
                if (robots.Length < 3) throw new InvalidOperationException("Three robots and a baked NavMesh are required");
                for (int i = 0; i < robots.Length; i++)
                {
                    if (i >= 3 || Complete) { robots[i].gameObject.SetActive(false); continue; }
                    robots[i].gameObject.SetActive(true);
                    var centre = new Vector3((i - 1) * 4, 0, i == 1 ? -6 : -8);
                    if (!robots[i].ConfigureListeningPatrol(centre)) throw new InvalidOperationException("Listening robot has no NavMesh: " + robots[i].stableId);
                    var target = robots[i].GetComponent<EnglishTarget>();
                    if (!target) target = robots[i].gameObject.AddComponent<EnglishTarget>();
                    targets.Add(target);
                }
                if (!Complete) BindRound();
            }
            catch (Exception e)
            {
                InitializationError = e.Message;
                Debug.LogError("ES_LISTENING_NOT_READY: " + e.Message);
            }
        }

        void BindRound()
        {
            Debug.Log("ES_LISTENING_ROUND: " + Model.CurrentRound.questionId + " prompt=" + Model.CurrentRound.voicePhraseId);
            feedback = null;
            hintsOn = false;
            textPrompt = false;
            // Shuffle labels, and avoid a fixed correct lane across consecutive rounds.
            var answers = (string[])Model.CurrentRound.answerIds.Clone();
            for (int i = answers.Length - 1; i > 0; i--)
            {
                int swap = UnityEngine.Random.Range(0, i + 1);
                var temporary = answers[i]; answers[i] = answers[swap]; answers[swap] = temporary;
            }
            int correctSlot = Array.IndexOf(answers, Model.CurrentRound.correctAnswerId);
            if (correctSlot == previousCorrectSlot)
            {
                int swap = (correctSlot + 1 + UnityEngine.Random.Range(0, 2)) % 3;
                var temporary = answers[correctSlot]; answers[correctSlot] = answers[swap]; answers[swap] = temporary;
                correctSlot = swap;
            }
            previousCorrectSlot = correctSlot;
            for (int i = 0; i < 3; i++)
            {
                var id = answers[i];
                targets[i].Bind(this, Model.RoundToken, id, session.dialogue.GetPhrase(id).english);
            }
        }

        // Stop any currently playing listening prompt before another radio task
        // takes over; do not advance or mark a listening round as correct.
        public void SuspendForExternalRadio()
        {
            if (session == null) return;
            if (sequence != null) { StopCoroutine(sequence); sequence = null; }
            session.voice.Stop();
            if (session.hud) session.hud.HideRadio();
        }

        public void Resume()
        {
            if (TextbookRadioResponseStation.RadioOwned) return;
            if (InitializationError != null) { RefreshHud(); return; }
            if (Model == null || Complete) return;
            if (sequence == null && Model.State == ListeningCombatModel.Phase.VoicePrompt) Replay();
            else RefreshHud();
        }

        public void Replay()
        {
            if (TextbookRadioResponseStation.RadioOwned ||
                session.routeVocabulary && session.routeVocabulary.OwnsRadio) return;
            if (session.Paused || Model == null || InitializationError != null || !Model.BeginPrompt()) return;
            textPrompt = false;
            if (sequence != null) StopCoroutine(sequence);
            session.voice.Stop();
            var active = StartCoroutine(Prompt());
            if (Model.State == ListeningCombatModel.Phase.VoicePrompt) sequence = active;
        }

        IEnumerator Prompt()
        {
            RefreshHud();
            bool started = session.voice.PlayPhrase(Model.CurrentRound.voicePhraseId);
            float heard = 0;
            float sampled = 0;
            double previous = AudioSettings.dspTime;
            if (started)
            {
                while (session.Paused || session.voice.IsPlaying)
                {
                    if (!session.Paused && !session.voice.OutputReady) { session.voice.Stop(); started = false; break; }
                    double now = AudioSettings.dspTime;
                    if (!session.Paused)
                    {
                        heard += (float)Math.Max(0, now - previous);
                        sampled = Mathf.Max(sampled, session.voice.PlaybackSeconds);
                    }
                    previous = now;
                    yield return null;
                }
            }
            bool finished = started && session.voice.CurrentClip &&
                Mathf.Max(heard, sampled) >= Mathf.Max(.1f, session.voice.CurrentClip.length - .15f);
            textPrompt = !finished && session.AllowListeningTextFallback;
            Debug.Log("ES_LISTENING_AUDIO: started=" + started + " finished=" + finished + " heardSeconds=" + heard + " textFallback=" + textPrompt);
            Model.FinishPrompt(finished || textPrompt);
            sequence = null;
            RefreshHud();
        }

        public ListeningCombatModel.HitResult HandleTargetHit(EnglishTarget target, long shotId)
        {
            if (!session || InitializationError != null || Model == null || !targets.Contains(target)) return ListeningCombatModel.HitResult.Ignored;
            var result = Model.SubmitShot(target.RoundToken, target.AnswerId, shotId,
                session.Paused || session.player.GetComponent<Health>().Dead);
            if (result == ListeningCombatModel.HitResult.Ignored) return result;
            Debug.Log("ES_LISTENING_HIT: question=" + Model.CurrentRound.questionId + " answer=" + target.AnswerId + " shot=" + shotId + " result=" + result);
            session.Save();
            if (result == ListeningCombatModel.HitResult.Wrong)
            {
                // Presentation only: this never advances the question or awards XP.
                session.hud.ShowAnswerFeedback(false, "Listen again and shoot the matching robot.");
                feedback = "Try again: " + session.dialogue.GetPhrase(Model.CurrentRound.voicePhraseId).english;
                Replay();
            }
            else
            {
                if (session.AllowListeningTextFallback) target.PlayKnockout();
                else target.SetSolved(true);
                session.weapon.Ammo.AddReserve(24);
                session.hud.ShowAnswerFeedback(true, session.dialogue.GetPhrase(target.AnswerId).english);
                feedback = "Correct! " + session.dialogue.GetPhrase(target.AnswerId).english + "  +25 XP";
                sequence = StartCoroutine(CorrectFeedback(target.AnswerId));
            }
            return result;
        }

        IEnumerator CorrectFeedback(string answerId)
        {
            RefreshHud(); session.voice.Stop(); session.voice.PlayPhrase(answerId);
            yield return new WaitForSeconds(.5f);
            while (session.Paused || session.voice.IsPlaying) yield return null;
            Model.Advance(); sequence = null;
            if (Complete)
            {
                foreach (var target in targets) target.gameObject.SetActive(false);
                session.Save(); session.FinishListening();
            }
            else { BindRound(); Replay(); }
        }

        public void ToggleHints()
        {
            hintsOn = !hintsOn;
            RefreshHud();
        }

        public void RefreshHud()
        {
            if (!session || !session.hud || session.routeVocabulary && session.routeVocabulary.OwnsRadio) return;
            string english, chinese = "";
            if (InitializationError != null) english = "NOT READY: " + InitializationError;
            else if (Model == null || Complete) { session.hud.HideRadio(); return; }
            else if (Model.State == ListeningCombatModel.Phase.AudioUnavailable)
                english = "VOICE NOT READY / check volume and tap replay";
            else
            {
                var phrase = session.dialogue.GetPhrase(Model.CurrentRound.voicePhraseId);
                english = feedback ?? (hintsOn || textPrompt ? phrase.english :
                    !session.AllowListeningTextFallback ? "Listen, find the answer and shoot" :
                    Model.State == ListeningCombatModel.Phase.VoicePrompt ? "Listen to the prompt" : "Shoot the matching robot");
                if (hintsOn) chinese = phrase.chinese;
            }
            session.hud.ShowListeningRadio(english, chinese, Replay, ToggleHints, hintsOn, textPrompt);
        }

        void Update()
        {
            if (!session || session.Paused || Complete || Model == null) return;
            // Training cannot become unwinnable after many wrong shots. This is ammo,
            // not an XP reward; it never advances a question or learning counters.
            if (session.weapon.Ammo.Magazine + session.weapon.Ammo.Reserve == 0)
            { session.weapon.Ammo.AddReserve(24); session.weapon.StartReload(); }
        }
        void OnDisable() { if (session && session.voice) session.voice.Stop(); }
    }
}
