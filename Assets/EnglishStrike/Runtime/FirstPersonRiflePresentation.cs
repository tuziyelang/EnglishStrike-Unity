using UnityEngine;

namespace EnglishStrike
{
    // Only the dedicated desktop scene uses this view model. Weapon owns the gameplay state.
    [DisallowMultipleComponent]
    public sealed class FirstPersonRiflePresentation : MonoBehaviour
    {
        [SerializeField] Transform armRig, rightWrist, supportWrist, magazineWrist, magazine, action;
        [SerializeField] Transform viewSpace, rifle, optic;
        [SerializeField] GameObject spentMagazine, incomingMagazine;
        [SerializeField] Transform flash;

        RigArm left, right;
        SkinnedMeshRenderer skin;
        Vector3 magazineHome, magazineGrip, actionHome, hipPosition, aimPosition;
        Quaternion magazineRotation, hipRotation;
        float aimBlend, shotAt = -10, phase;
        long displayedShot;

        public bool ArmsVisible => left != null && right != null && skin && skin.isVisible;
        public float MagazineTravel => magazine.parent.TransformVector(magazine.localPosition - magazineHome).magnitude;
        public float RecoilAmount { get; private set; }

        public void Configure(Transform rig, Transform weaponModel, Transform receiverOptic, Transform rightMarker,
            Transform supportMarker, Transform magazineMarker, Transform magazinePivot, Transform actionPart,
            GameObject spent, GameObject incoming, Transform muzzleBurst)
        {
            armRig = rig;
            rifle = weaponModel;
            viewSpace = rifle.parent;
            optic = receiverOptic;
            rightWrist = rightMarker;
            supportWrist = supportMarker;
            magazineWrist = magazineMarker;
            magazine = magazinePivot;
            action = actionPart;
            spentMagazine = spent;
            incomingMagazine = incoming;
            flash = muzzleBurst;
        }

        void Awake()
        {
            hipPosition = rifle.localPosition;
            hipRotation = rifle.localRotation;
            Vector3 opticOffset = viewSpace.InverseTransformPoint(optic.position) - hipPosition;
            aimPosition = new Vector3(-opticOffset.x, -.003f - opticOffset.y, .386f);
            magazineHome = magazine.localPosition;
            magazineRotation = magazine.localRotation;
            magazineGrip = magazine.InverseTransformPoint(magazineWrist.position);
            actionHome = action.localPosition;
            skin = armRig.GetComponentInChildren<SkinnedMeshRenderer>();
            left = new RigArm(armRig, false);
            right = new RigArm(armRig, true);
        }

        public void HoldRotary(Transform grip)
        {
            var leftBasis = Quaternion.LookRotation(grip.forward + grip.up * .1f, -grip.right);
            var rightBasis = Quaternion.LookRotation(grip.forward + grip.up * .14f, grip.right);
            left.Pose(viewSpace.TransformPoint(new Vector3(-.18f, -.35f, .16f)),
                grip.TransformPoint(new Vector3(-.098f, .011f, .192f)),
                viewSpace.TransformDirection(new Vector3(-.67f, -.8f, -.1f)), leftBasis, .91f, 0);
            right.Pose(viewSpace.TransformPoint(new Vector3(.23f, -.34f, -.015f)),
                grip.TransformPoint(new Vector3(.081f, -.031f, -.11f)),
                viewSpace.TransformDirection(new Vector3(.69f, -.78f, -.15f)), rightBasis, 1f, 0);
        }

