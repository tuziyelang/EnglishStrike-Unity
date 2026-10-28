using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Tests
{
    public sealed class WuhanPhotoPbrImportTests
    {
        const string Folder = "Assets/EnglishStrike/ArtSource/WuhanRoofPBR/";

        [TestCase("glaze")]
        [TestCase("timber")]
        [TestCase("lacquer")]
        public void ThreeChannelReviewedTexturesAreImportedAndTyped(string variant)
        {
            string albedoPath = Folder + variant + "_BaseColor.png";
            string normalPath = Folder + variant + "_Normal.png";
            string maskPath = Folder + variant + "_MetallicSmoothness.png";

            Assert.That(AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath), Is.Not.Null);

            var albedoImporter = AssetImporter.GetAtPath(albedoPath) as TextureImporter;
            var normalImporter = AssetImporter.GetAtPath(normalPath) as TextureImporter;
            var maskImporter = AssetImporter.GetAtPath(maskPath) as TextureImporter;
            Assert.That(albedoImporter, Is.Not.Null);
            Assert.That(normalImporter, Is.Not.Null);
            Assert.That(maskImporter, Is.Not.Null);
            Assert.That(albedoImporter.sRGBTexture, Is.True);
            Assert.That(normalImporter.textureType, Is.EqualTo(TextureImporterType.NormalMap));
            Assert.That(maskImporter.sRGBTexture, Is.False);
            Assert.That(albedoImporter.mipmapEnabled && normalImporter.mipmapEnabled && maskImporter.mipmapEnabled,
                Is.True, "Photographic maps need mipmaps on Android.");
        }

        [Test]
        public void PhotoPbrBindingsUseExistingReviewedMapsWithoutEditingSourceAssets()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader) { name = "TemporaryPhotoPbrTest" };
            try
            {
                Assert.That(EnglishStrike.Editor.WuhanStreetVisualPass.ApplyRoofPhotoPbr(material, "glaze"), Is.True);
                Assert.That(material.GetTexture("_BaseMap"),
                    Is.SameAs(AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "glaze_BaseColor.png")));
                Assert.That(material.GetTexture("_BumpMap"),
                    Is.SameAs(AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "glaze_Normal.png")));
                Assert.That(material.GetTexture("_MetallicGlossMap"),
                    Is.SameAs(AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "glaze_MetallicSmoothness.png")));
                Assert.That(material.IsKeywordEnabled("_METALLICSPECGLOSSMAP"), Is.True,
                    "URP Lit must compile the metallic/smoothness texture shader variant.");
                Assert.That(material.IsKeywordEnabled("_NORMALMAP"), Is.True);
            }
            finally { Object.DestroyImmediate(material); }
        }
    }
}
