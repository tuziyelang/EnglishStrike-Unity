using UnityEngine;

namespace EnglishStrike
{
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public sealed class FpsMotor : MonoBehaviour
    {
        public InputRouter input;
        public Transform cameraPivot;
        public Camera viewCamera;
        public AudioSource steps;
        public AudioClip footstep;
        public float walkSpeed = 4.6f, sprintSpeed = 7, crouchSpeed = 2.3f;
        CharacterController controller;
        Health health;
        float vertical, pitch, kick, stepClock;
        bool hasStreetCamera;
        float stride, walkMotion;
        public bool Grounded => controller && controller.isGrounded;
        public bool Moving => input && input.Move.sqrMagnitude > .05f;
        public bool Sprinting => input && input.Sprint && !input.Aim && !input.Crouch && Moving;
        void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            hasStreetCamera = viewCamera && viewCamera.GetComponent<StreetLightingProfile>();
        }
        void Update()
        {
            if (health.Dead || input.Blocked || Time.timeScale == 0) return;
            float sensitivity = GameSession.Current != null ? GameSession.Current.Data.settings.sensitivity : .13f;
            float aimScale = input.Aim ? .55f : 1;
            transform.Rotate(Vector3.up, input.Look.x * sensitivity * aimScale);
            pitch = Mathf.Clamp(pitch - input.Look.y * sensitivity * aimScale, -80, 80);
            kick = Mathf.MoveTowards(kick, 0, 10 * Time.deltaTime);
            cameraPivot.localRotation = Quaternion.Euler(pitch - kick, 0, 0);
            bool crouching = input.Crouch;
            // A standing capsule must not intersect a ceiling; ignore player/viewmodel layers.
            if (!crouching && controller.height < 1.75f)
                crouching = Physics.CheckCapsule(transform.position + Vector3.up * .4f,
                    transform.position + Vector3.up * 1.5f, .3f, 1 << 0, QueryTriggerInteraction.Ignore);
            float height = crouching ? 1.12f : 1.8f;
            controller.height = Mathf.MoveTowards(controller.height, height, 5 * Time.deltaTime);
            controller.center = Vector3.up * controller.height * .5f;
            cameraPivot.localPosition = Vector3.up * (controller.height - .16f);
            if (hasStreetCamera)
            {
                float target = controller.isGrounded && Moving ? (Sprinting ? 1f : .65f) : 0;
                if (input.Aim) target *= .30f;
                walkMotion = Mathf.Lerp(walkMotion, target, 1 - Mathf.Exp(-10 * Time.deltaTime));
                stride += Time.deltaTime * (Sprinting ? 12f : 8f);
                cameraPivot.localPosition += new Vector3(Mathf.Sin(stride * .5f) * .016f,
                    Mathf.Cos(stride) * .022f, 0) * walkMotion;
            }
            if (controller.isGrounded && vertical < 0) vertical = -2;
            if (input.JumpPressed && controller.isGrounded && !crouching) vertical = Mathf.Sqrt(2 * 22f * 1.15f);
            vertical = Mathf.Max(-45, vertical - 22 * Time.deltaTime);
            float speed = crouching ? crouchSpeed : Sprinting ? sprintSpeed : walkSpeed;
            Vector3 movement = transform.TransformDirection(new Vector3(input.Move.x, 0, input.Move.y));
            controller.Move((movement * speed + Vector3.up * vertical) * Time.deltaTime);
            if (transform.position.y < -10) GameSession.Current?.Respawn();
            if (controller.isGrounded && Moving)
            {
                stepClock -= Time.deltaTime;
                if (stepClock <= 0)
                {
                    stepClock = Sprinting ? .29f : .45f;
                    if (steps && footstep) steps.PlayOneShot(footstep, EffectsVolume * .4f);
                }
            }
        }
        public void Recoil(float degrees) => kick = Mathf.Min(9, kick + degrees);
        public void Teleport(Vector3 position, float yaw)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            controller.enabled = true;
            vertical = pitch = kick = 0;
            stride = walkMotion = 0;
        }
        public static float EffectsVolume => GameSession.Current != null ? GameSession.Current.Data.settings.effectsVolume : .75f;
    }
}
