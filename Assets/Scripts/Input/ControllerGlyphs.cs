// Names the button a player has to press, worded for the device they are actually holding:
// A/B/X/Y and LB/RB on an Xbox-style pad, Cross/Circle/Square/Triangle and L1/R1 on a PlayStation pad,
// and the bound key on a keyboard. Hints read the real Input System bindings, so rebinding updates them.

using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace Escape4Now.Input
{
    public enum ControllerFamily { Keyboard, Xbox, PlayStation, Switch }

    public static class ControllerGlyphs
    {
        public static ControllerFamily FamilyOf(Gamepad pad)
        {
            if (pad == null) return ControllerFamily.Keyboard;
            if (pad is UnityEngine.InputSystem.DualShock.DualShockGamepad) return ControllerFamily.PlayStation;
            string layout = pad.layout ?? "";
            if (layout.Contains("DualShock") || layout.Contains("DualSense") || layout.Contains("PlayStation")) return ControllerFamily.PlayStation;
            if (layout.Contains("Switch")) return ControllerFamily.Switch;
            return ControllerFamily.Xbox;
        }

        // The left/right shoulder buttons: LB/RB on Xbox, L1/R1 on PlayStation, L/R on Switch.
        public static string LeftShoulder(Gamepad pad) => ControlName(FamilyOf(pad), "leftShoulder");
        public static string RightShoulder(Gamepad pad) => ControlName(FamilyOf(pad), "rightShoulder");

        // A gamepad control's printed name for this controller family. control is the Input System name,
        // such as "buttonSouth" or "leftShoulder".
        public static string ControlName(ControllerFamily family, string control)
        {
            switch (control)
            {
                case "buttonSouth": return family == ControllerFamily.PlayStation ? "CROSS" : family == ControllerFamily.Switch ? "B" : "A";
                case "buttonEast": return family == ControllerFamily.PlayStation ? "CIRCLE" : family == ControllerFamily.Switch ? "A" : "B";
                case "buttonWest": return family == ControllerFamily.PlayStation ? "SQUARE" : family == ControllerFamily.Switch ? "Y" : "X";
                case "buttonNorth": return family == ControllerFamily.PlayStation ? "TRIANGLE" : family == ControllerFamily.Switch ? "X" : "Y";
                case "leftShoulder": return family == ControllerFamily.PlayStation ? "L1" : family == ControllerFamily.Switch ? "L" : "LB";
                case "rightShoulder": return family == ControllerFamily.PlayStation ? "R1" : family == ControllerFamily.Switch ? "R" : "RB";
                case "leftTrigger": return family == ControllerFamily.PlayStation ? "L2" : family == ControllerFamily.Switch ? "ZL" : "LT";
                case "rightTrigger": return family == ControllerFamily.PlayStation ? "R2" : family == ControllerFamily.Switch ? "ZR" : "RT";
                case "start": case "startButton": return family == ControllerFamily.PlayStation ? "OPTIONS" : family == ControllerFamily.Switch ? "+" : "MENU";
                case "select": case "selectButton": return family == ControllerFamily.PlayStation ? "SHARE" : family == ControllerFamily.Switch ? "-" : "VIEW";
                case "leftStick": return "LEFT STICK";
                case "rightStick": return "RIGHT STICK";
                case "leftStickPress": return family == ControllerFamily.PlayStation ? "L3" : "LS";
                case "rightStickPress": return family == ControllerFamily.PlayStation ? "R3" : "RS";
                case "dpad": return "D-PAD";
                default: return control.ToUpperInvariant();
            }
        }

        // What to press for this action on this player's device. pad null means keyboard and mouse.
        public static string ActionLabel(InputAction action, Gamepad pad)
        {
            var labels = new List<string>();
            ActionLabels(action, pad, labels);
            return labels.Count > 0 ? string.Join(" / ", labels) : "";
        }

        // Every control bound to this action for the device, in binding order (for example "WASD", "ARROWS").
        public static void ActionLabels(InputAction action, Gamepad pad, List<string> labels)
        {
            labels.Clear();
            if (action == null) return;
            if (pad != null) ReadGamepad(action, FamilyOf(pad), labels);
            else ReadKeyboard(action, labels);
            // An action with no binding for this device still says something useful.
            if (labels.Count == 0)
            {
                string fallback = action.GetBindingDisplayString(InputBinding.DisplayStringOptions.DontIncludeInteractions);
                if (!string.IsNullOrEmpty(fallback)) labels.Add(fallback.ToUpperInvariant());
            }
        }

        private static void ReadGamepad(InputAction action, ControllerFamily family, List<string> labels)
        {
            foreach (var binding in action.bindings)
            {
                if (binding.isComposite) continue;
                string path = binding.effectivePath ?? "";
                if (!path.StartsWith("<Gamepad>/")) continue;
                string control = path.Substring("<Gamepad>/".Length);
                int slash = control.IndexOf('/');
                if (slash >= 0) control = control.Substring(0, slash);
                string label = ControlName(family, control);
                if (!labels.Contains(label)) labels.Add(label);
            }
        }

        private static void ReadKeyboard(InputAction action, List<string> labels)
        {
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                if (binding.isPartOfComposite) continue;
                if (binding.isComposite)
                {
                    // WASD-style composites read as one label, such as "WASD" or "ARROWS".
                    var parts = new List<string>();
                    for (int part = i + 1; part < bindings.Count && bindings[part].isPartOfComposite; part++)
                    {
                        string partPath = bindings[part].effectivePath ?? "";
                        if (!partPath.StartsWith("<Keyboard>")) continue;
                        string name = action.GetBindingDisplayString(part, InputBinding.DisplayStringOptions.DontIncludeInteractions).ToUpperInvariant();
                        if (!parts.Contains(name)) parts.Add(name);
                    }
                    if (parts.Count == 0) continue;
                    bool singleKeys = parts.TrueForAll(p => p.Length == 1);
                    string composite = singleKeys ? string.Concat(parts) : parts.Exists(p => p.Contains("ARROW") || p == "UP") ? "ARROWS" : string.Join(" ", parts);
                    if (!labels.Contains(composite)) labels.Add(composite);
                    continue;
                }
                string path = binding.effectivePath ?? "";
                if (!path.StartsWith("<Keyboard>") && !path.StartsWith("<Mouse>")) continue;
                string label = action.GetBindingDisplayString(i, InputBinding.DisplayStringOptions.DontIncludeInteractions).ToUpperInvariant();
                if (!string.IsNullOrEmpty(label) && !labels.Contains(label)) labels.Add(label);
            }
        }
    }
}
