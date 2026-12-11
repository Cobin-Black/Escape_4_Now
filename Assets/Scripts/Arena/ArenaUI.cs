using Escape4Now.Accounts;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Escape4Now.Arena
{
    // Coordinates screen visibility only. Setup and HUD presentation have their own components.
    public sealed class ArenaUI : MonoBehaviour
    {
        [Header("Mode and Views")]
        [SerializeField]
        private ArenaMatch match;
        [SerializeField]
        private ArenaLobbyView setup;
        [SerializeField]
        private ArenaHudView presentation;
        [SerializeField]
        private GameObject lobby, hud, pausePanel, resultPanel;
        [SerializeField]
        private Text result;
        [Header("Shared Menu Buttons")]
        [SerializeField]
        private Button pause, resume, leave, replay, menu;
        [Header("Event Map Assistance")]
        [SerializeField, Tooltip("Optional debug button. Events continue normally while this is disabled.")]
        private bool showEventButton;
        [SerializeField]
        private Button showEvents;
        [SerializeField]
        private Text showEventsLabel;
        [SerializeField]
        private string eventsOffLabel = "Show Events", eventsOnLabel = "Hide Events";
        [SerializeField]
        private string mainMenuScene = "MainMenu";
        [Header("Result Presentation")]
        [SerializeField, Min(0)]
        private float resultRevealDelay;
        private float resultAge;
        public System.Action OnlineLeave { get; set; }
        // Online "Play Again" goes back to the same room; leaving mid-match still uses OnlineLeave.
        public System.Action OnlineReturnToRoom { get; set; }
        // Connect the saved menu buttons to the mode, including online leave and rematch actions.
        private void Start()
        {
            setup.Initialize(match, () => SceneManager.LoadScene(mainMenuScene));
            showEvents.onClick.AddListener(() => match.Events.SetEventLocationsVisible(!match.Events.EventLocationsVisible));
            pause.onClick.AddListener(() => match.SetPaused(true));
            resume.onClick.AddListener(() => match.SetPaused(false));
            // Leave is on the pause menu, so a stray press would end the match: it asks for a second press.
            leave.onClick.AddListener(() => { if (Escape4Now.UI.ConfirmPress.Ask(leave, "Really leave?")) ReturnToSetup(); });
            replay.onClick.AddListener(() => { if (OnlineReturnToRoom != null) OnlineReturnToRoom(); else ReturnToSetup(); });
            menu.onClick.AddListener(() => SceneManager.LoadScene(mainMenuScene));
            // Music and Sound effects rows on the pause menu, just above its Back to Setup button.
            Escape4Now.UI.PauseVolumeControls.Create((RectTransform)pausePanel.transform, leave, leave.transform.GetSiblingIndex());
        }

        // Screen changes follow the existing match state; none of these widgets decides who wins.
        private void LateUpdate()
        {
            bool finished = !string.IsNullOrEmpty(match.Result);
            lobby.SetActive(!match.Online && !match.Playing && !finished);
            hud.SetActive(match.Playing);
            pausePanel.SetActive(match.Playing && match.Paused);
            // Controllers need a selected button to move from; the player-color outline shows which one it is.
            if (pausePanel.activeSelf) Escape4Now.UI.UiSelection.EnsureInside(pausePanel, resume);
            resultAge = finished ? resultAge + Time.unscaledDeltaTime : 0;
            resultPanel.SetActive(finished && resultAge >= resultRevealDelay);
            if (resultPanel.activeSelf) Escape4Now.UI.UiSelection.EnsureInside(resultPanel, replay);
            pause.gameObject.SetActive(match.Playing && !match.Paused);
            showEvents.gameObject.SetActive(showEventButton && match.Playing && !match.Paused);
            showEventsLabel.text = match.Events.EventLocationsVisible ? eventsOnLabel : eventsOffLabel;
            if (finished)
            {
                result.text = string.IsNullOrEmpty(AccountStats.Status) ? match.Result : match.Result + "\n" + AccountStats.Status;
                //Leaving waits for the save, because it swaps between the players' accounts.
                replay.interactable = menu.interactable = !AccountStats.IsSaving;
            }
            if (match.Playing)
                presentation.Present(match);
        }

        public void StartMatch() => setup.StartMatch();

        // Use the online room's leave action when present; otherwise return to local setup.
        private void ReturnToSetup()
        {
            if (OnlineLeave != null) OnlineLeave();
            // Tutorials leave to the main menu instead of the mode's setup screen.
            else if (!string.IsNullOrEmpty(match.ReturnSceneOverride)) SceneManager.LoadScene(match.ReturnSceneOverride);
            else match.ReturnToSetup();
        }
    }
}
