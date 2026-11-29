using System;
using UnityEngine;

namespace EnglishStrike
{
    // Mission text is resolved from the already verified Welcome/Unit 1 JSON.
    // World target IDs name gameplay props, never new English vocabulary.
    [Serializable]
    public sealed class TextbookMission
    {
        public string id;
        public string unit;
        public int page;
        public string phraseId;
        public string worldTargetId;
        public string interaction;
        public int ammoReward;
    }

    [Serializable]
    public sealed class TextbookMissionCatalog
    {
        public int schemaVersion;
        public TextbookMission[] missions;

        public static TextbookMissionCatalog Load()
        {
            var asset = Resources.Load<TextAsset>("textbook-fps-missions");
            if (asset == null) return null;
            try
            {
                var value = JsonUtility.FromJson<TextbookMissionCatalog>(asset.text);
                return value != null && value.schemaVersion == 1 && value.missions != null ? value : null;
            }
            catch (Exception e)
            {
                Debug.LogError("[TextbookMissionCatalog] " + e.Message);
                return null;
            }
        }

        public TextbookMission Find(string missionId)
        {
            if (string.IsNullOrEmpty(missionId) || missions == null) return null;
            foreach (var mission in missions)
                if (mission != null && string.Equals(mission.id, missionId, StringComparison.Ordinal))
                    return mission;
            return null;
        }

        public static bool IsGrounded(TextbookMission mission, EnglishDialogue dialogue)
        {
            if (mission == null || dialogue == null || !dialogue.Loaded) return false;
            if (mission.unit == "Welcome")
            {
                if (mission.page < 2 || mission.page > 5) return false;
            }
            else if (mission.unit == "Unit 1")
            {
                if (mission.page < 6 || mission.page > 13) return false;
            }
            else return false;
            if (string.IsNullOrEmpty(mission.worldTargetId) || string.IsNullOrEmpty(mission.interaction))
                return false;
            if (mission.interaction != "interact" && mission.interaction != "observe") return false;
            if (mission.ammoReward < 0 || mission.ammoReward > 24) return false;
            return dialogue.GetPhrase(mission.phraseId) != null;
        }
    }
}
