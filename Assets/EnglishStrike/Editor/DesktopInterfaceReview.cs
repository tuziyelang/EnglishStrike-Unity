using UnityEditor;

namespace EnglishStrike.Editor
{
    public static class DesktopInterfaceReview
    {
        [MenuItem("English Strike/Windows Local/Build Desktop Interface Review")]
        public static void Build()
        {
            LocalWindowsWorkflow.BuildWindows(
                "Assets/EnglishStrike/Generated/WindowsFabRifleReview.unity",
                "Builds/WindowsInterfaceReview", "English Strike Interface Review",
                "\nFPS Guns 4K - Rifle 1 by Heart State Games, licensed under the Fab Standard License.\n" +
                "https://www.fab.com/listings/a7e70f32-2091-416c-8da9-1546b4dff1bb\nhttps://www.fab.com/eula\n" +
                "Poly Haven CC0 street assets: https://polyhaven.com/\n",
                BuildOptions.None);
        }
    }
}
