using UnityEngine;

namespace EnglishStrike.WuhanMap
{
    // Runtime assembly and matching filename: this component survives Android builds.
    [DisallowMultipleComponent]
    public sealed class OsmAttribution : MonoBehaviour
    {
        public const string CopyrightUrl = "https://www.openstreetmap.org/copyright";
        public string text = "© OpenStreetMap contributors · ODbL";
        void OnGUI()
        {
            float scale = Mathf.Max(1, Screen.width / 1280f);
            var oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            if (GUI.Button(new Rect(8, Screen.height / scale - 56, Mathf.Min(560, Screen.width / scale - 16), 48),
                text + "\nopenstreetmap.org/copyright")) Application.OpenURL(CopyrightUrl);
            GUI.matrix = oldMatrix;
        }
    }
}
