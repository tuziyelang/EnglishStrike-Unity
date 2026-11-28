using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EnglishStrike
{
    public sealed class StreetLightingProfile : MonoBehaviour
    {
        public UniversalRenderPipelineAsset pipeline;
        public Camera view;
        public ReflectionProbe streetReflection;

        public void Apply(UniversalRenderPipelineAsset active, int quality)
        {
            bool mobile = Application.isMobilePlatform;
            bool desktopEffects = !mobile && quality > 0;
            active.renderScale = quality == 0 ? .75f : mobile && quality == 1 ? .85f : 1f;
            active.shadowDistance = quality == 0 ? 25 : mobile ? 42 : 82;
            active.mainLightShadowmapResolution = !mobile && quality > 0 ? 2048 : 1024;
            active.msaaSampleCount = quality == 0 ? 1 : 2;
            if (view)
            {
                var cameraData = view.GetUniversalAdditionalCameraData();
                cameraData.SetRenderer(desktopEffects ? 1 : 0);
                cameraData.renderPostProcessing = quality > 0;
                cameraData.antialiasing = desktopEffects ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
            }
            if (streetReflection) streetReflection.enabled = desktopEffects;
        }
    }
}
