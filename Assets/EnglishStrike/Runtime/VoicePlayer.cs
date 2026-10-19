using UnityEngine;

namespace EnglishStrike
{
    /// <summary>
    /// Plays imported Toby voice clips from Resources/Voice.
    /// Missing or unrecorded phrases retain subtitle fallback.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class VoicePlayer : MonoBehaviour
    {
        public EnglishDialogue dialogue;
        AudioSource source;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
        }

        /// <summary>
        /// Returns true if audio actually played, false if subtitle fallback was used.
        /// </summary>
        public bool PlayPhrase(string id)
        {
            if (dialogue == null || !dialogue.Loaded) return false;
            var phrase = dialogue.GetPhrase(id);
            if (phrase == null) return false;
            if (dialogue.HasAudio(phrase))
            {
                var clip = Resources.Load<AudioClip>(System.IO.Path.ChangeExtension(phrase.audioPath, null));
                if (clip != null) { source.clip = clip; source.Play(); return true; }
            }
            Debug.Log("[VoicePlayer] Subtitle mode: " + phrase.english + " / " + phrase.chinese);
            return false;
        }

        public void Stop() { if (source.isPlaying) source.Stop(); }
    }
}
