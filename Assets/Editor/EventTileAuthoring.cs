// Editor tool that creates the shared Event Tile Style asset and links it to the Race event prefabs and Survival settings.

using System;
using System.Collections.Generic;
using Escape4Now.Map;
using UnityEditor;
using UnityEngine;

// Sets up the shared event tile look: creates Assets/Settings/Event Tile Style.asset if needed, links it to the
// 13 Race event prefabs and to the Survival event settings, and gives each Race prefab its starting icon.
// Icons already chosen in a prefab's Inspector are kept. Run with -executeMethod EventTileAuthoring.Apply.
public static class EventTileAuthoring
{
    private const string StylePath = "Assets/Settings/Event Tile Style.asset";
    private const string RaceEvents = "Assets/Prefabs/Event Tiles/Resources/EventTiles";
    private const string SurvivalSettings = "Assets/Settings/Survival/Event Settings.asset";

    // Starting icons only; change them on each event prefab afterwards.
    private static readonly Dictionary<MapEventType, EventTileIcon> StartingIcons = new Dictionary<MapEventType, EventTileIcon>
    {
        { MapEventType.Warp, EventTileIcon.Ring }, { MapEventType.RandomEvent, EventTileIcon.Question },
        { MapEventType.Freeze, EventTileIcon.Snowflake }, { MapEventType.Blackout, EventTileIcon.Moon },
        { MapEventType.LuckyRoll, EventTileIcon.Die }, { MapEventType.BadRoll, EventTileIcon.Die },
        { MapEventType.LocationSwitch, EventTileIcon.Swap }, { MapEventType.ExtraStep, EventTileIcon.MoreMoves },
        { MapEventType.Stumble, EventTileIcon.FewerMoves }, { MapEventType.SecondChance, EventTileIcon.Heart },
        { MapEventType.WrongRoom, EventTileIcon.Door }, { MapEventType.FireDrill, EventTileIcon.Flame },
        { MapEventType.GoodLuckDay, EventTileIcon.Star }
    };

    // Also in the menu: Escape 4 Now > Events > Set Up Event Tile Look.
    [MenuItem("Escape 4 Now/Events/Set Up Event Tile Look")]
    public static void Apply()
    {
        try
        {
            var style = AssetDatabase.LoadAssetAtPath<EventTileStyle>(StylePath);
            if (style == null)
            {
                style = ScriptableObject.CreateInstance<EventTileStyle>();
                AssetDatabase.CreateAsset(style, StylePath);
            }

            int prefabs = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { RaceEvents }))
            {
                // Edit the prefab asset in place, so its root keeps its name and other settings.
                var marker = AssetDatabase.LoadAssetAtPath<EventTileMarker>(AssetDatabase.GUIDToAssetPath(guid));
                if (marker == null) continue;
                var data = new SerializedObject(marker);
                data.FindProperty("style").objectReferenceValue = style;
                var icon = data.FindProperty("icon");
                bool unset = icon.intValue == (int)EventTileIcon.Question && marker.EventType != MapEventType.RandomEvent;
                if (unset && StartingIcons.TryGetValue(marker.EventType, out EventTileIcon starting)) icon.intValue = (int)starting;
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(marker);
                prefabs++;
            }
            if (prefabs != StartingIcons.Count) throw new InvalidOperationException("Expected " + StartingIcons.Count + " Race event prefabs, found " + prefabs);

            var survival = AssetDatabase.LoadAssetAtPath<SurvivalEventSettings>(SurvivalSettings);
            if (survival == null) throw new InvalidOperationException("Missing " + SurvivalSettings);
            survival.tileStyle = style;
            EditorUtility.SetDirty(survival);
            AssetDatabase.SaveAssets();
            Debug.Log("EVENT TILE LOOK SET UP: " + StylePath + " linked to " + prefabs + " Race event prefabs and Survival event settings.");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
