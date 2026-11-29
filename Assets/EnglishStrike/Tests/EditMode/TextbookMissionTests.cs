using NUnit.Framework;
using UnityEngine;

namespace EnglishStrike.Tests
{
    public sealed class TextbookMissionTests
    {
        [Test]
        public void SixMissions_UseOnlyExistingWelcomeAndUnit1Phrases()
        {
            var catalog = TextbookMissionCatalog.Load();
            Assert.IsNotNull(catalog);
            Assert.AreEqual(6, catalog.missions.Length);
            var host = new GameObject("TextbookMissionTest");
            try
            {
                var dialogue = host.AddComponent<EnglishDialogue>();
                Assert.IsTrue(dialogue.Loaded);
                foreach (var mission in catalog.missions)
                    Assert.IsTrue(TextbookMissionCatalog.IsGrounded(mission, dialogue), mission.id);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void UnknownPhraseAndWrongTextbookPage_AreRejected()
        {
            var host = new GameObject("TextbookMissionInvalidTest");
            try
            {
                var dialogue = host.AddComponent<EnglishDialogue>();
                var mission = new TextbookMission {
                    id = "invalid", unit = "Unit 1", page = 6,
                    phraseId = "find_the_red_bag", worldTargetId = "test",
                    interaction = "interact", ammoReward = 12
                };
                Assert.IsFalse(TextbookMissionCatalog.IsGrounded(mission, dialogue));
                mission.phraseId = "hello";
                mission.page = 2;
                Assert.IsFalse(TextbookMissionCatalog.IsGrounded(mission, dialogue));
                mission.page = 6;
                mission.interaction = "shoot";
                Assert.IsFalse(TextbookMissionCatalog.IsGrounded(mission, dialogue));
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
