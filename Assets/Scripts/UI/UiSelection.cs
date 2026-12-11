// Keeps a controller's selection inside an open menu, so gamepads and keys always have something to move from.
// Without a selection Unity UI ignores the D-pad and stick, which made pause menus and tasks feel stuck.

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Escape4Now.UI
{
    public static class UiSelection
    {
        // True when the current selection is a usable control inside this panel.
        public static bool HasUsableSelectionIn(GameObject panel)
        {
            var system = EventSystem.current;
            if (system == null || panel == null) return false;
            var selected = system.currentSelectedGameObject;
            if (selected == null || !selected.activeInHierarchy || !selected.transform.IsChildOf(panel.transform)) return false;
            var selectable = selected.GetComponent<Selectable>();
            return selectable == null || selectable.IsInteractable();
        }

        // Select the preferred control, or the first usable one in the panel, when nothing usable is selected there.
        public static void EnsureInside(GameObject panel, Selectable preferred = null)
        {
            if (panel == null || !panel.activeInHierarchy || EventSystem.current == null || HasUsableSelectionIn(panel)) return;
            var target = Usable(preferred) ? preferred : FirstUsable(panel, null);
            if (target != null) target.Select();
        }

        // The usable control closest to the given screen point, or the first one when there is no point.
        public static Selectable FirstUsable(GameObject panel, Vector3? near)
        {
            Selectable best = null;
            float bestDistance = float.MaxValue;
            foreach (var selectable in panel.GetComponentsInChildren<Selectable>())
            {
                if (!Usable(selectable) || selectable.navigation.mode == Navigation.Mode.None) continue;
                if (!near.HasValue) return selectable;
                float distance = (selectable.transform.position - near.Value).sqrMagnitude;
                if (distance < bestDistance) { bestDistance = distance; best = selectable; }
            }
            return best;
        }

        public static bool Usable(Selectable selectable)
            => selectable != null && selectable.isActiveAndEnabled && selectable.IsInteractable() && selectable.gameObject.activeInHierarchy;
    }
}
