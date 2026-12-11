// Shared running for the mode tutorials (Survivor, Monster, King of the Hill, Hot Potato).
// Each tutorial scene only holds its tutorial script: the real mode scene is loaded into it, so the
// tutorial always plays on the same map, rules and HUD as the real game. The script then starts the
// match itself (no lobby), walks through its sections and shows the lesson card.

using System.Collections;
using Escape4Now.Input;
using Escape4Now.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Escape4Now.GameModes
{
    public abstract class ModeTutorialBase : MonoBehaviour
    {
        [Header("Scenes")]
        [SerializeField, Tooltip("Scene loaded when the tutorial is finished or left.")]
        protected string sceneAfterTutorial = "MainMenu";

        protected ModeTutorialCard Card { get; private set; }
        protected int Section { get; private set; }
        protected bool SectionDone { get; private set; }
        protected bool Ready { get; private set; }
        private int doneFrame;
        private bool finished;

        // The mode scene loaded into this tutorial scene.
        protected abstract string ModeScene { get; }
        protected abstract int SectionCount { get; }
        // Called once the mode scene is loaded and has run its Start methods. Start the match here.
        protected abstract void BeginTutorial();
        // Called when a section begins.
        protected abstract void EnterSection(int section);
        // Called every frame while the section is in progress (not done yet).
        protected abstract void UpdateSection(int section);
        // Fills the lesson card for the current section.
        protected abstract void DrawCard(int section, bool done);

        // The controller the player uses, or null for the keyboard.
        protected abstract Gamepad PlayerPad { get; }

        private IEnumerator Start()
        {
            Time.timeScale = 1f;
            Multiplayer.ControllerHandling.OnePlayerAnyDevice = true;
            Card = ModeTutorialCard.Create(transform);
            Card.Hide();
            Scene mode = SceneManager.GetSceneByName(ModeScene);
            if (!mode.isLoaded)
            {
                // Both scenes have an audio listener. Turn this scene's off the moment the mode scene
                // arrives, before any audio plays, so Unity never sees two at once.
                SceneManager.sceneLoaded += TurnOffOwnListener;
                var load = SceneManager.LoadSceneAsync(ModeScene, LoadSceneMode.Additive);
                if (load == null)
                {
                    Debug.LogError($"[Tutorial] Add the {ModeScene} scene to Build Settings.");
                    yield break;
                }
                while (!load.isDone) yield return null;
                mode = SceneManager.GetSceneByName(ModeScene);
            }
            // New objects belong to the mode scene, and only its camera, listener and event system are used.
            SceneManager.SetActiveScene(mode);
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (root == gameObject) continue;
                if (root.GetComponentInChildren<Camera>(true) != null || root.GetComponentInChildren<AudioListener>(true) != null
                    || root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true) != null)
                    root.SetActive(false);
            }
            // Let the mode scene's Start methods run before starting the match.
            yield return null;
            yield return null;
            GiveControllerToPlayerOne();
            BeginTutorial();
            Ready = true;
            GoTo(1);
        }

        // Runs when the mode scene has loaded, before its first frame of audio.
        private void TurnOffOwnListener(Scene loaded, LoadSceneMode mode)
        {
            if (loaded.name != ModeScene) return;
            SceneManager.sceneLoaded -= TurnOffOwnListener;
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var listener in root.GetComponentsInChildren<AudioListener>())
                    listener.enabled = false;
        }

        // The tutorial has no lobby, so a controller can still sit in another player's slot and be ignored.
        // The controller the player last used (or the only one connected) becomes Player 1's.
        private static void GiveControllerToPlayerOne()
        {
            Gamepad pad = PlayerFocusHighlight.LastUsedPad;
            if (pad == null && Gamepad.all.Count == 1) pad = Gamepad.all[0];
            if (pad == null || !pad.added || Multiplayer.ControllerHandling.GetGamepad(0) == pad) return;
            Multiplayer.ControllerHandling.AssignToSlot(pad, 0);
        }

        // Buttons only (sticks can drift), and never when Player 1's controller saw the same press: Windows can list
        // one controller twice, and swapping between the two copies would flicker the button names every frame.
        private static void FollowPlayersController()
        {
            Gamepad current = Multiplayer.ControllerHandling.GetGamepad(0);
            if (current != null && current.added && Pressed(current)) return;
            foreach (Gamepad pad in Gamepad.all)
            {
                if (pad == null || pad == current || !pad.added || !Pressed(pad)) continue;
                Multiplayer.ControllerHandling.AssignToSlot(pad, 0);
                return;
            }
        }

        private static bool Pressed(Gamepad pad) =>
            pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame
            || pad.buttonNorth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame
            || pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame;

        // Leaving the tutorial gives the normal one-controller-per-turn rule back.
        protected virtual void OnDisable()
        {
            Multiplayer.ControllerHandling.OnePlayerAnyDevice = false;
            // Stop listening if the tutorial closes while the mode scene is still loading.
            SceneManager.sceneLoaded -= TurnOffOwnListener;
        }

        protected virtual void Update()
        {
            // Only one person plays a tutorial: whichever controller they press becomes Player 1's,
            // so the match never ignores it for sitting in another slot (Windows can list one pad twice).
            FollowPlayersController();
            if (!Ready || finished) return;
            // The match was left (pause menu Leave, or Back to Lobby on the results): go to the main menu,
            // never the mode's setup screen, and take the lesson card away with it.
            if (!ModeRunning) { Card.Hide(); Finish(); return; }
            // The pause menu sits on top while paused, so the card steps aside.
            if (GamePaused) { Card.Hide(); return; }
            if (SectionDone)
            {
                DrawCard(Section, true);
                if (Time.frameCount > doneFrame && ContinuePressed())
                {
                    if (Section >= SectionCount) Finish();
                    else GoTo(Section + 1);
                }
                return;
            }
            UpdateSection(Section);
            if (!SectionDone) DrawCard(Section, false);
        }

        // False once the player has left the match, so the tutorial ends.
        protected virtual bool ModeRunning => true;
        protected virtual bool GamePaused => false;

        protected void GoTo(int section)
        {
            Section = section;
            SectionDone = false;
            Card.ClearHighlight();
            EnterSection(section);
        }

        // Marks the current section finished; the card waits for the continue button.
        protected void CompleteSection()
        {
            if (SectionDone) return;
            SectionDone = true;
            doneFrame = Time.frameCount;
            Card.ClearHighlight();
        }

        protected void Finish()
        {
            finished = true;
            Time.timeScale = 1f;
            if (!string.IsNullOrEmpty(sceneAfterTutorial)) SceneManager.LoadScene(sceneAfterTutorial);
        }

        // ---- Continue button: Enter on the keyboard, or a controller button no lesson uses (Y / Triangle by default). ----
        protected virtual bool ContinueUsesSelect => false;

        private static bool ContinueButton(Gamepad pad, bool select) => select ? pad.selectButton.wasPressedThisFrame : pad.buttonNorth.wasPressedThisFrame;

        protected virtual bool ContinuePressed()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) return true;
            var pad = PlayerPad;
            if (pad != null) return ContinueButton(pad, ContinueUsesSelect);
            foreach (var any in Gamepad.all) if (ContinueButton(any, ContinueUsesSelect)) return true;
            return false;
        }

        protected string ContinueLabel => PlayerPad != null
            ? ControllerGlyphs.ControlName(ControllerGlyphs.FamilyOf(PlayerPad), ContinueUsesSelect ? "select" : "buttonNorth") : "ENTER";

        // The footer of a finished section's card.
        protected string ContinueFooter => "PRESS " + ContinueLabel + (Section >= SectionCount ? " TO FINISH" : " TO CONTINUE");

        // The button names for an action on the player's device, such as "A", "CROSS" or "SPACE".
        protected string Key(InputAction action) => action == null ? "?" : ControllerGlyphs.ActionLabel(action, PlayerPad);
        protected string Key(string actionPath) => Key(FindAction(actionPath));

        protected static InputAction FindAction(string path) => InputSystem.actions != null ? InputSystem.actions.FindAction(path, false) : null;

        // The card for a section in progress, or the same card in green once it is done.
        protected void ShowCard(string heading, string text, string doneHeading = null, string doneText = null)
        {
            if (SectionDone) Card.Show(Section, SectionCount, doneHeading ?? heading, doneText ?? text, ContinueFooter, true);
            else Card.Show(Section, SectionCount, heading, text, "");
        }
    }
}
