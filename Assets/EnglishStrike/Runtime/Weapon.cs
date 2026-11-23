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
        [SerializeField] Vector3 aimModelPosition = new Vector3(-.01f, -.15f, .42f);
        AmmoState rifleAmmo, rotaryAmmo;
        public AmmoState Ammo => IsRotary ? rotaryAmmo : rifleAmmo;
        public bool HasRotary => rotary;
        public bool IsRotary { get; private set; }
        RotaryPresentation rotary;
        Vector3 hipPosition, poseKick;
        Quaternion hipRotation;
        FirstPersonRiflePresentation firstPerson;
        float nextShot, reloadStart, dryUntil;
        Coroutine reloadRoutine;
        public long LastShotId { get; private set; }
        float ReloadSeconds => IsRotary ? 2.15f : reloadSeconds;
        public float ReloadProgress => Ammo != null && Ammo.Reloading ? Mathf.Clamp01((Time.time - reloadStart) / ReloadSeconds) : 0;
        void Awake()
        {
            rifleAmmo = new AmmoState(24, 24, 144);
            rotaryAmmo = new AmmoState(60, 60, 180);
            rotary = GetComponent<RotaryPresentation>();
            hipPosition = model.localPosition;
            hipRotation = model.localRotation;
            firstPerson = GetComponent<FirstPersonRiflePresentation>();
            var mount = GetComponent<UI.WeaponMountPoint>();
            if (!mount) mount = gameObject.AddComponent<UI.WeaponMountPoint>();
            mount.Initialize(model, muzzle);
        }
        public void Restore(int magazine, int reserve)
        {
            CancelReload();
            rifleAmmo = new AmmoState(24, magazine, reserve);
            nextShot = Time.time;
        }
        public void RestoreLoadout(SaveData data)
        {
            Restore(data.magazine, data.reserve);
            rotaryAmmo = new AmmoState(60, data.rotaryMagazine, data.rotaryReserve);
            SetLoadout(data.equippedWeapon == "ROTARY");
        }
        public void SaveLoadout(SaveData data)
        {
            data.magazine = rifleAmmo.Magazine;
            data.reserve = rifleAmmo.Reserve;
            if (!HasRotary) return;
            data.rotaryMagazine = rotaryAmmo.Magazine;
            data.rotaryReserve = rotaryAmmo.Reserve;
            data.equippedWeapon = IsRotary ? "ROTARY" : "XR24";
        }
        public void Equip(bool useRotary)
        {
            if (!rotary || !input || input.Blocked || Time.timeScale == 0 || motor.GetComponent<Health>().Dead) return;
            if (useRotary == IsRotary) return;
            SetLoadout(useRotary);
            GameSession.Current?.Save();
        }
        void SetLoadout(bool useRotary)
        {
            if (!rotary) return;
            CancelReload();
            IsRotary = useRotary;
            model.gameObject.SetActive(!useRotary);
            rotary.SetEquipped(useRotary);
            nextShot = Time.time + .22f;
        }
        public void CancelReload()
        {
            if (reloadRoutine != null) StopCoroutine(reloadRoutine);
            reloadRoutine = null;
            Ammo?.CancelReload();
        }
        void Update()
        {
            if (Time.timeScale == 0 || input.Blocked || motor.GetComponent<Health>().Dead) return;
            if (input.ReloadPressed) StartReload();
            if (IsRotary) rotary.UpdateSpin(input.Fire && !motor.Sprinting && !Ammo.Reloading && Ammo.Magazine > 0);
            if (input.Fire && !motor.Sprinting && Time.time >= nextShot) Fire();
        }
        void LateUpdate()
        {
            if (Time.timeScale == 0) return;
            bool aiming = input.Aim && (!firstPerson || !Ammo.Reloading);
            float fov = aiming ? IsRotary ? 63 : 48 : motor.Sprinting ? 79 : 72;
            motor.viewCamera.fieldOfView = Mathf.Lerp(motor.viewCamera.fieldOfView, fov, 12 * Time.deltaTime);
            if (IsRotary)
            {
                rotary.Present(aiming, motor.Moving, Ammo.Reloading, ReloadProgress, LastShotId);
                if (firstPerson) firstPerson.HoldRotary(rotary.View);
                return;
            }
            if (firstPerson)
            {
                firstPerson.Present(aiming, motor.Moving && motor.Grounded, motor.Sprinting,
                    Ammo.Reloading, ReloadProgress, LastShotId);
                return;
            }
            poseKick = Vector3.Lerp(poseKick, Vector3.zero, 13 * Time.deltaTime);
            float cycle = Ammo.Reloading ? Mathf.Sin(ReloadProgress * Mathf.PI) : 0;
            Vector3 bob = motor.Moving && motor.Grounded ? new Vector3(Mathf.Sin(Time.time * 9) * .008f, Mathf.Cos(Time.time * 18) * .006f, 0) : Vector3.zero;
            Vector3 target = (input.Aim ? aimModelPosition : hipPosition) + poseKick + bob + Vector3.down * cycle * .18f;
            model.localPosition = Vector3.Lerp(model.localPosition, target, 16 * Time.deltaTime);
            model.localRotation = Quaternion.Slerp(model.localRotation, hipRotation * Quaternion.Euler(cycle * 35, 0, -cycle * 23), 12 * Time.deltaTime);
        }
        void Fire()
        {
            if (Time.timeScale == 0 || input.Blocked || motor.GetComponent<Health>().Dead) return;
            if (Ammo.Reloading) return;
            if (IsRotary && Ammo.Magazine > 0 && !rotary.Ready) return;
            if (!Ammo.Fire())
            {
                if (Time.time >= dryUntil) { Play(dryClip, .55f); dryUntil = Time.time + .35f; }
                StartReload();
                return;
            }
            nextShot = Time.time + (IsRotary ? .075f : fireInterval);
            LastShotId++;
            Play(shotClip, 1);
            if (!IsRotary && muzzleFlash) muzzleFlash.Play();
            motor.Recoil(IsRotary ? .29f : input.Aim ? .65f : 1.1f);
            if (!firstPerson) poseKick += new Vector3(Random.Range(-.008f, .008f), .012f, -.055f);
            Vector3 origin = motor.viewCamera.transform.position;
            float spread = input.Aim ? .001f : motor.Moving ? .014f : .007f;
            var cam = motor.viewCamera.transform;
            Vector3 direction = (cam.forward + cam.right * Random.Range(-spread, spread) + cam.up * Random.Range(-spread, spread)).normalized;
            // Aim assist: if crosshair is near an enemy, gently pull the shot toward them.
            // This helps young players on touch screens without feeling like auto-aim.
            direction = ApplyAimAssist(origin, direction);
            Vector3 end = origin + direction * range;
            int mask = (1 << 0) | (1 << 10);
            bool hasHit = Physics.Raycast(origin, direction, out var hit, range, mask, QueryTriggerInteraction.Ignore);
            if (hasHit) end = hit.point;
            // Check cover before applying damage, not just before drawing the tracer.
            Vector3 barrel = IsRotary ? rotary.Muzzle.position : muzzle.position;
            bool blocked = Physics.Raycast(barrel, (end - barrel).normalized, out var obstruction,
                Vector3.Distance(barrel, end), 1 << 0, QueryTriggerInteraction.Ignore);
            if (blocked) end = obstruction.point;
            if (hasHit && !blocked)
            {
                var english = hit.collider.GetComponentInParent<EnglishTarget>();
                if (english)
                {
                    var result = english.ReceiveShot(LastShotId);
                    if (result == ListeningCombatModel.HitResult.Correct ||
                        result == ListeningCombatModel.HitResult.Wrong && GameSession.Current?.AllowListeningTextFallback == true)
                    {
                        GameSession.Current?.hud?.HitMarker(result == ListeningCombatModel.HitResult.Correct);
                        CombatFx.Current?.Impact(hit.point, hit.normal);
                    }
                }
                else
                {
                    var target = hit.collider.GetComponentInParent<Health>();
                    if (target && target.Hit(IsRotary ? 15 : damage)) GameSession.Current?.hud?.HitMarker(target.Dead);
                    CombatFx.Current?.Impact(hit.point, hit.normal);
                }
            }
            if (IsRotary || !firstPerson)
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
            yield return new WaitForSeconds(ReloadSeconds);
            Ammo.CompleteReload();
            reloadRoutine = null;
            GameSession.Current?.Save();
        }
        void Play(AudioClip clip, float volume) { if (sound && clip) sound.PlayOneShot(clip, FpsMotor.EffectsVolume * volume); }

        /// <summary>
        /// Gentle aim assist for touch screens. If an enemy is within a small angular
        /// threshold of the crosshair, blend the shot direction toward their center mass.
        /// Strength is deliberately mild so skilled play still matters.
        /// </summary>
        Vector3 ApplyAimAssist(Vector3 origin, Vector3 direction)
        {
            const float maxAngle = 6f;      // degrees: only assist when already close
            const float blend = 0.55f;      // how strongly to pull toward the target
            const float maxDist = 60f;      // ignore far-away enemies

            Transform best = null;
            float bestAngle = maxAngle;
            // Check both regular enemies (Health) and listening targets (EnglishTarget).
            var hits = Physics.SphereCastAll(origin, 1.2f, direction, maxDist,
                (1 << 0) | (1 << 10), QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                var t = h.collider.GetComponentInParent<Health>();
                var e = h.collider.GetComponentInParent<EnglishTarget>();
                if (t == null && e == null) continue;
                if (t != null && t.Dead) continue;
                Vector3 toTarget = (h.collider.bounds.center - origin).normalized;
                float angle = Vector3.Angle(direction, toTarget);
                if (angle < bestAngle)
                {
                    bestAngle = angle;
                    best = h.collider.transform;
                }
            }
            if (best == null) return direction;
            Vector3 targetDir = (best.GetComponent<Collider>().bounds.center - origin).normalized;
            return Vector3.Slerp(direction, targetDir, blend * (1 - bestAngle / maxAngle)).normalized;
        }
        void OnDisable()
        {
            if (reloadRoutine != null) StopCoroutine(reloadRoutine);
            reloadRoutine = null;
            Ammo?.CancelReload();
        }
    }
}
