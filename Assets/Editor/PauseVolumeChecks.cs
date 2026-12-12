// Shared check for the Music and Sound effects rows on the pause menus. Used by the Race/Survival
// and arena UI checks while their pause menu is open.

using System;
using System.Collections;
using Escape4Now.Audio;
using UnityEngine;
using UnityEngine.UI;

// Checks the volume rows in every pause menu: they fit the menu, change the setting and save it.
public static class PauseVolumeChecks
{
    // Presses the real buttons with the check's own click, then puts this computer's saved volumes back.
    // avoid lists the menu's own buttons, which the rows must not cover.
    public static IEnumerator Check(Transform menu, string where, Func<Selectable, IEnumerator> click, params Selectable[] avoid)
    {
        Transform volume = menu != null ? menu.Find("Volume") : null;
        Require(volume != null && volume.gameObject.activeInHierarchy, where + " pause menu shows the volume rows");
        Canvas.ForceUpdateCanvases();
        Rect rows = ScreenRect((RectTransform)volume);
        Require(ScreenRect((RectTransform)menu).Contains(rows.min) && ScreenRect((RectTransform)menu).Contains(rows.max), where + " volume rows fit inside the pause menu");
        foreach (var other in avoid)
            if (other != null) Require(!rows.Overlaps(ScreenRect((RectTransform)other.transform)), where + " volume rows do not cover " + other.name);

        bool hadMusic = PlayerPrefs.HasKey(GameVolume.MusicKey), hadSfx = PlayerPrefs.HasKey(GameVolume.SfxKey);
        int music = PlayerPrefs.GetInt(GameVolume.MusicKey, GameVolume.DefaultMusic), sfx = PlayerPrefs.GetInt(GameVolume.SfxKey, GameVolume.DefaultSfx);
        float listener = AudioListener.volume;
        try
        {
            PlayerPrefs.SetInt(GameVolume.MusicKey, 4);
            PlayerPrefs.SetInt(GameVolume.SfxKey, 4);
            yield return click(volume.Find("MUSIC Row/Raise").GetComponent<Button>());
            Require(PlayerPrefs.GetInt(GameVolume.MusicKey) == 5, where + " pause + raises the saved Music setting");
            Require(volume.Find("MUSIC Row/Value").GetComponent<Text>().text == "5 / " + GameVolume.Steps, where + " Music row shows the new value");
            yield return click(volume.Find("SOUND EFFECTS Row/Lower").GetComponent<Button>());
            Require(PlayerPrefs.GetInt(GameVolume.SfxKey) == 3, where + " pause - lowers the saved Sound effects setting");
            Require(Mathf.Approximately(AudioListener.volume, GameVolume.FromSlider(3)), where + " Sound effects change is heard straight away");
        }
        finally
        {
            if (hadMusic) PlayerPrefs.SetInt(GameVolume.MusicKey, music); else PlayerPrefs.DeleteKey(GameVolume.MusicKey);
            if (hadSfx) PlayerPrefs.SetInt(GameVolume.SfxKey, sfx); else PlayerPrefs.DeleteKey(GameVolume.SfxKey);
            PlayerPrefs.Save();
            AudioListener.volume = listener;
        }
    }

    // Where the UI object sits on screen, to check it stays inside the menu.
    private static Rect ScreenRect(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    // Stops the check with FAIL when condition is false, otherwise logs PASS.
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("FAIL: " + message);
        Debug.Log("PASS: " + message);
    }
}
