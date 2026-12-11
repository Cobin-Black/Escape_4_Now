// Connects the saved Pause menu buttons to the existing session. Display choices are on the OPTIONS page.

using Escape4Now.Multiplayer;
using Escape4Now.GameModes;
using UnityEngine;
using UnityEngine.UI;

namespace Escape4Now.UI
{
    public sealed class PauseMenuUI : MonoBehaviour
    {
        [Header("Unity UI References")]
        [SerializeField] private MatchUIContext context;
        [SerializeField] private GameObject pauseButton;
        [SerializeField] private GameObject panel;
        [SerializeField, Tooltip("The old reveal toggles. Hidden: these choices are on the lobby's OPTIONS page now.")]
        private GameObject displayOptions;

        // Keep the pause menu and available actions consistent with the current match and connection.
        private void LateUpdate()
        {
            bool running = context.Session != null && context.Playing && !context.Finished;
            pauseButton.SetActive(running && !LocalMultiplayerSession.GameplayPaused);
            panel.SetActive(running && LocalMultiplayerSession.GameplayPaused);
            // Display options now live on the lobby's OPTIONS page in every mode, so the pause menu only
            // keeps Resume and Leave.
            if (displayOptions != null) displayOptions.SetActive(false);
            // A controller needs a selected button to move from, and the player-color outline shows which one it is.
            if (panel.activeSelf) UiSelection.EnsureInside(panel);
        }

        public void Pause() { context.Session?.PauseGame(); }
        public void Resume() { context.Session?.ResumeGame(); }
        public void Leave()
        {
            // Mid-match, one stray press would end the game for everyone, so Leave asks for a second press.
            bool running = context.Session != null && context.Playing && !context.Finished;
            if (running && !ConfirmPress.Ask(LeaveButton(), "Really leave?")) return;
            context.Session?.ReturnToSetup();
        }

        // The pause panel's button that calls Leave, found from its saved click event.
        private Button LeaveButton()
        {
            foreach (var button in panel.GetComponentsInChildren<Button>(true))
                for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                    if (button.onClick.GetPersistentTarget(i) == this && button.onClick.GetPersistentMethodName(i) == nameof(Leave))
                        return button;
            return null;
        }
    }
}
