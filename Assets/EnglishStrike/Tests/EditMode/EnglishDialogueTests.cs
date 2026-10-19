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
                // EditMode tests explicitly load content; MonoBehaviour Awake is a runtime callback.
                dialogue.Load();
                Assert.That(dialogue.Loaded, Is.True);
                Assert.That(dialogue.GetPhrase("hello"), Is.Not.Null);
                Assert.That(dialogue.GetPhrase("__missing_phrase__"), Is.Null);
            }
            finally { Object.DestroyImmediate(dialogue.gameObject); }
        }

        [Test] public void AllRecordedPhrasesResolveToImportedVoiceClips()
        {
            var go = new GameObject("voice-content");
            try
            {
                var dialogue = go.AddComponent<EnglishDialogue>();
                dialogue.Load();
                Assert.That(dialogue.Loaded, Is.True);
                Assert.That(dialogue.Content.phrases.Length, Is.EqualTo(26));
                foreach (var phrase in dialogue.Content.phrases)
                {
                    Assert.That(phrase.audioStatus, Is.EqualTo("RECORDED"), phrase.id);
                    Assert.That(dialogue.HasAudio(phrase), Is.True, phrase.id);
                    var clip = Resources.Load<AudioClip>(System.IO.Path.ChangeExtension(phrase.audioPath, null));
                    Assert.That(clip.length, Is.GreaterThan(0), phrase.id);
                    Assert.That(clip.channels, Is.EqualTo(1), phrase.id);
                }
            }
            finally { Object.DestroyImmediate(go); }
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
                dialogue.Load();
                voice.dialogue = dialogue;
                Assert.That(dialogue.Loaded, Is.True);
                // Missing IDs and explicitly unrecorded entries retain subtitle fallback.
                var missing = new Phrase { id = "missing", audioPath = "Voice/__missing__.wav", audioStatus = "RECORDED" };
                Assert.That(dialogue.HasAudio(missing), Is.False);
                var unrecorded = new Phrase { id = "unrecorded", audioPath = "Voice/hello.wav", audioStatus = "NOT_RECORDED" };
                Assert.That(dialogue.HasAudio(unrecorded), Is.False);
                Assert.That(voice.PlayPhrase("__missing_phrase__"), Is.False);
            }
            finally { Object.DestroyImmediate(dialogueGo); Object.DestroyImmediate(voiceGo); }
        }
    }
}
