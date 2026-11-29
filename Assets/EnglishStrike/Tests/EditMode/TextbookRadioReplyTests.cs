using NUnit.Framework;
using UnityEngine;

namespace EnglishStrike.Tests
{
    public sealed class TextbookRadioReplyTests
    {
        GameObject host;
        EnglishDialogue dialogue;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("RadioReplyTestHost");
            dialogue = host.AddComponent<EnglishDialogue>();
            Assert.IsTrue(dialogue.Loaded);
        }

        [TearDown]
        public void TearDown()
        {
            if (host) Object.DestroyImmediate(host);
        }

        [Test]
        public void VerifiedChallengesHaveExactlyOneAcceptableResponse()
        {
            var data = TextbookRadioChallengeCatalog.Load();
            Assert.IsNotNull(data);
            Assert.IsNotNull(data.challenges);
            Assert.AreEqual(2, data.challenges.Length);
            foreach (var challenge in data.challenges)
            {
                Assert.IsTrue(TextbookRadioChallengeCatalog.IsGrounded(challenge, dialogue),
                    challenge.id);
                int correct = 0;
                foreach (var reply in challenge.replies)
                    if (TextbookRadioChallengeCatalog.Judge(challenge, reply.phraseId) ==
                        RadioReplyJudgement.Correct) correct++;
                Assert.AreEqual(1, correct, challenge.id);
            }
        }

        [Test]
        public void WrongReplyIsNotCompletionAndDoesNotModifyModel()
        {
            var challenge = TextbookRadioChallengeCatalog.Load().Find("unit1-how-are-you");
            Assert.AreEqual(RadioReplyJudgement.Correct,
                TextbookRadioChallengeCatalog.Judge(challenge, "fine"));
            Assert.AreEqual(RadioReplyJudgement.Incorrect,
                TextbookRadioChallengeCatalog.Judge(challenge, "goodbye"));
            Assert.AreEqual(RadioReplyJudgement.NotAnOption,
                TextbookRadioChallengeCatalog.Judge(challenge, "find_the_red_bag"));
        }

        [Test]
        public void InventedAudioAndMismatchedPagesAreNotApproved()
        {
            var challenge = new TextbookRadioChallenge {
                id = "bad", bookUnit = "Unit 1", questionPage = 11,
                questionPhraseId = "find_the_red_bag",
                replies = new[] {
                    new TextbookRadioReply { phraseId = "fine", page = 11, correct = true },
                    new TextbookRadioReply { phraseId = "goodbye", page = 8, correct = false }
                }
            };
            Assert.IsFalse(TextbookRadioChallengeCatalog.IsGrounded(challenge, dialogue));
            challenge.questionPhraseId = "how_are_you";
            challenge.replies[1].page = 22;
            Assert.IsFalse(TextbookRadioChallengeCatalog.IsGrounded(challenge, dialogue));
        }
    }
}
