// Easter egg: the classic cheat code (Up Up Down Down Left Right Left Right B A) on the start screen
// or main menu plays a power-up sound and shows a cheeky message.

using Escape4Now.Audio;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Escape4Now.Menus
{
    //Works with the keyboard arrows and B then A, or a controller's d-pad and B then A.
    //It changes nothing in the game; it only plays the sound and shows the message.
    public sealed class SecretCode : MonoBehaviour
    {
        //The presses the code is made of.
        private enum Press { None, Up, Down, Left, Right, B, A }

        //The code in order, and the message shown when it is entered.
        private static readonly Press[] Code =
            { Press.Up, Press.Up, Press.Down, Press.Down, Press.Left, Press.Right, Press.Left, Press.Right, Press.B, Press.A };
        private const string Message = "SECRET FOUND! +30 LIVES... just kidding.";

        //The one copy kept between scenes.
        private static SecretCode instance;
        //How many presses of the code are right so far.
        private int matched;

        //Created once when the game starts and kept between scenes.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            if (instance != null) return;
            var listener = new GameObject("Secret Code");
            DontDestroyOnLoad(listener);
            instance = listener.AddComponent<SecretCode>();
        }

        //Checks each press on the menus and fires the surprise when the whole code is entered.
        private void Update()
        {
            string scene = SceneManager.GetActiveScene().name;
            if (scene != "StartScreen" && scene != "MainMenu")
            {
                matched = 0;
                return;
            }
            Press press = Pressed();
            if (press == Press.None) return;
            //A wrong press starts over, but counts as the first press if it is one.
            matched = press == Code[matched] ? matched + 1 : press == Code[0] ? 1 : 0;
            if (matched < Code.Length) return;
            matched = 0;
            GameSfx.Play("Secret");
            var menu = FindFirstObjectByType<MainMenuScreen>();
            if (menu != null) menu.ShowToast(Message);
        }

        //The code key pressed this frame on the keyboard or any controller, if any.
        private static Press Pressed()
        {
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.upArrowKey.wasPressedThisFrame) return Press.Up;
                if (keys.downArrowKey.wasPressedThisFrame) return Press.Down;
                if (keys.leftArrowKey.wasPressedThisFrame) return Press.Left;
                if (keys.rightArrowKey.wasPressedThisFrame) return Press.Right;
                if (keys.bKey.wasPressedThisFrame) return Press.B;
                if (keys.aKey.wasPressedThisFrame) return Press.A;
            }
            foreach (var pad in Gamepad.all)
            {
                if (pad.dpad.up.wasPressedThisFrame) return Press.Up;
                if (pad.dpad.down.wasPressedThisFrame) return Press.Down;
                if (pad.dpad.left.wasPressedThisFrame) return Press.Left;
                if (pad.dpad.right.wasPressedThisFrame) return Press.Right;
                if (pad.buttonEast.wasPressedThisFrame) return Press.B;
                if (pad.buttonSouth.wasPressedThisFrame) return Press.A;
            }
            return Press.None;
        }
    }
}
