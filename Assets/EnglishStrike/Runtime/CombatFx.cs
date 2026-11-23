using UnityEngine;

namespace EnglishStrike
{
    public sealed class CombatFx : MonoBehaviour
    {
        public static CombatFx Current { get; private set; }
        public Material lineMaterial, particleMaterial;
        const int PoolSize = 24;
        readonly LineRenderer[] lines = new LineRenderer[PoolSize];
        readonly float[] expiry = new float[PoolSize];
        readonly ParticleSystem[] impacts = new ParticleSystem[PoolSize];
        int lineIndex, impactIndex;
        void Awake()
        {
            Current = this;
            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject("Tracer_" + i);
                go.transform.SetParent(transform);
                var line = go.AddComponent<LineRenderer>();
                line.sharedMaterial = lineMaterial;
                line.positionCount = 2; line.startWidth = .018f; line.endWidth = .008f;
                line.enabled = false; lines[i] = line;
                var sparks = new GameObject("Impact_" + i);
                sparks.transform.SetParent(transform);
                var ps = sparks.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.playOnAwake = false; main.loop = false; main.duration = .3f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(.12f, .3f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1, 4);
                main.startSize = new ParticleSystem.MinMaxCurve(.015f, .045f);
                main.startColor = new Color(1, .65f, .18f);
                main.gravityModifier = .5f; main.maxParticles = 16;
                var emission = ps.emission; emission.rateOverTime = 0;
                var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 55;
                ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMaterial;
                impacts[i] = ps;
            }
        }
        public void Trace(Vector3 start, Vector3 end, Color color)
        {
            var line = lines[lineIndex];
            line.SetPosition(0, start); line.SetPosition(1, end);
            line.startColor = line.endColor = color; line.enabled = true;
            expiry[lineIndex] = Time.time + .055f;
            lineIndex = (lineIndex + 1) % PoolSize;
        }
        public void Impact(Vector3 position, Vector3 normal)
        {
            var ps = impacts[impactIndex];
            ps.transform.SetPositionAndRotation(position + normal * .01f, Quaternion.LookRotation(normal));
            ps.Emit(10);
            impactIndex = (impactIndex + 1) % PoolSize;
        }
        void Update()
        {
            for (int i = 0; i < PoolSize; i++) if (lines[i].enabled && Time.time >= expiry[i]) lines[i].enabled = false;
        }
        void OnDestroy() { if (Current == this) Current = null; }
    }
}
