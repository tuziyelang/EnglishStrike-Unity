using UnityEngine;
using UnityEngine.UI;

namespace EnglishStrike
{
    public sealed class EnglishTarget : MonoBehaviour
    {
        public string AnswerId { get; private set; }
        public string RoundToken { get; private set; }
        public string DisplayText => desktopLabel ? desktopLabel.text : label ? label.text : "";
        ListeningCombatDirector director;
        TextMesh label;
        Text desktopLabel;
        GameHud desktopHud;
        Transform visual;
        float markerHeight;
        Renderer[] body;
        Collider[] hitboxes;
        bool[] originalRendererVisibility;
        bool[] originalColliderVisibility;

        public void Bind(ListeningCombatDirector owner, string token, string answerId, string text)
        {
            director = owner; RoundToken = token; AnswerId = answerId;
            if (body == null)
            {
                body = GetComponent<EnemyBrain>().visual.GetComponentsInChildren<Renderer>(true);
                originalRendererVisibility = new bool[body.Length];
                for (int i = 0; i < body.Length; i++)
                    originalRendererVisibility[i] = body[i] && body[i].enabled;
            }
            if (hitboxes == null)
            {
                hitboxes = GetComponentsInChildren<Collider>(true);
                originalColliderVisibility = new bool[hitboxes.Length];
                for (int i = 0; i < hitboxes.Length; i++)
                    originalColliderVisibility[i] = hitboxes[i] && hitboxes[i].enabled;
            }
            if (!label && !desktopLabel && GameSession.Current is GameSession game && game.hud && game.hud.UsesDesktopLayout)
            {
                desktopHud = game.hud;
                desktopLabel = desktopHud.CreateDesktopAnswerMarker();
                var brain = GetComponent<EnemyBrain>();
                visual = brain.visual;
                float top = visual.position.y + 1f;
                foreach (var renderer in body)
                    if (renderer && renderer.enabled) top = Mathf.Max(top, renderer.bounds.max.y);
                markerHeight = top - visual.position.y + .19f;
            }
            if (!label && !desktopLabel)
            {
                var go = new GameObject("EnglishAnswerLabel"); go.transform.SetParent(transform, false);
                go.transform.localPosition = Vector3.up * 2.75f;
                label = go.AddComponent<TextMesh>();
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
                label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center;
                label.characterSize = .08f; label.fontSize = 48;
                label.color = new Color(.8f, 1, 1);
            }
            if (desktopLabel) desktopLabel.text = text;
            else label.text = text;
            SetSolved(false);
        }

        public ListeningCombatModel.HitResult ReceiveShot(long shotId)
        {
            return director ? director.HandleTargetHit(this, shotId) : ListeningCombatModel.HitResult.Ignored;
        }
        public void SetSolved(bool solved)
        {
            // Preserve intentionally hidden art-only legacy meshes across rounds.
            // A new imported Sentry mesh is visible, but the original low-poly
            // renderers must NOT be resurrected when SetSolved(false) runs.
            if (body != null)
                for (int i = 0; i < body.Length; i++)
                    if (body[i]) body[i].enabled = !solved && originalRendererVisibility[i];
            if (hitboxes != null)
                for (int i = 0; i < hitboxes.Length; i++)
                    if (hitboxes[i]) hitboxes[i].enabled = !solved && originalColliderVisibility[i];
            if (label) label.gameObject.SetActive(!solved);
            if (desktopLabel) desktopLabel.gameObject.SetActive(!solved);
        }
        void LateUpdate()
        {
            if (desktopLabel)
            {
                if (desktopLabel.gameObject.activeSelf && desktopHud && visual)
                    desktopHud.PositionDesktopAnswerMarker(desktopLabel, visual.position + Vector3.up * markerHeight);
                return;
            }
            if (!label || !Camera.main) return;
            // TextMesh front faces -Z; keep it facing the camera independent of robot yaw.
            var forward = label.transform.position - Camera.main.transform.position;
            if (forward.sqrMagnitude > .001f) label.transform.rotation = Quaternion.LookRotation(forward);
        }
        void OnDisable() { if (desktopLabel) desktopLabel.enabled = false; }
        void OnDestroy() { if (desktopLabel) Destroy(desktopLabel.gameObject); }
    }
}
