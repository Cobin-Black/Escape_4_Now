using System;
using Escape4Now.Items;
using Escape4Now.Map;
using UnityEngine;

namespace Escape4Now.GameModes
{
    // The ordinary items a Custom Race can include. The key is not here: every Race has exactly one key.
    // Keep this order stable, because each item's on/off choice is saved and sent online as one bit.
    public enum RaceItemKind { DoubleDice, CustomDice, KeyStealer }

    // A Race match the players set up themselves on the Options page: the match time, which events and
    // items can appear, how many of each, and whether the same one may appear more than once.
    // The choice is saved on this computer. Online, the room uses the host's rules, the same way difficulty works.
    [Serializable]
    public sealed class RaceCustomRules
    {
        // Limits for the Options page. The map may still fit fewer, since events and items need free tiles and lockers.
        public const int MinTimerSeconds = 60, MaxTimerSeconds = 1200, TimerStep = 30;
        public const int MaxEvents = 20, MaxItems = 10;
        public static readonly int EventKinds = Enum.GetValues(typeof(MapEventType)).Length;
        public static readonly int ItemKinds = Enum.GetValues(typeof(RaceItemKind)).Length;
        public static int AllEvents => (1 << EventKinds) - 1;
        public static int AllItems => (1 << ItemKinds) - 1;

        private const string SaveKey = "E4N_Race_Custom";

        // Off means the normal Easy, Normal or Hard rules are used.
        public bool enabled;
        public int timerSeconds = 300;
        // Starts with every event once, so the count matches the ticked boxes.
        public int eventCount = EventKinds;
        public bool eventDuplicates;
        // One bit per MapEventType that may appear.
        public int eventMask = -1;
        public int itemCount = ItemKinds;
        public bool itemDuplicates;
        // One bit per RaceItemKind that may appear.
        public int itemMask = -1;

        private static RaceCustomRules local;
        private static RaceCustomRules room;
        private static object roomOwner;

        // This computer's saved Custom Race, ignoring any online room.
        public static RaceCustomRules Local
        {
            get
            {
                if (local != null) return local;
                local = new RaceCustomRules();
                if (PlayerPrefs.HasKey(SaveKey))
                {
                    try { JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(SaveKey), local); }
                    catch (ArgumentException) { local = new RaceCustomRules(); }
                }
                local.Clamp();
                return local;
            }
        }

        // The rules to play by: the online room's while in a room, otherwise this computer's.
        public static RaceCustomRules Current => roomOwner != null && room != null ? room : Local;

        // True while a Race match should use the Custom rules instead of the difficulty values.
        // The tutorial has no Race gamemode, so it always keeps its own fixed setup.
        public static bool InPlay => Current.enabled && Race_Gamemode.Current != null;

        // Stores this computer's choice so it is still there next time the game opens.
        public static void SaveLocal()
        {
            Local.Clamp();
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Local));
            PlayerPrefs.Save();
        }

        // Use the room's rules for now without overwriting this computer's saved choice.
        public static void SetRoom(object owner, RaceCustomRules rules)
        {
            roomOwner = owner;
            room = rules != null ? rules.Copy() : Local.Copy();
            room.Clamp();
        }

        // Like ModeOptions.ApplyRoomDifficulty: a match update carries the host's rules, used only while in a room.
        public static void ApplyRoom(RaceCustomRules rules)
        {
            if (roomOwner == null || rules == null) return;
            room = rules.Copy();
            room.Clamp();
        }

        // Leaving the room goes back to this computer's own Custom Race.
        public static void ClearRoom(object owner)
        {
            if (!ReferenceEquals(roomOwner, owner)) return;
            roomOwner = null;
            room = null;
        }

        // A separate copy, so changing a room's rules never changes the saved ones by accident.
        public RaceCustomRules Copy() => (RaceCustomRules)MemberwiseClone();

        // True when both hold the same choices, so an unchanged room is not sent again.
        public bool SameAs(RaceCustomRules other) => other != null && JsonUtility.ToJson(this) == JsonUtility.ToJson(other);

        // Keeps saved or received values inside the limits the Options page allows.
        public void Clamp()
        {
            timerSeconds = Mathf.Clamp(Mathf.RoundToInt(timerSeconds / (float)TimerStep) * TimerStep, MinTimerSeconds, MaxTimerSeconds);
            eventCount = Mathf.Clamp(eventCount, 0, MaxEvents);
            itemCount = Mathf.Clamp(itemCount, 0, MaxItems);
            eventMask &= AllEvents;
            itemMask &= AllItems;
        }

        public bool AllowsEvent(MapEventType type) => (eventMask & (1 << (int)type)) != 0;
        public bool AllowsItem(RaceItemKind kind) => (itemMask & (1 << (int)kind)) != 0;
        // Ticking an event on or off. When the count was showing every ticked event, it keeps doing so,
        // so ticking all 13 shows 13. A count the players lowered on purpose stays where they put it.
        public void SetEvent(MapEventType type, bool on)
        {
            bool followed = EventTarget >= AllowedEventKinds;
            eventMask = on ? eventMask | (1 << (int)type) : eventMask & ~(1 << (int)type);
            if (followed) eventCount = Mathf.Max(eventDuplicates ? eventCount : 0, AllowedEventKinds);
        }

        // The same for items.
        public void SetItem(RaceItemKind kind, bool on)
        {
            bool followed = ItemTarget >= AllowedItemKinds;
            itemMask = on ? itemMask | (1 << (int)kind) : itemMask & ~(1 << (int)kind);
            if (followed) itemCount = Mathf.Max(itemDuplicates ? itemCount : 0, AllowedItemKinds);
        }

        // The ALL and NONE buttons. ALL also raises the count so every event can appear at least once.
        public void SetAllEvents(bool on)
        {
            eventMask = on ? AllEvents : 0;
            if (on) eventCount = Mathf.Max(eventCount, AllowedEventKinds);
        }

        public int AllowedEventKinds => CountBits(eventMask & AllEvents);
        public int AllowedItemKinds => CountBits(itemMask & AllItems);

        // How many events the match tries to place. Without duplicates each allowed event can appear only once.
        public int EventTarget => AllowedEventKinds == 0 ? 0 : eventDuplicates ? eventCount : Mathf.Min(eventCount, AllowedEventKinds);
        // How many items (not counting the key) the match tries to hide, with the same duplicate rule.
        public int ItemTarget => AllowedItemKinds == 0 ? 0 : itemDuplicates ? itemCount : Mathf.Min(itemCount, AllowedItemKinds);

        // Which Custom Race item an item prefab is, or -1 for anything else, such as the key.
        public static int KindOf(Item item)
        {
            if (item is DoubleDiceItem) return (int)RaceItemKind.DoubleDice;
            if (item is CustomDiceItem) return (int)RaceItemKind.CustomDice;
            if (item is KeyStealerItem) return (int)RaceItemKind.KeyStealer;
            return -1;
        }

        // Readable names for the Options page, such as "Lucky Roll" for LuckyRoll.
        public static string EventName(MapEventType type) => Spaced(type.ToString());
        public static string ItemName(RaceItemKind kind) => Spaced(kind.ToString());

        private static string Spaced(string name)
        {
            var text = new System.Text.StringBuilder(name.Length + 4);
            for (int i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i])) text.Append(' ');
                text.Append(name[i]);
            }
            return text.ToString();
        }

        private static int CountBits(int value)
        {
            int count = 0;
            for (; value != 0; value &= value - 1) count++;
            return count;
        }
    }
}
