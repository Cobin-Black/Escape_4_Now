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
    public sealed class RaceCustomRules : CustomMatchRules
    {
        // Limits for the Options page. The map may still fit fewer, since events and items need free tiles and lockers.
        public const int MaxEvents = 20, MaxItems = 10;
        public static readonly int ItemKinds = Enum.GetValues(typeof(RaceItemKind)).Length;
        public static int AllItems => (1 << ItemKinds) - 1;
        private static readonly int[] Choices = (int[])Enum.GetValues(typeof(MapEventType));

        private const string SaveKey = "E4N_Race_Custom";

        public int itemCount = ItemKinds;
        public bool itemDuplicates;
        // One bit per RaceItemKind that may appear.
        public int itemMask = -1;

        public override int MaxTimerSeconds => 1200;
        public override int[] EventChoices => Choices;
        // Without duplicates each allowed event can appear only once.
        public override int EventLimit => eventDuplicates ? MaxEvents : AllowedEventKinds;
        public override string DuplicatesLabel => "Allow duplicates (the same event can appear more than once)";
        public override string EventLabel(int type) => EventName((MapEventType)type);
        public override string EventInfo(int type)
        {
            switch ((MapEventType)type)
            {
                case MapEventType.Warp: return "Teleports you to a safe spot. You keep unused moves.";
                case MapEventType.RandomEvent: return "Moves you forward or back, changes your next roll, freezes you, or teleports you.";
                case MapEventType.Freeze: return "You miss your next turn.";
                case MapEventType.Blackout: return "Lowers everyone's visibility for a few turns.";
                case MapEventType.LuckyRoll: return "Roll twice next turn and keep the higher number.";
                case MapEventType.LocationSwitch: return "Players swap positions.";
                case MapEventType.ExtraStep: return "Gives you 2 extra moves this turn.";
                case MapEventType.SecondChance: return "Blocks the next harmful event that hits only you.";
                case MapEventType.BadRoll: return "Roll twice next turn and keep the lower number.";
                case MapEventType.Stumble: return "Removes up to 2 of your remaining moves.";
                case MapEventType.WrongRoom: return "Teleports you to another room.";
                case MapEventType.FireDrill: return "Moves everyone to separate safe hallway spots.";
                case MapEventType.GoodLuckDay: return "Everyone gets +1 on their next normal roll.";
                default: return "";
            }
        }

        // This computer's saved Custom Race, ignoring any online room.
        public static RaceCustomRules Local => CustomRulesStore<RaceCustomRules>.Local(SaveKey);
        // The rules to play by: the online room's while in a room, otherwise this computer's.
        public static RaceCustomRules Current => CustomRulesStore<RaceCustomRules>.Current(SaveKey);
        // True while a Race match should use the Custom rules instead of the difficulty values.
        // The tutorial has no Race gamemode, so it always keeps its own fixed setup.
        public static bool InPlay => Current.enabled && Race_Gamemode.Current != null;

        // Stores this computer's choice so it is still there next time the game opens.
        public static void SaveLocal() => CustomRulesStore<RaceCustomRules>.Save(SaveKey);
        public static void SetRoom(object owner, RaceCustomRules rules) => CustomRulesStore<RaceCustomRules>.SetRoom(owner, rules, SaveKey);
        public static void ApplyRoom(RaceCustomRules rules) => CustomRulesStore<RaceCustomRules>.ApplyRoom(rules);
        public static void ClearRoom(object owner) => CustomRulesStore<RaceCustomRules>.ClearRoom(owner);

        public RaceCustomRules Copy() => (RaceCustomRules)CopyRules();

        public override void Clamp()
        {
            base.Clamp();
            itemCount = Mathf.Clamp(itemCount, 0, MaxItems);
            itemMask &= AllItems;
        }

        public bool AllowsEvent(MapEventType type) => AllowsEvent((int)type);
        public void SetEvent(MapEventType type, bool on) => SetEvent((int)type, on);
        public bool AllowsItem(RaceItemKind kind) => (itemMask & (1 << (int)kind)) != 0;

        // Ticking an item works like ticking an event: a count showing every ticked item keeps doing so.
        public void SetItem(RaceItemKind kind, bool on)
        {
            bool followed = ItemTarget >= AllowedItemKinds;
            itemMask = on ? itemMask | (1 << (int)kind) : itemMask & ~(1 << (int)kind);
            if (followed) itemCount = Mathf.Max(itemDuplicates ? itemCount : 0, AllowedItemKinds);
        }

        public int AllowedItemKinds => CountBits(itemMask & AllItems);
        public int ItemLimit => itemDuplicates ? MaxItems : AllowedItemKinds;
        // How many items (not counting the key) the match tries to hide, with the same duplicate rule as events.
        public int ItemTarget => AllowedItemKinds == 0 ? 0 : Mathf.Clamp(itemCount, 0, ItemLimit);

        // Which Custom Race item an item prefab is, or -1 for anything else, such as the key.
        public static int KindOf(Item item)
        {
            if (item is DoubleDiceItem) return (int)RaceItemKind.DoubleDice;
            if (item is CustomDiceItem) return (int)RaceItemKind.CustomDice;
            if (item is KeyStealerItem) return (int)RaceItemKind.KeyStealer;
            return -1;
        }

        public static string EventName(MapEventType type) => Spaced(type.ToString());
        public static string ItemName(RaceItemKind kind) => Spaced(kind.ToString());
    }
}
