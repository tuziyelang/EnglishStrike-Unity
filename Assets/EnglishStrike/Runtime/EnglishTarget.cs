using UnityEngine;

namespace EnglishStrike
{
    public sealed class EnglishTarget : MonoBehaviour
    {
        public string AnswerId { get; private set; }
        public string RoundToken { get; private set; }
        public string DisplayText => label ? label.text : "";
        ListeningCombatDirector director;
        TextMesh label;
        Renderer[] body;
        Collider[] hitboxes;

        public void Bind(ListeningCombatDirector owner, string token, string answerId, string text)
        {
            director = owner; RoundToken = token; AnswerId = answerId;
            if (body == null) body = GetComponent<EnemyBrain>().visual.GetComponentsInChildren<Renderer>(true);
            if (hitboxes == null) hitboxes = GetComponentsInChildren<Collider>(true);
            if (!label)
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
            label.text = text;
            SetSolved(false);
        }

        public ListeningCombatModel.HitResult ReceiveShot(long shotId)
        {
            return director ? director.HandleTargetHit(this, shotId) : ListeningCombatModel.HitResult.Ignored;
        }
        public void SetSolved(bool solved)
        {
            if (body != null) foreach (var renderer in body) if (renderer) renderer.enabled = !solved;
            if (hitboxes != null) foreach (var collider in hitboxes) if (collider) collider.enabled = !solved;
            if (label) label.gameObject.SetActive(!solved);
        }
        void LateUpdate()
        {
            if (!label || !Camera.main) return;
            // TextMesh front faces -Z; keep it facing the camera independent of robot yaw.
            var forward = label.transform.position - Camera.main.transform.position;
            if (forward.sqrMagnitude > .001f) label.transform.rotation = Quaternion.LookRotation(forward);
        }
    }
}
