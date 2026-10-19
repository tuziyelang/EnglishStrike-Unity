using System.Collections;
using UnityEngine;

namespace EnglishStrike
{
    public sealed class Weapon : MonoBehaviour
    {
        public InputRouter input;
        public FpsMotor motor;
        public Transform model, muzzle;
        public AudioSource sound;
        public AudioClip shotClip, reloadClip, dryClip;
        public ParticleSystem muzzleFlash;
        public float damage = 22, fireInterval = .115f, reloadSeconds = 1.65f, range = 100;
        public AmmoState Ammo { get; private set; }
        Vector3 hipPosition, poseKick;
        Quaternion hipRotation;
        float nextShot, reloadStart, dryUntil;
        Coroutine reloadRoutine;
        public long LastShotId { get; private set; }
        public float ReloadProgress => Ammo != null && Ammo.Reloading ? Mathf.Clamp01((Time.time - reloadStart) / reloadSeconds) : 0;
        void Awake()
        {
            Ammo = new AmmoState(24, 24, 144);
            hipPosition = model.localPosition;
            hipRotation = model.localRotation;
        }
        public void Restore(int magazine, int reserve)
        {
            if (reloadRoutine != null) StopCoroutine(reloadRoutine);
            reloadRoutine = null;
            Ammo = new AmmoState(24, magazine, reserve);
            nextShot = Time.time;
        }
        void Update()
        {
            if (Time.timeScale == 0 || input.Blocked || motor.GetComponent<Health>().Dead) return;
            if (input.ReloadPressed) StartReload();
            if (input.Fire && !motor.Sprinting && Time.time >= nextShot) Fire();
        }
        void LateUpdate()
        {
            if (Time.timeScale == 0) return;
            float fov = input.Aim ? 48 : motor.Sprinting ? 79 : 72;
            motor.viewCamera.fieldOfView = Mathf.Lerp(motor.viewCamera.fieldOfView, fov, 12 * Time.deltaTime);
            poseKick = Vector3.Lerp(poseKick, Vector3.zero, 13 * Time.deltaTime);
            Vector3 ads = new Vector3(-.01f, -.15f, .42f);
            float cycle = Ammo.Reloading ? Mathf.Sin(ReloadProgress * Mathf.PI) : 0;
            Vector3 bob = motor.Moving && motor.Grounded ? new Vector3(Mathf.Sin(Time.time * 9) * .008f, Mathf.Cos(Time.time * 18) * .006f, 0) : Vector3.zero;
            Vector3 target = (input.Aim ? ads : hipPosition) + poseKick + bob + Vector3.down * cycle * .18f;
            model.localPosition = Vector3.Lerp(model.localPosition, target, 16 * Time.deltaTime);
            model.localRotation = Quaternion.Slerp(model.localRotation, hipRotation * Quaternion.Euler(cycle * 35, 0, -cycle * 23), 12 * Time.deltaTime);
        }
        void Fire()
        {
            if (Time.timeScale == 0 || input.Blocked || motor.GetComponent<Health>().Dead) return;
            if (Ammo.Reloading) return;
            if (!Ammo.Fire())
            {
                if (Time.time >= dryUntil) { Play(dryClip, .55f); dryUntil = Time.time + .35f; }
                StartReload();
                return;
            }
            nextShot = Time.time + fireInterval;
            LastShotId++;
            Play(shotClip, 1);
            if (muzzleFlash) muzzleFlash.Play();
            motor.Recoil(input.Aim ? .65f : 1.1f);
            poseKick += new Vector3(Random.Range(-.008f, .008f), .012f, -.055f);
            Vector3 origin = motor.viewCamera.transform.position;
            float spread = input.Aim ? .001f : motor.Moving ? .014f : .007f;
            var cam = motor.viewCamera.transform;
            Vector3 direction = (cam.forward + cam.right * Random.Range(-spread, spread) + cam.up * Random.Range(-spread, spread)).normalized;
            Vector3 end = origin + direction * range;
            int mask = (1 << 0) | (1 << 10);
            bool hasHit = Physics.Raycast(origin, direction, out var hit, range, mask, QueryTriggerInteraction.Ignore);
            if (hasHit) end = hit.point;
            // Check cover before applying damage, not just before drawing the tracer.
            Vector3 barrel = muzzle.position;
            bool blocked = Physics.Raycast(barrel, (end - barrel).normalized, out var obstruction,
                Vector3.Distance(barrel, end), 1 << 0, QueryTriggerInteraction.Ignore);
            if (blocked) end = obstruction.point;
            if (hasHit && !blocked)
            {
                var english = hit.collider.GetComponentInParent<EnglishTarget>();
                if (english)
                {
                    var result = english.ReceiveShot(LastShotId);
                    if (result == ListeningCombatModel.HitResult.Correct)
                    {
                        GameSession.Current?.hud?.HitMarker(true);
                        CombatFx.Current?.Impact(hit.point, hit.normal);
                    }
                }
                else
                {
                    var target = hit.collider.GetComponentInParent<Health>();
                    if (target && target.Hit(damage)) GameSession.Current?.hud?.HitMarker(target.Dead);
                    CombatFx.Current?.Impact(hit.point, hit.normal);
                }
            }
            CombatFx.Current?.Trace(barrel, end, new Color(.25f, .85f, 1));
        }
        public void StartReload()
        {
            if (Ammo.BeginReload()) reloadRoutine = StartCoroutine(Reload());
        }
        IEnumerator Reload()
        {
            reloadStart = Time.time;
            Play(reloadClip, .8f);
            yield return new WaitForSeconds(reloadSeconds);
            Ammo.CompleteReload();
            reloadRoutine = null;
            GameSession.Current?.Save();
        }
        void Play(AudioClip clip, float volume) { if (sound && clip) sound.PlayOneShot(clip, FpsMotor.EffectsVolume * volume); }
        void OnDisable()
        {
            if (reloadRoutine != null) StopCoroutine(reloadRoutine);
            reloadRoutine = null;
            Ammo?.CancelReload();
        }
    }
}
