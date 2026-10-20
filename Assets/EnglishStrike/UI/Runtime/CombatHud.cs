// English Strike: Combat HUD controller (redesign per Art Reference 04).
// Built entirely with real Unity UI controls (Canvas, Image, TextMeshPro).
// Layout: slim top bar, HP bottom-left above joystick, ammo bottom-right,
// crosshair center, hit marker flash, damage vignette.
// This script only READS game state through events and public setters;
// it does not modify shooting, AI, listening, or save systems.
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EnglishStrike.UI
{
    public sealed class CombatHud : MonoBehaviour
    {
        [Header("Top bar")]
        [SerializeField] TMP_Text missionLabel;      // e.g. "MISSION 3 · LISTEN & STRIKE"
        [SerializeField] TMP_Text scoreLabel;        // e.g. "SCORE 1250"
        [SerializeField] Image shieldIcon;

        [Header("Player status (bottom-left)")]
        [SerializeField] Slider hpBar;
        [SerializeField] TMP_Text hpText;            // e.g. "100"

        [Header("Weapon status (bottom-right)")]
        [SerializeField] TMP_Text ammoLabel;         // e.g. "30 / 120"
        [SerializeField] TMP_Text weaponNameLabel;   // e.g. "ES-AR01"
        [SerializeField] GameObject reloadHint;      // "RELOAD" prompt when mag empty

        [Header("Center")]
        [SerializeField] Image crosshair;            // turns red/orange over a target
        [SerializeField] Image hitMarker;            // flashes on successful hit
        [SerializeField] Image damageVignette;       // red edge flash when hurt

        [Header("Radio / subtitle bar (bottom-center)")]
        [SerializeField] GameObject radioPanel;
        [SerializeField] TMP_Text radioSpeaker;      // e.g. "TOBY"
        [SerializeField] TMP_Text radioText;         // English subtitle / dialogue line

        [Header("Colors")]
        [SerializeField] Color crosshairIdle = Color.white;
        [SerializeField] Color crosshairOnTarget = new Color(1f, 0.45f, 0.2f);

        float hitMarkerTimer;
        float vignetteTimer;

        void Update()
        {
            if (hitMarkerTimer > 0f)
            {
                hitMarkerTimer -= Time.unscaledDeltaTime;
                if (hitMarkerTimer <= 0f) hitMarker.gameObject.SetActive(false);
            }
            if (vignetteTimer > 0f)
            {
                vignetteTimer -= Time.unscaledDeltaTime;
                var c = damageVignette.color;
                c.a = Mathf.Clamp01(vignetteTimer / 0.4f) * 0.45f;
                damageVignette.color = c;
                if (vignetteTimer <= 0f) damageVignette.gameObject.SetActive(false);
            }
        }

        // ---- Public state setters (called by existing game systems) ----

        public void SetHealth(int current, int max)
        {
            if (hpBar != null) { hpBar.maxValue = max; hpBar.value = current; }
            if (hpText != null) hpText.text = current.ToString();
        }

        public void SetAmmo(int inMag, int reserve)
        {
            if (ammoLabel != null) ammoLabel.text = $"{inMag} / {reserve}";
            if (reloadHint != null) reloadHint.SetActive(inMag == 0);
        }

        public void SetWeaponName(string name)
        {
            if (weaponNameLabel != null) weaponNameLabel.text = name;
        }

        public void SetMission(string text)
        {
            if (missionLabel != null) missionLabel.text = text;
        }

        public void SetScore(int score)
        {
            if (scoreLabel != null) scoreLabel.text = $"SCORE {score}";
        }

        public void SetShieldVisible(bool visible)
        {
            if (shieldIcon != null) shieldIcon.gameObject.SetActive(visible);
        }

        /// <summary>Call every frame from weapon raycast: true when crosshair is over an enemy.</summary>
        public void SetCrosshairOnTarget(bool onTarget)
        {
            if (crosshair != null) crosshair.color = onTarget ? crosshairOnTarget : crosshairIdle;
        }

        public void ShowHitMarker()
        {
            if (hitMarker == null) return;
            hitMarker.gameObject.SetActive(true);
            hitMarkerTimer = 0.12f;
        }

        public void ShowDamageFlash()
        {
            if (damageVignette == null) return;
            damageVignette.gameObject.SetActive(true);
            vignetteTimer = 0.4f;
        }

        /// <summary>Radio/subtitle line from Toby or NPC. speaker e.g. "TOBY".</summary>
        public void ShowRadioLine(string speaker, string englishLine)
        {
            if (radioPanel != null) radioPanel.SetActive(true);
            if (radioSpeaker != null) radioSpeaker.text = speaker;
            if (radioText != null) radioText.text = englishLine;
        }

        public void HideRadioLine()
        {
            if (radioPanel != null) radioPanel.SetActive(false);
        }
    }
}
