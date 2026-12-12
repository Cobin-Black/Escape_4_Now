// Music and Sound effects volume rows for the pause menus, so volume can be changed without leaving a match.

using Escape4Now.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace Escape4Now.UI
{
    //Built in code when a pause menu first opens, so no scene or prefab needed changing.
    //Each row is "NAME   -  5 / 8  +". The buttons copy the look of one of the menu's own buttons,
    //and a controller moves between them like any other pause menu button.
    //Changes are saved straight away and match the Settings page on the main menu.
    public sealed class PauseVolumeControls : MonoBehaviour
    {
        //Sizes of each row and its parts.
        private const float RowHeight = 34f;
        private const float RowGap = 6f;
        private const float StepButtonWidth = 40f;
        private const float ValueWidth = 64f;

        //The height both rows need together.
        public const float Height = RowHeight * 2f + RowGap;

        //The "5 / 8" numbers next to each row.
        private Text musicValue, sfxValue;

        //Adds the rows to a pause menu that stacks its children with a layout group, just before the child
        //at siblingIndex. styleFrom is a button whose look, font and text color they copy. width is used
        //when the layout does not stretch its children to the menu's width.
        public static PauseVolumeControls Create(RectTransform parent, Button styleFrom, int siblingIndex, float width = 0f)
        {
            var root = new GameObject("Volume", typeof(RectTransform));
            var rect = (RectTransform)root.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, Height);
            var layout = root.AddComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = Height;
            if (width > 0f) layout.preferredWidth = width;
            if (siblingIndex >= 0) rect.SetSiblingIndex(siblingIndex);

            var controls = root.AddComponent<PauseVolumeControls>();
            controls.musicValue = controls.Row(rect, 0, "MUSIC", GameVolume.MusicKey, GameVolume.DefaultMusic, styleFrom);
            controls.sfxValue = controls.Row(rect, 1, "SOUND EFFECTS", GameVolume.SfxKey, GameVolume.DefaultSfx, styleFrom);
            controls.Refresh();
            return controls;
        }

        //One row: name on the left, then - value +, all sized to the row's width.
        private Text Row(RectTransform parent, int index, string name, string key, int fallback, Button styleFrom)
        {
            var row = Child(parent, name + " Row");
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(.5f, 1f);
            row.offsetMin = new Vector2(0f, -RowHeight - index * (RowHeight + RowGap));
            row.offsetMax = new Vector2(0f, -index * (RowHeight + RowGap));

            Text template = styleFrom != null ? styleFrom.GetComponentInChildren<Text>(true) : null;
            var label = NewText(row, "Name", name, template, TextAnchor.MiddleLeft);
            //Narrow menus shrink a long name like SOUND EFFECTS instead of letting it run under the buttons.
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = label.fontSize;
            Place(label.rectTransform, 0f, -(StepButtonWidth * 2f + ValueWidth));

            Step(row, "-", -(StepButtonWidth * 2f + ValueWidth), key, fallback, -1, styleFrom, template);
            var value = NewText(row, "Value", "", template, TextAnchor.MiddleCenter);
            Place(value.rectTransform, -(StepButtonWidth + ValueWidth), -StepButtonWidth);
            Step(row, "+", -StepButtonWidth, key, fallback, 1, styleFrom, template);
            return value;
        }

        //A - or + button that moves its setting one step and saves it.
        private void Step(RectTransform row, string caption, float left, string key, int fallback, int change, Button styleFrom, Text template)
        {
            var rect = Child(row, caption == "-" ? "Lower" : "Raise");
            Place(rect, left, left + StepButtonWidth);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            if (styleFrom != null && styleFrom.targetGraphic is Image look)
            {
                image.sprite = look.sprite;
                image.type = look.type;
                image.color = look.color;
                button.colors = styleFrom.colors;
                button.transition = styleFrom.transition;
                button.spriteState = styleFrom.spriteState;
            }
            button.targetGraphic = image;
            var text = NewText(rect, "Label", caption, template, TextAnchor.MiddleCenter);
            Place(text.rectTransform, 0f, 0f);
            button.onClick.AddListener(() =>
            {
                int value = Mathf.Clamp(PlayerPrefs.GetInt(key, fallback) + change, 0, GameVolume.Steps);
                PlayerPrefs.SetInt(key, value);
                PlayerPrefs.Save();
                //Sound effects apply here; the music player picks up its new setting by itself.
                if (key == GameVolume.SfxKey) GameVolume.ApplySoundEffects(value);
                Refresh();
            });
        }

        //Keeps the numbers right if the setting changes elsewhere while the menu is open.
        private void OnEnable() => Refresh();

        //Shows the saved Music and Sound effects levels.
        private void Refresh()
        {
            if (musicValue != null) musicValue.text = PlayerPrefs.GetInt(GameVolume.MusicKey, GameVolume.DefaultMusic) + " / " + GameVolume.Steps;
            if (sfxValue != null) sfxValue.text = PlayerPrefs.GetInt(GameVolume.SfxKey, GameVolume.DefaultSfx) + " / " + GameVolume.Steps;
        }

        //Makes an empty UI object under parent.
        private static RectTransform Child(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        //Stretches a child to the row's full height, between left and right measured from the row's
        //left edge (left) and right edge (a negative right, or 0 for the right edge itself).
        private static void Place(RectTransform rect, float left, float right)
        {
            bool fromRight = left < 0f;
            rect.anchorMin = new Vector2(fromRight ? 1f : 0f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(left, 0f);
            rect.offsetMax = new Vector2(right, 0f);
        }

        //Text in the same font, size and color as the menu's buttons. Never blocks clicks.
        private static Text NewText(RectTransform parent, string name, string content, Text template, TextAnchor alignment)
        {
            var text = Child(parent, name).gameObject.AddComponent<Text>();
            text.font = template != null ? template.font : Escape4Now.Menus.ArcadeMenuKit.Bungee;
            text.fontSize = template != null ? template.fontSize : 16;
            text.fontStyle = template != null ? template.fontStyle : FontStyle.Normal;
            text.color = template != null ? template.color : Color.white;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = content;
            return text;
        }
    }
}
