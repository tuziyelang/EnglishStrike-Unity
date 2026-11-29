using UnityEngine;
using UnityEngine.InputSystem;

namespace EnglishStrike
{
    /// <summary>
    /// Optional component on a real scene prop. Radio uses a verified textbook
    /// line; interacting gives a game reward, NOT English mastery credit.
    /// No vocabulary labels on enemies and no shooting-answer quiz.
    /// Wire only after selecting an existing quality 3D prop.
    /// </summary>
    public sealed class TextbookMissionInteraction : MonoBehaviour
    {
        [SerializeField] string missionId = "unit1-hello-checkpoint";
        [SerializeField] string worldTargetId = "checkpoint_console";
        [SerializeField] float interactionDistance = 2.5f;
        [SerializeField] bool startOnEnable;

        GameSession game;
        TextbookMission mission;
        bool active, completed;
        public bool Active => active;
        public bool Completed => completed;

        void Start()
        {
            game = GameSession.Current;
            if (startOnEnable) Begin();
        }

        public bool Begin()
        {
            if (completed || game == null || game.dialogue == null) return false;
            var catalog = TextbookMissionCatalog.Load();
            mission = catalog?.Find(missionId);
            if (!TextbookMissionCatalog.IsGrounded(mission, game.dialogue) ||
                mission.worldTargetId != worldTargetId)
            {
                Debug.LogWarning("[TextbookMission] Missing or ungrounded task: " + missionId);
                return false;
            }
            active = true;
            if (game.hud)
                game.hud.ShowRouteVocabulary(game.dialogue.GetPhrase(mission.phraseId), null, Replay);
            Replay();
            return true;
        }

        public void Replay()
        {
            if (!active || !game || game.Paused) return;
            game.voice.PlayPhrase(mission.phraseId);
        }

        void Update()
        {
            if (!active || completed || game == null || game.Paused || Application.isMobilePlatform) return;
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) TryInteract();
        }

        // A mobile HUD interaction can invoke the same method later.
        public bool TryInteract()
        {
            if (!active || completed || game == null || game.Paused || !game.player || !game.weapon)
                return false;
            var camera = game.player.viewCamera;
            if (!camera) return false;
            var ray = new Ray(camera.transform.position, camera.transform.forward);
            if (!Physics.Raycast(ray, out var hit, Mathf.Max(0.5f, interactionDistance), ~0,
                    QueryTriggerInteraction.Collide)) return false;
            if (hit.collider.GetComponentInParent<TextbookMissionInteraction>() != this) return false;

            completed = true;
            active = false;
            if (game.hud) game.hud.HideRadio();
            if (mission.ammoReward > 0) game.weapon.Ammo.AddReserve(mission.ammoReward);
            Debug.Log("ES_TEXTBOOK_INTERACTION: " + mission.id + " page=" + mission.page +
                      " (world interaction only, no language mastery credit)");
            return true;
        }
    }
}
