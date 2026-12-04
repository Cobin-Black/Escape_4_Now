// Editor tool: copies the Race and Survival name tag into its own prefab and gives every arena player one,
// so King of the Hill and Hot Potato show names the same way.

using System.Reflection;
using Escape4Now.Arena;
using Escape4Now.UI;
using UnityEditor;
using UnityEngine;

public static class ArenaNameTagAuthoring
{
    private const string MatchInterface = "Assets/Prefabs/Interface/MatchInterface.prefab";
    private const string TagPrefab = "Assets/Prefabs/Interface/Player Name Tag.prefab";
    private const string ArenaPlayer = "Assets/Prefabs/Arena/Arena Player.prefab";

    [MenuItem("Tools/Escape 4 Now/Arena/Add Player Name Tags")]
    public static void Run()
    {
        // Copy the tag Race and Survival show above the current player.
        var source = PrefabUtility.LoadPrefabContents(MatchInterface);
        RectTransform tag;
        try
        {
            var nameUI = source.GetComponentInChildren<ActivePlayerNameUI>(true);
            var panel = (RectTransform)typeof(ActivePlayerNameUI).GetField("panel", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(nameUI);
            var copy = Object.Instantiate(panel.gameObject);
            copy.name = "Player Name Tag";
            copy.SetActive(true);
            tag = PrefabUtility.SaveAsPrefabAsset(copy, TagPrefab).GetComponent<RectTransform>();
            Object.DestroyImmediate(copy);
        }
        finally { PrefabUtility.UnloadPrefabContents(source); }

        // Give the arena player prefab a name tag that uses it.
        var player = PrefabUtility.LoadPrefabContents(ArenaPlayer);
        try
        {
            var nameTag = player.GetComponent<ArenaNameTag>();
            if (nameTag == null) nameTag = player.AddComponent<ArenaNameTag>();
            var data = new SerializedObject(nameTag);
            data.FindProperty("tagPrefab").objectReferenceValue = tag;
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(player, ArenaPlayer);
        }
        finally { PrefabUtility.UnloadPrefabContents(player); }
        AssetDatabase.SaveAssets();
        Debug.Log("ARENA NAME TAGS ADDED");
    }
}
