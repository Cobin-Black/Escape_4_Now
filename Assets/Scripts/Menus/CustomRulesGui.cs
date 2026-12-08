using Escape4Now.GameModes;
using UnityEngine;
using static Escape4Now.Menus.ArcadeLobbyScreen;
using static Escape4Now.Menus.ArcadeMenuKit;

namespace Escape4Now.Menus
{
    // The controls on the local Custom pages, drawn with IMGUI. The Race and Survival lobby and the
    // King of the Hill and Hot Potato Options page share them, so every Custom page looks and works the same.
    // accent is the highlight colour of the screen drawing them.
    public static class CustomRulesGui
    {
        // The events box: how many, whether they can repeat, and which ones. Returns true when anything changed.
        public static bool EventPicker(Rect events, CustomMatchRules rules, Color accent)
        {
            bool changed = false;
            Block(events, BoxNavy, EdgeBlue, 3f, Color.clear, 0f);
            Label(new Rect(events.x + 18f, events.y + 12f, 260f, 22f), "EVENTS", Text(Bungee, 16, TextAnchor.MiddleLeft), PaleBlue);
            int step = Stepper(new Rect(events.xMax - 18f - 220f, events.y + 6f, 220f, 36f), rules.EventTarget.ToString(),
                rules.EventTarget > 0, rules.EventTarget < rules.EventLimit, accent);
            if (step != 0) { rules.StepEvents(step); changed = true; }
            Rect repeatRow = new Rect(events.x + 18f, events.y + 52f, events.width - 36f, 20f);
            if (rules.HasRepeatChoice)
            {
                bool dup = CheckRow(repeatRow, rules.DuplicatesLabel, rules.eventDuplicates, accent);
                if (dup != rules.eventDuplicates) { rules.eventDuplicates = dup; changed = true; }
            }
            // Modes without the choice say how their events repeat in the same spot.
            else Label(repeatRow, rules.DuplicatesLabel, Text(MonoFont, 13, TextAnchor.MiddleLeft), Soft);
            // Race events appear on the map's tiles; the other modes' events happen during the match.
            bool race = rules is RaceCustomRules;
            Label(new Rect(events.x + 18f, events.y + 84f, 300f, 20f), race ? "WHICH EVENTS CAN APPEAR" : "WHICH EVENTS CAN HAPPEN", Text(MonoBoldFont, 12, TextAnchor.MiddleLeft), SoftBlue);
            int mask = AllOrNone(new Rect(events.xMax - 18f - 150f, events.y + 80f, 150f, 26f), rules.eventMask, rules.ChoiceMask, accent);
            if (mask != rules.eventMask) { rules.SetAllEvents(mask != 0); changed = true; }
            int[] choices = rules.EventChoices;
            // Survival offers more events, so its rows sit a little closer together.
            float rowHeight = choices.Length > 15 ? 23f : 26f;
            float colWidth = (events.width - 36f) / 3f;
            int pointed = -1;
            for (int i = 0; i < choices.Length; i++)
            {
                int type = choices[i];
                Rect cell = new Rect(events.x + 18f + (i % 3) * colWidth, events.y + 116f + (i / 3) * rowHeight, colWidth - 10f, 22f);
                // The row toggles the event; the i beside it only explains it, so clicking it changes nothing.
                Rect row = new Rect(cell.x, cell.y, cell.width - 24f, cell.height);
                Rect info = new Rect(row.xMax + 4f, cell.center.y - 9f, 18f, 18f);
                if (InfoIcon(info, accent) || Hover(row)) pointed = type;
                bool on = CheckRow(row, rules.EventLabel(type), rules.AllowsEvent(type), accent);
                if (on != rules.AllowsEvent(type)) { rules.SetEvent(type, on); changed = true; }
            }
            // The line under the list explains the event being pointed at, otherwise how events are placed.
            Rect noteRect = new Rect(events.x + 18f, events.yMax - 40f, events.width - 36f, 34f);
            if (pointed >= 0)
                Label(noteRect, rules.EventLabel(pointed).ToUpperInvariant() + ": " + rules.EventInfo(pointed), Text(MonoBoldFont, 12, TextAnchor.MiddleLeft, true), accent);
            else
            {
                string note = rules.AllowedEventKinds == 0 ? "No events are picked, so the match has none."
                    : race ? "Events need free, safe tiles, so a crowded map may fit fewer. Point at an i to see what an event does."
                    : "Events are picked at random from the ticked ones. Point at an i to see what an event does.";
                Label(noteRect, note, Text(MonoFont, 12, TextAnchor.MiddleLeft, true), OffText);
            }
            return changed;
        }

