using UnityEngine;

namespace EnglishStrike
{
    /// <summary>Moves the imported graphic only. Enemy navigation and hitboxes are left in world space.</summary>
    public sealed class DroneFlightVisual : MonoBehaviour
    {
        public Transform[] rotors;
        Vector3 previousPosition, velocity;
        Quaternion rest;
        Transform frame;
        float phase;

        void OnEnable()
        {
            frame = transform.parent;
            previousPosition = frame.position;
            rest = transform.localRotation;
            phase = Mathf.Abs(frame.position.x) * .14f;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt < .00001f) return;
            Vector3 movement = frame.InverseTransformDirection((frame.position - previousPosition) / dt);
            previousPosition = frame.position;
            velocity = Vector3.Lerp(velocity, Vector3.ClampMagnitude(movement, 4), 1 - Mathf.Exp(-7 * dt));
            phase += dt * 4;
            transform.localRotation = Quaternion.Euler(velocity.z * 2.3f + Mathf.Sin(phase) * .8f, 0,
                -velocity.x * 2.3f + Mathf.Cos(phase * .77f) * 1.2f) * rest;
            for (int i = 0; i < rotors.Length; i++)
                if (rotors[i]) rotors[i].Rotate(transform.up, (i % 2 == 0 ? 1 : -1) * dt * 2080, Space.World);
        }
    }
}
