using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EnglishStrike
{
    public sealed class RouteVocabulary : MonoBehaviour
    {
        static readonly string[] Words =
            { "hello", "morning", "afternoon", "how_are_you", "fine", "ok", "nice_to_meet", "goodbye", "are_you_ready", "bye" };
        struct Entry
        {
            public EnemyBrain enemy;
            public Phrase phrase;
            public Text label;
            public float markerHeight;
            public int patrol;
        }

        readonly List<Entry> entries = new();
        GameSession game;
        VoicePlayer voice;
        int current = -1, lastSpoken = -1;
        bool owned;
        int playedPatrols;
        float lastSwitch;
        public bool OwnsRadio => game && game.player.transform.position.z >= 1f;
        public string CurrentWord => current >= 0 ? entries[current].phrase.english : null;
        public string CurrentClipName => voice.CurrentClip ? voice.CurrentClip.name : null;
        public bool PlayingCurrentWord => voice && voice.IsPlaying && current >= 0 && CurrentClipName == entries[current].phrase.id;
        public bool HasPlayedPatrol(int patrol) => (playedPatrols & (1 << patrol)) != 0;
        public int VisibleMarkers
        {
            get
            {
                int count = 0;
                foreach (var entry in entries) if (entry.label && entry.label.enabled) count++;
                return count;
            }
        }

        public void Initialize(GameSession session)
        {
            game = session;
            var output = new GameObject("Vocabulary voice");
            output.transform.SetParent(transform, false);
            voice = output.AddComponent<VoicePlayer>();
            voice.dialogue = game.dialogue;
            SetVolume(game.Data.settings.voiceVolume);
            foreach (var enemy in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
            {
                if (!enemy.routeCombatant) continue;
                string[] id = enemy.stableId.Split('-');
                if (id.Length != 4 || !int.TryParse(id[2], out int patrol) || patrol < 1 || patrol > Words.Length / 2) continue;
                var phrase = game.dialogue.GetPhrase(Words[(patrol - 1) * 2 + (enemy.kind == EnemyBrain.Kind.Drone ? 1 : 0)]);
                if (phrase == null) continue;
                var label = game.hud.CreateDesktopAnswerMarker();
                label.name = "PatrolWord";
                label.text = phrase.english;
                label.enabled = false;
                float height = 1.8f;
                foreach (var renderer in enemy.visual.GetComponentsInChildren<Renderer>())
                    if (renderer.enabled) height = Mathf.Max(height, renderer.bounds.max.y - enemy.transform.position.y);
                entries.Add(new Entry { enemy = enemy, phrase = phrase, label = label, markerHeight = height + .26f, patrol = patrol });
            }
        }

        public void SetVolume(float value) { if (voice) voice.SetVolume(value); }
        public void SetPaused(bool paused) { if (voice) voice.SetPaused(paused); }

        void LateUpdate()
        {
            if (!game) return;
            bool route = OwnsRadio;
            if (route != owned)
            {
                owned = route;
                current = lastSpoken = -1;
                game.hud.HideRadio();
                if (owned) game.voice.Stop();
                else { voice.Stop(); game.listening.Resume(); }
            }
            var camera = game.player.viewCamera.transform;
            float best = float.NegativeInfinity;
            int next = -1;
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                entry.label.enabled = false;
                if (!route || game.Paused || !entry.enemy.gameObject.activeInHierarchy) continue;
                game.hud.PositionDesktopAnswerMarker(entry.label, entry.enemy.transform.position + Vector3.up * entry.markerHeight);
                Vector3 offset = entry.enemy.transform.position - camera.position;
                float distance = offset.magnitude;
                if (!entry.label.enabled || distance > 23f) continue;
                float score = Vector3.Dot(camera.forward, offset / Mathf.Max(distance, .01f)) * 18 - distance * .28f;
                if (i == current) score += 1.1f;
                if (score > best) { next = i; best = score; }
            }
            if (!route || game.Paused) return;
            if (next != current)
            {
                current = next;
                lastSwitch = Time.unscaledTime;
                if (current < 0) game.hud.HideRadio();
                else game.hud.ShowRouteVocabulary(CurrentWord, Replay);
            }
            if (current >= 0 && current != lastSpoken && !voice.IsPlaying && Time.unscaledTime >= lastSwitch + .35f)
                Replay();
        }

        public void Replay()
        {
            if (current < 0 || game.Paused) return;
            lastSpoken = current;
            if (voice.PlayPhrase(entries[current].phrase.id))
            {
                playedPatrols |= 1 << entries[current].patrol;
                Debug.Log("ES_ROUTE_VOCABULARY: " + entries[current].phrase.id);
            }
        }
    }
}
