using NUnit.Framework;
using UnityEngine;

namespace EnglishStrike.Tests
{
    public sealed class EnglishDialogueTests
    {
        const string SampleJson = @"{
            ""schemaVersion"": 1,
            ""scope"": ""test"",
            ""phrases"": [
                { ""id"": ""hello"", ""english"": ""Hello"", ""chinese"": ""你好"", ""audioPath"": ""Voice/hello.ogg"", ""audioStatus"": ""NOT_RECORDED"" },
                { ""id"": ""morning"", ""english"": ""Good morning"", ""chinese"": ""早上好"", ""audioPath"": ""Voice/morning.ogg"", ""audioStatus"": ""NOT_RECORDED"" }
            ],
            ""commands"": [
                { ""id"": ""stand_up"", ""english"": ""Stand up"", ""chinese"": ""起立"", ""audioStatus"": ""NOT_RECORDED"" }
            ],
            ""letters"": [""I"", ""J"", ""K"", ""L"", ""M"", ""N""]
        }";

        DialogueContent ParseSample() => JsonUtility.FromJson<DialogueContent>(SampleJson);

        [Test] public void JsonParsesPhrasesCommandsAndLetters()
        {
            var content = ParseSample();
            Assert.That(content, Is.Not.Null);
            Assert.That(content.schemaVersion, Is.EqualTo(1));
            Assert.That(content.phrases.Length, Is.EqualTo(2));
            Assert.That(content.commands.Length, Is.EqualTo(1));
            Assert.That(content.letters.Length, Is.EqualTo(6));
        }

        [Test] public void PhraseFieldsMapCorrectly()
        {
            var p = ParseSample().phrases[0];
            Assert.That(p.id, Is.EqualTo("hello"));
            Assert.That(p.english, Is.EqualTo("Hello"));
            Assert.That(p.chinese, Is.EqualTo("你好"));
            Assert.That(p.audioStatus, Is.EqualTo("NOT_RECORDED"));
        }

        [Test] public void ResourceContentLoadsAndUnknownPhraseReturnsNull()
        {
            var dialogue = new GameObject("d").AddComponent<EnglishDialogue>();
            try
            {
                // AddComponent invokes Awake, which loads the real project Resources asset.
                Assert.That(dialogue.Loaded, Is.True);
                Assert.That(dialogue.GetPhrase("hello"), Is.Not.Null);
                Assert.That(dialogue.GetPhrase("__missing_phrase__"), Is.Null);
            }
            finally { Object.DestroyImmediate(dialogue.gameObject); }
        }

        [Test] public void MissionDirectorFiresEventsInOrder()
        {
            var director = new GameObject("m").AddComponent<MissionDirector>();
            try
            {
                string changedTo = "unset", completed = null;
                director.ObjectiveChanged += t => changedTo = t;
                director.ObjectiveCompleted += t => completed = t;
                Assert.That(director.HasObjective, Is.False);
                director.SetObjective("Say hello");
                Assert.That(director.HasObjective, Is.True);
                Assert.That(changedTo, Is.EqualTo("Say hello"));
                director.CompleteObjective();
                Assert.That(director.HasObjective, Is.False);
                Assert.That(completed, Is.EqualTo("Say hello"));
                Assert.That(changedTo, Is.Null);
            }
            finally { Object.DestroyImmediate(director.gameObject); }
        }

        [Test] public void MissionDirectorCompleteWithoutObjectiveIsNoOp()
        {
            var director = new GameObject("m2").AddComponent<MissionDirector>();
            try
            {
                int calls = 0;
                director.ObjectiveCompleted += _ => calls++;
                director.CompleteObjective(); // no objective set
                Assert.That(calls, Is.Zero);
            }
            finally { Object.DestroyImmediate(director.gameObject); }
        }

        [Test] public void VoicePlayerFallsBackToSubtitleWhenNoAudio()
        {
            var dialogueGo = new GameObject("d2");
            var voiceGo = new GameObject("v2");
            try
            {
                var dialogue = dialogueGo.AddComponent<EnglishDialogue>();
                var voice = voiceGo.AddComponent<VoicePlayer>();
                voice.dialogue = dialogue;
                Assert.That(dialogue.Loaded, Is.True);
                var phrase = dialogue.GetPhrase("hello");
                Assert.That(phrase, Is.Not.Null);
                Assert.That(phrase.audioStatus, Is.EqualTo("NOT_RECORDED"));
                Assert.That(dialogue.HasAudio(phrase), Is.False);
                Assert.That(voice.PlayPhrase("hello"), Is.False);
            }
            finally { Object.DestroyImmediate(dialogueGo); Object.DestroyImmediate(voiceGo); }
        }
    }
}
