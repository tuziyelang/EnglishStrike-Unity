using UnityEngine;
using UnityEngine.UI;

namespace EnglishStrike.UI
{
    /// <summary>Muse HUD presentation, bound to the generated Canvas by GameHud.</summary>
    public sealed class CombatHud : MonoBehaviour
    {
        [SerializeField] Text missionLabel, scoreLabel, hpText, ammoLabel, weaponNameLabel, reloadHint;
        [SerializeField] Image hpFill, crosshair, hitMarker, damageVignette;
        float hitUntil, damageUntil;
        bool desktopTypography;
        public void UseDesktopTypography() => desktopTypography = true;
        public void Bind(Text mission, Text score, Text hp, Image fill, Text ammo, Text weapon,
            Text reload, Image reticle, Image hit, Image damage)
        {
            missionLabel = mission; scoreLabel = score; hpText = hp; hpFill = fill;
            ammoLabel = ammo; weaponNameLabel = weapon; reloadHint = reload;
            crosshair = reticle; hitMarker = hit; damageVignette = damage;
            hitMarker.enabled = damageVignette.enabled = false;
        }
        public void SetHealth(int current, int maximum)
        {
            if (hpText) hpText.text = desktopTypography ? Mathf.Max(0, current) + " <size=16>HP</size>" :
                "HP " + Mathf.Max(0, current) + " / " + maximum;
            if (hpFill) hpFill.fillAmount = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0;
        }
        public void SetAmmo(int inMag, int reserve)
        { if (ammoLabel) ammoLabel.text = desktopTypography ? inMag + " <size=21><color=#D6D3C7>/ " + reserve + "</color></size>" : inMag + " / " + reserve; }
        public void SetReload(bool reloading, float progress)
        { if (reloadHint) reloadHint.text = reloading ? "RELOADING " + Mathf.CeilToInt(progress * 100) + "%" : ""; }
        public void SetWeaponName(string value) { if (weaponNameLabel) weaponNameLabel.text = value; }
        public void SetMission(string value) { if (missionLabel) missionLabel.text = value; }
        public void SetScore(int value) { if (scoreLabel) scoreLabel.text = "XP " + value; }
        public void SetCrosshairOnTarget(bool value)
        { if (crosshair) crosshair.color = value ? new Color(.3f, 1, .8f) : Color.white; }
        public void ShowHitMarker(bool killed = false)
        {
            if (!hitMarker) return;
            hitMarker.color = killed ? new Color(1, .7f, .2f) : Color.white;
            hitMarker.enabled = true; hitUntil = Time.unscaledTime + .16f;
        }
        public void ShowDamageFlash()
        { if (damageVignette) { damageVignette.enabled = true; damageUntil = Time.unscaledTime + .25f; } }
        void Update()
        {
            if (hitMarker && Time.unscaledTime >= hitUntil) hitMarker.enabled = false;
            if (damageVignette && Time.unscaledTime >= damageUntil) damageVignette.enabled = false;
        }
    }
}
