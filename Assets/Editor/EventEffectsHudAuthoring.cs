// Adds the event effects list to the shared match HUD prefab and hooks it up to the HUD.
// Run with -executeMethod EventEffectsHudAuthoring.Apply, or from the Escape 4 Now menu.

using System;
using Escape4Now.UI;
using UnityEditor;
using UnityEngine;

public static class EventEffectsHudAuthoring
{
    private const string HudPrefab = "Assets/Prefabs/Interface/MatchInterface.prefab";

    // Safe to run again: it reuses the component if it is already there and keeps its text.
    [MenuItem("Escape 4 Now/Events/Add Event Effects To HUD")]
    public static void Apply()
    {
        try
        {
            GameObject root = PrefabUtility.LoadPrefabContents(HudPrefab);
            try
            {
                var monsterHud = root.GetComponentInChildren<MonsterHudUI>(true);
                var matchHud = root.GetComponentInChildren<MatchHudUI>(true);
                if (monsterHud == null || matchHud == null) throw new InvalidOperationException("The HUD prefab is missing MatchHudUI or MonsterHudUI.");
                var effects = monsterHud.GetComponent<EventEffectsHudUI>();
                if (effects == null) effects = monsterHud.gameObject.AddComponent<EventEffectsHudUI>();

                // Use the same HUD panel, context and font as the Survival health section.
                var from = new SerializedObject(monsterHud);
                var to = new SerializedObject(effects);
                foreach (string name in new[] { "context", "hud", "styleSource" })
                    to.FindProperty(name).objectReferenceValue = from.FindProperty(name).objectReferenceValue;
                to.ApplyModifiedPropertiesWithoutUndo();

                var match = new SerializedObject(matchHud);
                match.FindProperty("effects").objectReferenceValue = effects;
                match.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, HudPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            Debug.Log("EVENT EFFECTS HUD ADDED: " + HudPrefab);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
