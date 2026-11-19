using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace EnglishStrike.Tests
{
    public sealed class WuhanVisualEnvironmentTests
    {
        [Test]
        public void OutdoorPassRestoresCameraAndAllSceneLightingAfterRollback()
        {
            var go = new GameObject("WuhanEnvironmentTest");
            var cam = go.AddComponent<Camera>();
            var state = go.AddComponent<WuhanVisualEnvironmentState>();
            var sunlightRoot = new GameObject("TemporarySun");
            var sun = sunlightRoot.AddComponent<Light>();

            var startingSkybox = RenderSettings.skybox;
            var startingSun = RenderSettings.sun;
            var ambient = RenderSettings.ambientMode;
            var sky = RenderSettings.ambientSkyColor;
            var equator = RenderSettings.ambientEquatorColor;
            var ground = RenderSettings.ambientGroundColor;
            var fog = RenderSettings.fog;
            var fogMode = RenderSettings.fogMode;
            var fogColor = RenderSettings.fogColor;
            var density = RenderSettings.fogDensity;
            var clear = cam.clearFlags;
            var back = cam.backgroundColor;
            cam.farClipPlane = 90;
            const float expectedFarClip = 90;

            try
            {
                state.Apply(cam, null, sun); // fallback solid sky, no Shader dependency
                Assert.That(state.Captured, Is.True);
                Assert.That(cam.clearFlags, Is.EqualTo(CameraClearFlags.SolidColor));
                Assert.That(cam.farClipPlane, Is.GreaterThanOrEqualTo(190f));
                Assert.That(RenderSettings.sun, Is.EqualTo(sun));
                Assert.That(RenderSettings.ambientMode, Is.EqualTo(AmbientMode.Trilight));
                Assert.That(RenderSettings.fog, Is.True);

                // Repeated Apply cannot overwrite the pre-Wuhan baseline.
                state.Apply(cam, null, sun);
                state.Restore();
                Assert.That(state.Captured, Is.False);
                Assert.That(cam.clearFlags, Is.EqualTo(clear));
                Assert.That(cam.backgroundColor, Is.EqualTo(back));
                Assert.That(cam.farClipPlane, Is.EqualTo(expectedFarClip).Within(.001f));
                Assert.That(RenderSettings.skybox, Is.EqualTo(startingSkybox));
                Assert.That(RenderSettings.sun, Is.EqualTo(startingSun));
                Assert.That(RenderSettings.ambientMode, Is.EqualTo(ambient));
                Assert.That(RenderSettings.ambientSkyColor, Is.EqualTo(sky));
                Assert.That(RenderSettings.ambientEquatorColor, Is.EqualTo(equator));
                Assert.That(RenderSettings.ambientGroundColor, Is.EqualTo(ground));
                Assert.That(RenderSettings.fog, Is.EqualTo(fog));
                Assert.That(RenderSettings.fogMode, Is.EqualTo(fogMode));
                Assert.That(RenderSettings.fogColor, Is.EqualTo(fogColor));
                Assert.That(RenderSettings.fogDensity, Is.EqualTo(density).Within(.000001f));
            }
            finally
            {
                state.Restore();
                Object.DestroyImmediate(sunlightRoot);
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void MissingCameraDoesNotOverrideSceneRenderSettings()
        {
            var parent = new GameObject("WuhanStateMissingCamera");
            var state = parent.AddComponent<WuhanVisualEnvironmentState>();
            try
            {
                state.Apply(null, null, null);
                Assert.That(state.Captured, Is.False);
            }
            finally { Object.DestroyImmediate(parent); }
        }
    }
}
