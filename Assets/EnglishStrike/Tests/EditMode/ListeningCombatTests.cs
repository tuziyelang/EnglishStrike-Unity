using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace EnglishStrike.Tests
{
    public sealed class ListeningCombatTests
    {
        SaveData data;
        ListeningDeck deck;
        Dictionary<string, string> phrases;
        ListeningCombatModel model;
        [SetUp] public void Setup()
        {
            data = new SaveData();
            phrases = new Dictionary<string, string> { { "hello", "Hello!" }, { "morning", "Good morning!" }, { "goodbye", "Goodbye!" },
                { "name_question", "What's your name?" }, { "name_tutu", "My name is Tutu." }, { "fine", "I'm fine." } };
            deck = new ListeningDeck { schemaVersion = 1, deckId = "test-v1", rounds = new[] {
                new ListeningRound { questionId = "listen-morning", voicePhraseId = "morning", correctAnswerId = "morning", answerIds = new[] { "hello", "morning", "goodbye" } },
                new ListeningRound { questionId = "reply-name", voicePhraseId = "name_question", correctAnswerId = "name_tutu", answerIds = new[] { "fine", "goodbye", "name_tutu" } }
            } };
            model = new ListeningCombatModel(deck, data, phrases);
        }
        void Ready() { Assert.That(model.BeginPrompt(), Is.True); model.FinishPrompt(true); }
        ListeningCombatModel.HitResult Hit(string answer, long shot = 1, bool paused = false) => model.SubmitShot(model.RoundToken, answer, shot, paused);

        [Test] public void UnplayedOrMissingAudioNeverAcceptsShots()
        {
            Assert.That(Hit("morning"), Is.EqualTo(ListeningCombatModel.HitResult.Ignored));
            model.FinishPrompt(false);
            Assert.That(model.State, Is.EqualTo(ListeningCombatModel.Phase.AudioUnavailable));
            Assert.That(Hit("morning", 2), Is.EqualTo(ListeningCombatModel.HitResult.Ignored));
            Assert.That(data.english, Is.Empty); Assert.That(data.experience, Is.Zero);
        }
        [Test] public void WrongShotRecordsCorrectionAndRetryWithoutRewardOrAdvance()
        {
            Ready(); Assert.That(Hit("hello"), Is.EqualTo(ListeningCombatModel.HitResult.Wrong));
            Assert.That(data.english[0].incorrect, Is.EqualTo(1)); Assert.That(data.english[0].lastWrongAnswer, Is.EqualTo("Hello!"));
            Assert.That(data.english[0].correct, Is.Zero); Assert.That(data.experience, Is.Zero); Assert.That(model.RoundIndex, Is.Zero);
            Ready(); Assert.That(Hit("morning", 2), Is.EqualTo(ListeningCombatModel.HitResult.Correct));
            Assert.That(data.english[0].incorrect, Is.EqualTo(1)); Assert.That(data.english[0].correct, Is.EqualTo(1));
            Assert.That(data.experience, Is.EqualTo(25));
        }
        [Test] public void DuplicateWrongBulletRemainsIgnoredAfterReplay()
        {
            Ready(); Hit("hello", 9); Ready();
            Assert.That(Hit("hello", 9), Is.EqualTo(ListeningCombatModel.HitResult.Ignored));
            Assert.That(data.english[0].incorrect, Is.EqualTo(1));
        }
        [Test] public void CorrectBulletCanAwardOnlyOnce()
        {
            Ready(); Hit("morning", 7);
            Assert.That(Hit("morning", 7), Is.EqualTo(ListeningCombatModel.HitResult.Ignored));
            Assert.That(Hit("morning", 8), Is.EqualTo(ListeningCombatModel.HitResult.Ignored));
            Assert.That(data.english[0].correct, Is.EqualTo(1)); Assert.That(data.experience, Is.EqualTo(25));
        }
        [Test] public void PausedShotDoesNotChangeProgress()
        {
            Ready(); Assert.That(Hit("morning", 1, true), Is.EqualTo(ListeningCombatModel.HitResult.Ignored));
            Assert.That(data.english, Is.Empty); Assert.That(data.experience, Is.Zero);
        }
        [TestCase(null)] [TestCase("wall")] [TestCase("name_tutu")]
        public void NonCandidateHitsAreNotAnswers(string answer)
        {
            Ready(); Assert.That(Hit(answer), Is.EqualTo(ListeningCombatModel.HitResult.Ignored)); Assert.That(data.english, Is.Empty);
        }
        [Test] public void OldRoundTokenCannotAnswerNextQuestion()
        {
            Ready(); string old = model.RoundToken; Hit("morning"); model.Advance(); Ready();
            Assert.That(model.SubmitShot(old, "name_tutu", 2, false), Is.EqualTo(ListeningCombatModel.HitResult.Ignored));
            Assert.That(data.experience, Is.EqualTo(25));
        }
        [Test] public void CorrectSaveBeforeFeedbackResumesNextQuestionWithoutRepeatedXp()
        {
            Ready(); Hit("morning");
            var restored = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            var next = new ListeningCombatModel(deck, restored, phrases);
            Assert.That(next.RoundIndex, Is.EqualTo(1)); Assert.That(restored.experience, Is.EqualTo(25));
            Assert.That(restored.english[0].correct, Is.EqualTo(1)); Assert.That(next.State, Is.EqualTo(ListeningCombatModel.Phase.VoicePrompt));
        }
        [Test] public void WrongSaveRestoresSameQuestionAndMistake()
        {
            Ready(); Hit("hello");
            var restored = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            var next = new ListeningCombatModel(deck, restored, phrases);
            Assert.That(next.RoundIndex, Is.Zero); Assert.That(restored.english[0].incorrect, Is.EqualTo(1));
            Assert.That(restored.english[0].lastWrongAnswer, Is.EqualTo("Hello!"));
        }
        [Test] public void LegacyClickCreditsDoNotCompleteListeningRounds()
        {
            data.english.Add(new WordProgress { id = "morning", correct = 1 });
            model = new ListeningCombatModel(deck, data, phrases);
            Assert.That(model.RoundIndex, Is.Zero); Assert.That(data.listening.completedQuestions, Is.Empty);
        }
        [Test] public void OldSaveWithoutListeningFieldPreservesHistoricalProgress()
        {
            var old = JsonUtility.FromJson<SaveData>("{\"schemaVersion\":1,\"experience\":50,\"extracted\":true,\"defeated\":[\"drone-01\"],\"english\":[{\"id\":\"morning\",\"correct\":1,\"incorrect\":2,\"lastWrongAnswer\":\"Goodbye\"}]}");
            var migrated = new ListeningCombatModel(deck, old, phrases);
            Assert.That(migrated.RoundIndex, Is.Zero); Assert.That(old.experience, Is.EqualTo(50));
            Assert.That(old.extracted, Is.True); Assert.That(old.defeated, Contains.Item("drone-01"));
            Assert.That(old.english[0].incorrect, Is.EqualTo(2));
            Assert.That(old.english[0].lastWrongAnswer, Is.EqualTo("Goodbye"));
        }
        [Test] public void NameQuestionRequiresCorrectReplyAndWrongResetsStreak()
        {
            Ready(); Hit("morning"); model.Advance(); Ready();
            Assert.That(model.CurrentRound.voicePhraseId, Is.EqualTo("name_question"));
            Assert.That(Hit("goodbye", 2), Is.EqualTo(ListeningCombatModel.HitResult.Wrong));
            Assert.That(data.listening.streak, Is.Zero); Ready(); Hit("name_tutu", 3); model.Advance();
            Assert.That(model.State, Is.EqualTo(ListeningCombatModel.Phase.Complete)); Assert.That(data.experience, Is.EqualTo(50));
            Assert.That(data.listening.bestStreak, Is.EqualTo(1));
            var restored = new ListeningCombatModel(deck, data, phrases);
            Assert.That(restored.State, Is.EqualTo(ListeningCombatModel.Phase.Complete)); Assert.That(data.experience, Is.EqualTo(50));
        }
        [Test] public void ReplayNeverCreatesLearningCredit()
        {
            for (int i = 0; i < 5; i++) Ready();
            Assert.That(data.english, Is.Empty); Assert.That(data.experience, Is.Zero); Assert.That(model.RoundIndex, Is.Zero);
        }
        [Test] public void DuplicateAnswerIdsOrLabelsAreRejected()
        {
            deck.rounds[0].answerIds = new[] { "morning", "morning", "hello" };
            Assert.Throws<InvalidOperationException>(() => deck.Validate(phrases));
            deck.rounds[0].answerIds = new[] { "morning", "goodbye", "hello" }; phrases["hello"] = phrases["morning"];
            Assert.Throws<InvalidOperationException>(() => deck.Validate(phrases));
        }
        [Test] public void RealFiveRoundDeckReferencesExistingTextbookAndVoiceAssets()
        {
            var content = JsonUtility.FromJson<DialogueContent>(Resources.Load<TextAsset>(EnglishDialogue.ResourceName).text);
            var text = new Dictionary<string, string>(); foreach (var p in content.phrases) text.Add(p.id, p.english);
            var actual = JsonUtility.FromJson<ListeningDeck>(Resources.Load<TextAsset>("listening-rounds").text);
            actual.Validate(text); Assert.That(actual.rounds.Length, Is.EqualTo(5));
            foreach (var round in actual.rounds)
            {
                var phrase = Array.Find(content.phrases, p => p.id == round.voicePhraseId);
                Assert.That(Resources.Load<AudioClip>(System.IO.Path.ChangeExtension(phrase.audioPath, null)), Is.Not.Null, phrase.id);
            }
        }
    }
}
