// Finds where this computer's map pointer is, using the project's Map Pointer action (Gameplay Input Bindings).
// It is read once per frame for all event tiles and ignored while the pointer is over menus.

using Escape4Now.Multiplayer;
using Escape4Now.UI;
using UnityEngine;

namespace Escape4Now.Map
{
    // Used by every EventTilePad; the pointer is only read once a frame however many tiles there are.
    public static class EventTilePointer
    {
        private static int checkedFrame = -1;
        private static bool hasPoint;
        private static Vector3 world;

        // True when the pointer is inside this tile's diamond.
        public static bool IsOver(Vector3 tileCenter, Vector2 tileSize)
        {
            if (!TryGetWorldPoint(out Vector3 point)) return false;
            return Mathf.Abs(point.x - tileCenter.x) / (tileSize.x * .5f) + Mathf.Abs(point.y - tileCenter.y) / (tileSize.y * .5f) <= 1f;
        }

        // The pointer's position on the map this frame, if it is on screen and not over a menu.
        private static bool TryGetWorldPoint(out Vector3 point)
        {
            if (checkedFrame != Time.frameCount)
            {
                checkedFrame = Time.frameCount;
                hasPoint = false;
                var pointer = LocalMultiplayerSession.InputBindings?.Point;
                Camera camera = Camera.main;
                if (pointer != null && camera != null)
                {
                    Vector2 screen = pointer.ReadValue<Vector2>();
                    bool onScreen = screen.x > 0 && screen.y > 0 && screen.x < Screen.width && screen.y < Screen.height;
                    if (onScreen && !UiPointer.IsOverUI(screen))
                    {
                        world = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, Mathf.Abs(camera.transform.position.z)));
                        hasPoint = true;
                    }
                }
            }
            point = world;
            return hasPoint;
        }
    }
}
