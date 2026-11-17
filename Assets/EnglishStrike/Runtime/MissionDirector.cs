using System;
using UnityEngine;

namespace EnglishStrike
{
    /// <summary>
    /// Minimal mission objective state machine. One active objective at a time;
    /// HUD listens to ObjectiveChanged to show/hide the radio panel.
    /// </summary>
    public sealed class MissionDirector : MonoBehaviour
    {
        public event Action<string> ObjectiveChanged;
        public event Action<string> ObjectiveCompleted;

        public string CurrentObjective { get; private set; }
        public bool HasObjective => !string.IsNullOrEmpty(CurrentObjective);

        public void SetObjective(string text)
        {
            CurrentObjective = text;
            ObjectiveChanged?.Invoke(text);
        }

        public void CompleteObjective()
        {
            if (!HasObjective) return;
            var done = CurrentObjective;
            CurrentObjective = null;
            ObjectiveCompleted?.Invoke(done);
            ObjectiveChanged?.Invoke(null);
        }

        public void ClearObjective()
        {
            CurrentObjective = null;
            ObjectiveChanged?.Invoke(null);
        }
    }
}
