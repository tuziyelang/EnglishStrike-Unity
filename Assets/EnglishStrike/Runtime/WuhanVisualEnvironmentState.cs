using UnityEngine;
using UnityEngine.Rendering;

namespace EnglishStrike
{
    /// <summary>
    /// Serialized scene-level rollback for the generated outdoor Wuhan look.
    /// The standard ProjectBuilder CombatLab camera/RenderSettings can be
    /// restored without remembering fragile hardcoded colors or asset paths.
    /// No effect on gameplay physics, audio or English learning state.
    /// </summary>
    public sealed class WuhanVisualEnvironmentState : MonoBehaviour
    {
        [SerializeField] Camera sceneCamera;
        [SerializeField] CameraClearFlags previousClearFlags;
        [SerializeField] Color previousBackgroundColor;
        [SerializeField] float previousFarClip;
        [SerializeField] Material previousSkybox;
        [SerializeField] Light previousSun;
        [SerializeField] AmbientMode previousAmbientMode;
        [SerializeField] Color previousAmbientSky;
        [SerializeField] Color previousAmbientEquator;
        [SerializeField] Color previousAmbientGround;
        [SerializeField] bool previousFog;
        [SerializeField] FogMode previousFogMode;
        [SerializeField] Color previousFogColor;
        [SerializeField] float previousFogDensity;
        [SerializeField] bool captured;

        public bool Captured => captured;

        public void Apply(Camera camera, Material outdoorSkybox, Light sunlight)
        {
            if (!camera) return;
            // A new visual pass first removes/restores the previous one; doing
            // this twice on the same component must not overwrite the baseline.
            if (!captured)
            {
                sceneCamera = camera;
                previousClearFlags = camera.clearFlags;
                previousBackgroundColor = camera.backgroundColor;
                previousFarClip = camera.farClipPlane;
                previousSkybox = RenderSettings.skybox;
                previousSun = RenderSettings.sun;
                previousAmbientMode = RenderSettings.ambientMode;
                previousAmbientSky = RenderSettings.ambientSkyColor;
                previousAmbientEquator = RenderSettings.ambientEquatorColor;
                previousAmbientGround = RenderSettings.ambientGroundColor;
                previousFog = RenderSettings.fog;
                previousFogMode = RenderSettings.fogMode;
                previousFogColor = RenderSettings.fogColor;
                previousFogDensity = RenderSettings.fogDensity;
                captured = true;
            }

            camera.backgroundColor = new Color(.61f, .75f, .84f);
            camera.clearFlags = outdoorSkybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            camera.farClipPlane = Mathf.Max(previousFarClip, 190f);
            if (outdoorSkybox) RenderSettings.skybox = outdoorSkybox;
            if (sunlight) RenderSettings.sun = sunlight;

            // Hazy late-afternoon Wuhan river-city palette. Ambient Trilight
            // gives outdoor depth even when Android disables realtime shadows.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.59f, .72f, .78f);
            RenderSettings.ambientEquatorColor = new Color(.62f, .59f, .52f);
            RenderSettings.ambientGroundColor = new Color(.26f, .28f, .25f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.64f, .72f, .76f);
            RenderSettings.fogDensity = .0033f;
        }

        /// <summary>
        /// Called by WuhanStreetVisualPass.RemoveVisuals and before regenerating
        /// the visual pass. The original camera and scene render settings return.
        /// </summary>
        public void Restore()
        {
            if (!captured) return;
            if (sceneCamera)
            {
                sceneCamera.clearFlags = previousClearFlags;
                sceneCamera.backgroundColor = previousBackgroundColor;
                sceneCamera.farClipPlane = previousFarClip;
            }
            RenderSettings.skybox = previousSkybox;
            RenderSettings.sun = previousSun;
            RenderSettings.ambientMode = previousAmbientMode;
            RenderSettings.ambientSkyColor = previousAmbientSky;
            RenderSettings.ambientEquatorColor = previousAmbientEquator;
            RenderSettings.ambientGroundColor = previousAmbientGround;
            RenderSettings.fog = previousFog;
            RenderSettings.fogMode = previousFogMode;
            RenderSettings.fogColor = previousFogColor;
            RenderSettings.fogDensity = previousFogDensity;
            captured = false;
        }
    }
}
