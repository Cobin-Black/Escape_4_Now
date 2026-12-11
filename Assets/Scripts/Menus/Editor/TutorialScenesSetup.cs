using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Escape4Now.Menus.EditorTools
{
    // Keeps the mode tutorials in Build Settings, right after the Race tutorial, so the main menu's
    // TUTORIAL button can open them. Runs once whenever scripts reload; it only adds scenes that are missing.
    [InitializeOnLoad]
    public static class TutorialScenesSetup
    {
        private static readonly string[] TutorialScenes =
        {
            "Assets/Scenes/Survival_Tutorial.unity",
            "Assets/Scenes/Monster_Tutorial.unity",
            "Assets/Scenes/King_of_the_Hill_Tutorial.unity",
            "Assets/Scenes/Hot_Potato_Tutorial.unity"
        };

        static TutorialScenesSetup()
        {
            EditorApplication.delayCall += AddTutorialScenes;
        }

        [MenuItem("Escape 4 Now/Add Tutorial Scenes To Build Settings")]
        public static void AddTutorialScenes()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            var missing = TutorialScenes.Where(path => File.Exists(path) && scenes.All(s => s.path != path)).ToList();
            if (missing.Count == 0) return;
            int insertAt = scenes.FindIndex(s => s.path == "Assets/Scenes/Tutorial.unity") + 1;
            if (insertAt <= 0) insertAt = scenes.Count;
            scenes.InsertRange(insertAt, missing.Select(path => new EditorBuildSettingsScene(path, true)));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("Escape 4 Now: added " + string.Join(", ", missing.Select(Path.GetFileNameWithoutExtension)) + " to Build Settings.");
        }
    }
}
