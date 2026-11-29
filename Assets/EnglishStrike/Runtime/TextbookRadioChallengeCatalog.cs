using System;
using System.Collections.Generic;
using UnityEngine;

namespace EnglishStrike
{
    public enum RadioReplyJudgement { NotAnOption, Incorrect, Correct }

    [Serializable]
    public sealed class TextbookRadioReply
    {
        public string phraseId;
        public int page;
        public bool correct;
    }

    [Serializable]
    public sealed class TextbookRadioChallenge
    {
        public string id;
        public string bookUnit;
        public int questionPage;
        public string questionPhraseId;
        public int ammoReward;
        public TextbookRadioReply[] replies;
    }

    [Serializable]
    public sealed class TextbookRadioChallengeCatalog
    {
        public int schemaVersion;
        public TextbookRadioChallenge[] challenges;

        public static TextbookRadioChallengeCatalog Load()
        {
            var asset = Resources.Load<TextAsset>("textbook-radio-replies");
            if (!asset) return null;
            try
            {
                var catalog = JsonUtility.FromJson<TextbookRadioChallengeCatalog>(asset.text);
                return catalog != null && catalog.schemaVersion == 1 ? catalog : null;
            }
            catch (Exception e)
            {
                Debug.LogError("[TextbookRadioReply] " + e.Message);
                return null;
            }
        }

        public TextbookRadioChallenge Find(string id)
        {
            if (challenges == null || string.IsNullOrEmpty(id)) return null;
            foreach (var challenge in challenges)
                if (challenge != null && string.Equals(challenge.id, id, StringComparison.Ordinal))
                    return challenge;
            return null;
        }

        public static bool IsGrounded(TextbookRadioChallenge challenge, EnglishDialogue dialogue)
        {
            if (challenge == null || dialogue == null || !dialogue.Loaded ||
                challenge.bookUnit != "Unit 1" ||
                challenge.questionPage < 6 || challenge.questionPage > 13 ||
                string.IsNullOrEmpty(challenge.id) ||
                string.IsNullOrEmpty(challenge.questionPhraseId) ||
                dialogue.GetPhrase(challenge.questionPhraseId) == null ||
                challenge.ammoReward < 0 || challenge.ammoReward > 24 ||
                challenge.replies == null || challenge.replies.Length != 2)
                return false;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            int correct = 0;
            foreach (var reply in challenge.replies)
            {
                if (reply == null || reply.page < 6 || reply.page > 13 ||
                    string.IsNullOrEmpty(reply.phraseId) ||
                    reply.phraseId == challenge.questionPhraseId ||
                    dialogue.GetPhrase(reply.phraseId) == null ||
                    !seen.Add(reply.phraseId)) return false;
                if (reply.correct) correct++;
            }
            return correct == 1;
        }

        // Only a configured, textbook-grounded response can ever be accepted.
        public static RadioReplyJudgement Judge(TextbookRadioChallenge challenge, string phraseId)
        {
            if (challenge?.replies == null || string.IsNullOrEmpty(phraseId))
                return RadioReplyJudgement.NotAnOption;
            foreach (var reply in challenge.replies)
                if (reply != null && string.Equals(reply.phraseId, phraseId, StringComparison.Ordinal))
                    return reply.correct ? RadioReplyJudgement.Correct : RadioReplyJudgement.Incorrect;
            return RadioReplyJudgement.NotAnOption;
        }
    }
}
