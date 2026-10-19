using System;
using System.Collections.Generic;

namespace EnglishStrike
{
    [Serializable] public sealed class ListeningRound
    {
        public string questionId, voicePhraseId, correctAnswerId;
        public string[] answerIds;
    }

    [Serializable] public sealed class ListeningDeck
    {
        public int schemaVersion;
        public string deckId;
        public ListeningRound[] rounds;

        public void Validate(IReadOnlyDictionary<string, string> phrases)
        {
            if (schemaVersion != 1 || string.IsNullOrEmpty(deckId) || rounds == null || rounds.Length == 0)
                throw new InvalidOperationException("Invalid listening deck");
            var questions = new HashSet<string>(StringComparer.Ordinal);
            foreach (var round in rounds)
            {
                if (round == null || string.IsNullOrEmpty(round.questionId) || !questions.Add(round.questionId) ||
                    string.IsNullOrEmpty(round.voicePhraseId) || !phrases.ContainsKey(round.voicePhraseId) ||
                    round.answerIds == null || round.answerIds.Length != 3)
                    throw new InvalidOperationException("Invalid listening question");
                var answers = new HashSet<string>(StringComparer.Ordinal);
                var labels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var id in round.answerIds)
                    if (string.IsNullOrEmpty(id) || !phrases.ContainsKey(id) || !answers.Add(id) ||
                        string.IsNullOrWhiteSpace(phrases[id]) || !labels.Add(phrases[id].Trim()))
                        throw new InvalidOperationException("Missing/duplicate listening answer");
                if (string.IsNullOrEmpty(round.correctAnswerId) || !answers.Contains(round.correctAnswerId))
                    throw new InvalidOperationException("Correct answer is not a candidate");
            }
        }
    }

    [Serializable] public sealed class ListeningProgress
    {
        public string deckId, currentQuestionId;
        public List<string> completedQuestions = new List<string>();
        public int streak, bestStreak;
        public void Validate()
        {
            if (completedQuestions == null) completedQuestions = new List<string>();
            var unique = new HashSet<string>(StringComparer.Ordinal);
            completedQuestions.RemoveAll(id => string.IsNullOrEmpty(id) || !unique.Add(id));
            streak = Math.Max(0, streak); bestStreak = Math.Max(streak, bestStreak);
        }
    }

    // Unity-independent rules. Physics, audio playback and presentation live in the director.
    public sealed class ListeningCombatModel
    {
        public enum Phase { VoicePrompt, AwaitShot, WrongFeedback, CorrectFeedback, AudioUnavailable, Complete }
        public enum HitResult { Ignored, Wrong, Correct }
        public const int CorrectXp = 25;
        readonly ListeningDeck deck;
        readonly SaveData data;
        readonly IReadOnlyDictionary<string, string> phrases;
        readonly HashSet<long> processedShots = new HashSet<long>();
        public Phase State { get; private set; }
        public int RoundIndex { get; private set; }
        public int RoundCount => deck.rounds.Length;
        public ListeningRound CurrentRound => RoundIndex < RoundCount ? deck.rounds[RoundIndex] : null;
        public string RoundToken { get; private set; }

        public ListeningCombatModel(ListeningDeck content, SaveData save, IReadOnlyDictionary<string, string> phraseText)
        {
            content.Validate(phraseText); save.Validate();
            deck = content; data = save; phrases = phraseText;
            // Preserve completed question IDs across content revisions and do not trust
            // legacy click-to-respond WordProgress as completed shooting challenges.
            data.listening.deckId = deck.deckId;
            SelectNext();
        }

        void SelectNext()
        {
            RoundIndex = 0;
            while (RoundIndex < RoundCount && data.listening.completedQuestions.Contains(deck.rounds[RoundIndex].questionId)) RoundIndex++;
            RoundToken = Guid.NewGuid().ToString("N");
            processedShots.Clear();
            data.listening.currentQuestionId = CurrentRound?.questionId;
            State = CurrentRound == null ? Phase.Complete : Phase.VoicePrompt;
        }

        public bool BeginPrompt()
        {
            if (State == Phase.Complete || State == Phase.CorrectFeedback) return false;
            State = Phase.VoicePrompt;
            return true;
        }

        public void FinishPrompt(bool playbackSucceeded)
        {
            if (State == Phase.VoicePrompt)
                State = playbackSucceeded ? Phase.AwaitShot : Phase.AudioUnavailable;
        }

        public HitResult SubmitShot(string token, string answerId, long shotId, bool paused)
        {
            if (paused || State != Phase.AwaitShot || token != RoundToken || shotId <= 0 ||
                Array.IndexOf(CurrentRound.answerIds, answerId) < 0 || !processedShots.Add(shotId))
                return HitResult.Ignored;
            var word = data.english.Find(w => w != null && w.id == CurrentRound.questionId);
            if (word == null) { word = new WordProgress { id = CurrentRound.questionId }; data.english.Add(word); }
            if (answerId != CurrentRound.correctAnswerId)
            {
                word.incorrect++;
                word.lastWrongAnswer = phrases[answerId];
                data.listening.streak = 0;
                State = Phase.WrongFeedback;
                return HitResult.Wrong;
            }
            // Completion and XP are part of the same save payload. On restore we select
            // the next unfinished question even if the previous feedback was interrupted.
            word.correct++;
            data.listening.completedQuestions.Add(CurrentRound.questionId);
            data.listening.streak++;
            data.listening.bestStreak = Math.Max(data.listening.bestStreak, data.listening.streak);
            data.experience = Math.Min(int.MaxValue - CorrectXp, data.experience) + CorrectXp;
            int next = RoundIndex + 1;
            while (next < RoundCount && data.listening.completedQuestions.Contains(deck.rounds[next].questionId)) next++;
            data.listening.currentQuestionId = next < RoundCount ? deck.rounds[next].questionId : null;
            State = Phase.CorrectFeedback;
            return HitResult.Correct;
        }

        public bool Advance()
        {
            if (State != Phase.CorrectFeedback) return false;
            SelectNext();
            return true;
        }
    }
}
