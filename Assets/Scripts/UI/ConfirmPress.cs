// Makes a button need a second press before it acts, for buttons that end something, like leaving a match.

using UnityEngine;
using UnityEngine.UI;

namespace Escape4Now.UI
{
    //The first press changes the button's text to ask again. A second press within a few seconds
    //goes ahead; otherwise the button goes back to normal. Added to a button the first time it is asked.
    public sealed class ConfirmPress : MonoBehaviour
    {
        //Seconds the button waits for the second press.
        private const float Window = 3f;

        private Text label;
        private string normalText;
        private string askText;
        private float armedUntil = -1f;

        //Returns true when this press should go ahead: the second press within the window.
        //The first press only shows askText on the button and returns false.
        public static bool Ask(Button button, string askText)
        {
            if (button == null) return true;
            var confirm = button.GetComponent<ConfirmPress>();
            if (confirm == null) confirm = button.gameObject.AddComponent<ConfirmPress>();
            return confirm.Press(askText);
        }

        private bool Press(string ask)
        {
            if (label == null)
            {
                label = GetComponentInChildren<Text>(true);
                if (label != null) normalText = label.text;
            }
            if (Armed)
            {
                Disarm();
                return true;
            }
            askText = ask;
            armedUntil = Time.unscaledTime + Window;
            if (label != null) label.text = askText;
            return false;
        }

        //Real time, since the game is paused while the pause menu is open.
        private bool Armed => armedUntil >= 0f && Time.unscaledTime <= armedUntil;

        private void Update()
        {
            if (armedUntil >= 0f && !Armed) Disarm();
        }

        //Closing the menu cancels the question, so it never reopens still asking.
        private void OnDisable() => Disarm();

        private void Disarm()
        {
            armedUntil = -1f;
            if (label != null && label.text == askText) label.text = normalText;
        }
    }
}
