using System;
using UnityEngine;

namespace Escape4Now.GameModes
{
    // What every Custom match has in common: the match timer and which events can appear and how many.
    // Each mode adds its own choices on top (items for Race, extra tasks for Survival), and its own saved copy.
    // Events are stored as one bit per event type, using the event enum's number for that bit.
    [Serializable]
    public abstract class CustomMatchRules
    {
        public const int MinTimerSeconds = 60, TimerStep = 30;

        // Off means the normal Easy, Normal or Hard rules are used.
        public bool enabled;
        public int timerSeconds = 300;
        // Large to start with, so a new Custom match shows every ticked event.
        public int eventCount = 32;
        public bool eventDuplicates;
        // One bit per event type that may appear.
        public int eventMask = -1;

        // The longest match the Options page allows.
        public abstract int MaxTimerSeconds { get; }
        // The events this mode offers, as their enum numbers, in the order the Options page lists them.
        public abstract int[] EventChoices { get; }
        // The highest the event count can go with the current choices.
        public abstract int EventLimit { get; }
        // Whether players choose if events repeat. Only Race does: there it means the same event tile on the
        // map more than once. The other modes' events happen during the match, so they always repeat as usual.
        public virtual bool HasRepeatChoice => true;
        // Wording for the duplicates checkbox, or for modes without the choice, how their events repeat.
        public abstract string DuplicatesLabel { get; }
        public abstract string EventLabel(int type);
        // One line on what the event does, shown when a player points at it on the Custom page.
        public abstract string EventInfo(int type);

        // Every offered event turned on.
        public int ChoiceMask
        {
            get
            {
                int mask = 0;
                foreach (int type in EventChoices) mask |= 1 << type;
                return mask;
            }
        }

        public bool AllowsEvent(int type) => (eventMask & (1 << type)) != 0;
        public int AllowedEventKinds => CountBits(eventMask & ChoiceMask);
        // How many events the match uses: the count, but never more than the limit allows.
        public int EventTarget => AllowedEventKinds == 0 ? 0 : Mathf.Clamp(eventCount, 0, EventLimit);

        // Ticking an event on or off. When the count was showing every ticked event, it keeps doing so,
        // so ticking them all shows them all. A count the players lowered on purpose stays where they put it.
        public void SetEvent(int type, bool on)
        {
            bool followed = EventTarget >= AllowedEventKinds;
            eventMask = on ? eventMask | (1 << type) : eventMask & ~(1 << type);
            if (followed) eventCount = Mathf.Max(HasRepeatChoice && eventDuplicates ? eventCount : 0, AllowedEventKinds);
        }

        // The ALL and NONE buttons. ALL also raises the count so every event can appear at least once.
        public void SetAllEvents(bool on)
        {
            eventMask = on ? ChoiceMask : 0;
            if (on) eventCount = Mathf.Max(eventCount, AllowedEventKinds);
        }

        // The event count's - and + buttons.
        public void StepEvents(int step) => eventCount = Mathf.Clamp(EventTarget + step, 0, EventLimit);

        // Keeps saved or received values inside the limits the Options page allows.
        public virtual void Clamp()
        {
            timerSeconds = Mathf.Clamp(Mathf.RoundToInt(timerSeconds / (float)TimerStep) * TimerStep, MinTimerSeconds, MaxTimerSeconds);
            eventCount = Mathf.Clamp(eventCount, 0, 32);
            eventMask &= ChoiceMask;
        }

        // A separate copy, so changing a room's rules never changes the saved ones by accident.
        public CustomMatchRules CopyRules() => (CustomMatchRules)MemberwiseClone();

        // True when both hold the same choices, so an unchanged room is not sent again.
        public bool SameAs(CustomMatchRules other)
            => other != null && other.GetType() == GetType() && JsonUtility.ToJson(this) == JsonUtility.ToJson(other);

        // Readable names for the Options page, such as "Lucky Roll" for LuckyRoll.
        protected static string Spaced(string name)
        {
            var text = new System.Text.StringBuilder(name.Length + 4);
            for (int i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i])) text.Append(' ');
                text.Append(name[i]);
            }
            return text.ToString();
        }

        protected static int CountBits(int value)
        {
            int count = 0;
            for (; value != 0; value &= value - 1) count++;
            return count;
        }
    }

    // Keeps one mode's Custom rules: this computer's saved copy and, while in an online room, the room's copy.
    // It works like ModeOptions' room difficulty, so leaving the room goes back to the saved choice.
    internal static class CustomRulesStore<T> where T : CustomMatchRules, new()
    {
        private static T local, room;
        private static object roomOwner;

        public static T Local(string saveKey)
        {
            if (local != null) return local;
            local = new T();
            if (PlayerPrefs.HasKey(saveKey))
            {
                try { JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(saveKey), local); }
                catch (ArgumentException) { local = new T(); }
            }
            local.Clamp();
            return local;
        }

        public static T Current(string saveKey) => roomOwner != null && room != null ? room : Local(saveKey);

        public static void Save(string saveKey)
        {
            T rules = Local(saveKey);
            rules.Clamp();
            PlayerPrefs.SetString(saveKey, JsonUtility.ToJson(rules));
            PlayerPrefs.Save();
        }

        // Use the room's rules for now without overwriting this computer's saved choice.
        public static void SetRoom(object owner, T rules, string saveKey)
        {
            roomOwner = owner;
            room = (T)(rules ?? Local(saveKey)).CopyRules();
            room.Clamp();
        }

        // A match update carries the host's rules, used only while in a room.
        public static void ApplyRoom(T rules)
        {
            if (roomOwner == null || rules == null) return;
            room = (T)rules.CopyRules();
            room.Clamp();
        }

        public static void ClearRoom(object owner)
        {
            if (!ReferenceEquals(roomOwner, owner)) return;
            roomOwner = null;
            room = null;
        }
    }
}
