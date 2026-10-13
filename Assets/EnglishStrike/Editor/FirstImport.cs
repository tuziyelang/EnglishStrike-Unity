using System.IO;
using UnityEditor;

namespace EnglishStrike.Editor
{
    [InitializeOnLoad]
    public static class FirstImport
    {
        static FirstImport()
        {
            if (UnityEngine.Application.isBatchMode) return;
            EditorApplication.delayCall += Initialize;
        }
        static void Initialize()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            { EditorApplication.delayCall += Initialize; return; }
            if (!File.Exists(ProjectBuilder.ScenePath)) ProjectBuilder.Generate();
        }
    }
}
