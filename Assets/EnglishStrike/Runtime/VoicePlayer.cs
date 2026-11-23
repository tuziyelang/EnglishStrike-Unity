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
        bool resumeAfterPause;
        public bool IsPlaying => source && source.isPlaying;
        public AudioClip CurrentClip => source ? source.clip : null;
        public float PlaybackSeconds => CurrentClip ? source.timeSamples / (float)CurrentClip.frequency : 0;
        public bool OutputReady => source && source.isActiveAndEnabled && source.volume > 0 && AudioListener.volume > 0 && !AudioListener.pause;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.loop = false;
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
                if (clip != null)
                {
                    if (!source) source = GetComponent<AudioSource>();
                    if (!OutputReady) return false;
                    resumeAfterPause = false;
                    source.clip = clip; source.Play(); return source.isPlaying;
                }
            }
            Debug.Log("[VoicePlayer] Subtitle mode: " + phrase.english + " / " + phrase.chinese);
            return false;
        }

        public void SetVolume(float value) { if (source) source.volume = Mathf.Clamp01(value); }
        public void SetPaused(bool paused)
        {
            if (!source) return;
            if (paused && source.isPlaying) { resumeAfterPause = true; source.Pause(); }
            else if (!paused && resumeAfterPause) { resumeAfterPause = false; source.UnPause(); }
        }
        public void Stop() { resumeAfterPause = false; if (source) source.Stop(); }
    }
}
