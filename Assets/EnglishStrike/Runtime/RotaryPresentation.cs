using UnityEngine;

namespace EnglishStrike
{
    public sealed class RotaryPresentation : MonoBehaviour
    {
        [SerializeField] Transform view, rotor, muzzle, flash;
        [SerializeField] Light burst;
        public Transform View => view;
        public Transform Muzzle => muzzle;
        public bool Ready => spin >= .82f;
        public float Spin => spin;
        float spin, shotAt = -10;
        long shotId;

        public void Configure(Transform body, Transform barrels, Transform tip, Light light, Transform flashQuad)
        { view = body; rotor = barrels; muzzle = tip; burst = light; flash = flashQuad; }

        public void SetEquipped(bool equipped)
        {
            view.gameObject.SetActive(equipped);
            if (!equipped) { spin = 0; burst.enabled = false; flash.gameObject.SetActive(false); }
            shotId = GetComponent<Weapon>().LastShotId;
            shotAt = -10;
        }

        public void UpdateSpin(bool trigger)
        {
            spin = Mathf.MoveTowards(spin, trigger ? 1 : 0, Time.deltaTime * (trigger ? 2.9f : 2.15f));
            rotor.Rotate(Vector3.forward, spin * 650 * Time.deltaTime, Space.Self);
        }

        public void Present(bool aim, bool moving, bool reloading, float reload, long lastShot)
        {
            if (lastShot != shotId) { shotAt = Time.time; shotId = lastShot; }
            float age = Time.time - shotAt;
            float recoil = Mathf.Exp(-age * 34f);
            float lower = reloading ? Mathf.Sin(reload * Mathf.PI) : 0;
            Vector3 carry = aim ? new Vector3(.145f, -.25f, .66f) : new Vector3(.245f, -.27f, .65f);
            carry += new Vector3(0, -.12f * lower, -.026f * recoil);
            if (moving) carry.y += Mathf.Cos(Time.time * 17) * .008f;
            view.localPosition = Vector3.Lerp(view.localPosition, carry, Time.deltaTime * 18);
            view.localRotation = Quaternion.Euler(-2.4f + 19f * lower - recoil * 2, -10, -7 * lower);
            burst.enabled = age < .038f;
            if (burst.enabled != flash.gameObject.activeSelf) flash.gameObject.SetActive(burst.enabled);
            if (burst.enabled) flash.rotation = view.parent.rotation;
        }
    }
}