        public void Present(bool aim, bool moving, bool sprinting, bool reloading, float reload, long shot)
        {
            if (shot != displayedShot)
            {
                displayedShot = shot;
                shotAt = Time.time;
            }
            float age = Mathf.Max(0, Time.time - shotAt);
            float kick = Mathf.Exp(-age * 20f) * (1 - Mathf.Exp(-(age + .008f) * 240f));
            RecoilAmount = kick;
            aimBlend = Mathf.Lerp(aimBlend, aim && !reloading ? 1 : 0, 1 - Mathf.Exp(-15 * Time.deltaTime));
            phase += Time.deltaTime * (moving ? 8.6f : 1.8f);
            float bobStrength = (moving ? .012f : .0018f) * Mathf.Lerp(1, .34f, aimBlend);
            Vector3 sway = new Vector3(Mathf.Sin(phase) * bobStrength, Mathf.Cos(phase * 2) * bobStrength * .7f, 0);
            float tilt = reloading ? Ease(reload, 0, .19f) * (1 - Ease(reload, .75f, 1)) : 0;
            float run = sprinting && !reloading ? 1f - aimBlend : 0;
            rifle.localPosition = Vector3.Lerp(hipPosition, aimPosition, aimBlend) + sway
                + new Vector3(-.052f, .112f, .065f) * tilt
                + new Vector3(.028f, -.043f, -.028f) * run
                + new Vector3(0, .009f, -.047f) * kick;
            rifle.localRotation = hipRotation * Quaternion.Euler(-2.1f * kick + 4 * tilt + 12 * run,
                -19 * tilt - 10 * run, -23 * tilt - 8 * run + kick * 1.5f);
            if (flash)
            {
                bool lighting = age < .042f;
                if (flash.gameObject.activeSelf != lighting) flash.gameObject.SetActive(lighting);
                if (lighting)
                {
                    flash.rotation = Quaternion.LookRotation((flash.position - viewSpace.position).normalized, viewSpace.up)
                        * Quaternion.Euler(0, 0, displayedShot * 47 % 360);
                    flash.localScale = Vector3.one * Mathf.Lerp(.118f, .073f, age / .042f);
                }
            }

            // These are authored animation paths for the game's separate magazine and support hand.
            float withdraw = Ease(reload, .25f, .49f);
            float insert = Ease(reload, .52f, .76f);
            Vector3 lowered = new Vector3(-.10f, -.205f, .012f);
            Vector3 offset = lowered * (reload < .5f ? withdraw : 1 - insert);
            float magazineTilt = reload < .5f ? withdraw : 1 - insert;
            magazine.localPosition = magazineHome + magazine.parent.InverseTransformVector(rifle.TransformVector(offset));
            magazine.localRotation = magazineRotation * Quaternion.Euler(5 * magazineTilt, -8 * magazineTilt, -20 * magazineTilt);
            bool showSpent = !reloading || reload < .47f;
            bool showIncoming = reloading && reload >= .54f;
            if (spentMagazine.activeSelf != showSpent) spentMagazine.SetActive(showSpent);
            if (incomingMagazine.activeSelf != showIncoming) incomingMagazine.SetActive(showIncoming);
            action.localPosition = actionHome - action.parent.InverseTransformVector(rifle.forward * (.035f * kick));

            float handOnMagazine = reloading ? Ease(reload, .08f, .25f) * (1 - Ease(reload, .76f, .99f)) : 0;
            Vector3 magazineHand = magazine.TransformPoint(magazineGrip);
            var muzzleDirection = rifle.forward;
            var supportDirection = Vector3.Lerp(muzzleDirection, rifle.forward + rifle.up * .23f, handOnMagazine);
            left.Pose(viewSpace.TransformPoint(new Vector3(-.18f, -.35f, .16f)),
                Vector3.Lerp(supportWrist.position, magazineHand, handOnMagazine),
                viewSpace.TransformDirection(new Vector3(-.67f, -.80f, -.10f)),
                Quaternion.LookRotation(supportDirection, -rifle.right), Mathf.Lerp(.83f, .68f, handOnMagazine), 0);
            right.Pose(viewSpace.TransformPoint(new Vector3(.23f, -.34f, -.015f)), rightWrist.position,
                viewSpace.TransformDirection(new Vector3(.69f, -.78f, -.15f)),
                Quaternion.LookRotation(muzzleDirection + rifle.up * .16f, rifle.right), 1, kick);
        }

        static float Ease(float t, float from, float to)
        {
            float x = Mathf.InverseLerp(from, to, t);
            return x * x * (3 - 2 * x);
        }

        sealed class RigArm
        {
            readonly Transform upper, fore, hand;
            readonly Quaternion upperAxis, foreAxis, handAxis;
            readonly float upperLength, foreLength;
            readonly Finger[] fingers;