        // A [-] value [+] control. Returns -1 or +1 when a button is clicked, otherwise 0.
        public static int Stepper(Rect r, string value, bool canDown, bool canUp, Color accent)
        {
            float size = r.height;
            Rect down = new Rect(r.x, r.y, size, size);
            Rect up = new Rect(r.xMax - size, r.y, size, size);
            Rect middle = new Rect(down.xMax + 6f, r.y, up.x - down.xMax - 12f, size);
            Block(middle, DeepNavy, EdgeBlue, 2f, Color.clear, 0f);
            Label(middle, value, Text(Bungee, Mathf.RoundToInt(size * 0.5f), TextAnchor.MiddleCenter), Color.white);
            int result = 0;
            if (StepButton(down, "-", canDown, accent)) result = -1;
            if (StepButton(up, "+", canUp, accent)) result = 1;
            return result;
        }

        // One stepper button. A button that can't be used is dimmed and ignores clicks.
        private static bool StepButton(Rect r, string text, bool usable, Color accent)
        {
            bool hover = usable && Hover(r);
            Block(r, usable ? (hover ? accent : PanelNavy) : CardNavy, usable ? Color.white : EdgeBlue, 2f, Color.clear, 0f);
            Label(r, text, Text(Bungee, Mathf.RoundToInt(r.height * 0.55f), TextAnchor.MiddleCenter), usable ? (hover ? Ink : Color.white) : OffText);
            return Hit(r) && usable;
        }

        // ALL and NONE buttons for a list of on/off choices. Returns the new mask.
        private static int AllOrNone(Rect r, int mask, int all, Color accent)
        {
            float w = (r.width - 8f) * 0.5f;
            Rect allRect = new Rect(r.x, r.y, w, r.height);
            Rect noneRect = new Rect(r.x + w + 8f, r.y, w, r.height);
            foreach (var (button, text) in new[] { (allRect, "ALL"), (noneRect, "NONE") })
            {
                bool hover = Hover(button);
                Block(button, hover ? accent : DeepNavy, hover ? Ink : EdgeBlue, 2f, Color.clear, 0f);
                Label(button, text, Text(MonoBoldFont, 12, TextAnchor.MiddleCenter), hover ? Ink : Color.white);
            }
            if (Hit(allRect)) return all;
            if (Hit(noneRect)) return 0;
            return mask;
        }

        // A small "i" badge. Returns true while the mouse is over it, and swallows clicks so they don't toggle the row.
        private static bool InfoIcon(Rect r, Color accent)
        {
            bool hover = Hover(r);
            Block(r, hover ? accent : DeepNavy, hover ? Ink : SoftBlue, 2f, Color.clear, 0f);
            Label(r, "i", Text(MonoBoldFont, 12, TextAnchor.MiddleCenter), hover ? Ink : SoftBlue);
            Hit(r);
            return hover;
        }

        // An on/off row that looks like the Display options. Returns the value after this frame's click.
        public static bool CheckRow(Rect row, string label, bool on, Color accent)
        {
            bool hover = Hover(row);
            Rect box = new Rect(row.x, row.center.y - 8f, 16f, 16f);
            Block(box, on ? accent : DeepNavy, hover ? Color.white : on ? accent : EdgeBlue, 2f, Color.clear, 0f);
            Label(new Rect(row.x + 26f, row.y, row.width - 26f, row.height), label, Text(MonoFont, 13, TextAnchor.MiddleLeft), on ? Color.white : OffText);
            return Hit(row) ? !on : on;
        }

        // Two or more side-by-side choices, such as POINTS and TIME. Returns the picked index.
        public static int Choice(Rect r, string[] names, int selected, Color accent)
        {
            float gap = 8f;
            float w = (r.width - gap * (names.Length - 1)) / names.Length;
            int picked = selected;
            for (int n = 0; n < names.Length; n++)
            {
                Rect b = new Rect(r.x + n * (w + gap), r.y, w, r.height);
                bool on = n == selected;
                bool hover = !on && Hover(b);
                Block(b, on ? accent : hover ? PanelNavy : DeepNavy, on ? Ink : hover ? Color.white : EdgeBlue, 2f, Color.clear, 0f);
                Label(b, names[n], Text(Bungee, 15, TextAnchor.MiddleCenter), on ? Ink : Color.white);
                if (Hit(b)) picked = n;
            }
            return picked;
        }
    }
}