            public RigArm(Transform rig, bool right)
            {
                string side = right ? "Right" : "Left";
                var bones = rig.GetComponentsInChildren<Transform>(true);
                Transform Bone(string suffix) => System.Array.Find(bones, node => node.name == side + suffix);
                upper = Bone("Arm");
                fore = Bone("ForeArm");
                hand = Bone("Hand");
                upperLength = Vector3.Distance(upper.position, fore.position);
                foreLength = Vector3.Distance(fore.position, hand.position);
                var upperDirection = (fore.position - upper.position).normalized;
                var foreDirection = (hand.position - fore.position).normalized;
                upperAxis = Quaternion.Inverse(Quaternion.LookRotation(upperDirection, rig.up)) * upper.rotation;
                foreAxis = Quaternion.Inverse(Quaternion.LookRotation(foreDirection, rig.up)) * fore.rotation;

                // The rest hand's fingers point out to the side and its knuckles face up.
                var index = Bone("HandIndex1");
                var pinky = Bone("HandPinky1");
                var restHand = Quaternion.LookRotation((index.position + pinky.position) * .5f - hand.position, rig.up);
                handAxis = Quaternion.Inverse(restHand) * hand.rotation;
                string[] names = { "Index", "Middle", "Ring", "Pinky", "Thumb" };
                fingers = new Finger[names.Length * 3];
                int slot = 0;
                foreach (string name in names)
                    for (int i = 1; i <= 3; i++)
                    {
                        var joint = Bone("Hand" + name + i);
                        var worldAxis = restHand * Vector3.right;
                        if (name == "Thumb") worldAxis = restHand * new Vector3(.70f, right ? -.20f : .20f, right ? .65f : -.65f);
                        fingers[slot++] = new Finger(joint, worldAxis, name == "Index" && right, name == "Thumb", i);
                    }
            }

            public void Pose(Vector3 shoulder, Vector3 target, Vector3 pole, Quaternion wristBasis, float curl, float trigger)
            {
                var forward = (target - shoulder).normalized;
                var bend = Vector3.ProjectOnPlane(pole, forward).normalized;
                float distance = Mathf.Clamp(Vector3.Distance(target, shoulder),
                    Mathf.Abs(upperLength - foreLength) + .001f, upperLength + foreLength - .001f);
                Vector3 wrist = shoulder + forward * distance;
                float along = (upperLength * upperLength + distance * distance - foreLength * foreLength) / (2 * distance);
                float height = Mathf.Sqrt(Mathf.Max(0, upperLength * upperLength - along * along));
                Vector3 elbow = shoulder + forward * along + bend * height;
                upper.SetPositionAndRotation(shoulder, Quaternion.LookRotation(elbow - shoulder, wristBasis * Vector3.up) * upperAxis);
                fore.SetPositionAndRotation(elbow, Quaternion.LookRotation(wrist - elbow, wristBasis * Vector3.up) * foreAxis);
                hand.SetPositionAndRotation(wrist, wristBasis * handAxis);
                hand.localScale = Vector3.one * .91f;
                foreach (var finger in fingers) finger.Pose(curl, trigger);
            }

            readonly struct Finger
            {
                readonly Transform joint;
                readonly Quaternion rest;
                readonly Vector3 hinge;
                readonly float closed, squeeze;

                public Finger(Transform joint, Vector3 worldAxis, bool index, bool thumb, int segment)
                {
                    this.joint = joint;
                    rest = joint.localRotation;
                    hinge = joint.InverseTransformDirection(worldAxis);
                    closed = thumb ? (segment == 1 ? 17 : 24)
                        : index ? (segment == 1 ? 16 : 29)
                        : segment == 1 ? 56 : segment == 2 ? 73 : 37;
                    squeeze = index ? (segment == 1 ? 8 : 14) : 0;
                }

                public void Pose(float curl, float trigger)
                {
                    joint.localRotation = rest * Quaternion.AngleAxis(closed * curl + squeeze * trigger, hinge);
                }
            }
        }
    }
}
