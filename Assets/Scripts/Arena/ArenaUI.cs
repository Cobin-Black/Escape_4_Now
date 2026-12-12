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
        //Every player's finishing place, listed under the winner on the result panel. Made when the scene starts.
        private Text standings;
        private LayoutElement standingsSize;
        //Height of one line in the list.
        private const float StandingLine = 30f;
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
            //The 1st to 4th list on the result panel.
            CreateStandings();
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
                //Every player's place under the winner line.
                ShowStandings();
                //Leaving waits for the save, because it swaps between the players' accounts.
                replay.interactable = menu.interactable = !AccountStats.IsSaving;
            }
            if (match.Playing)
                presentation.Present(match);
        }

        public void StartMatch() => setup.StartMatch();

        //A copy of the winner text, so the list matches the panel's font, and it sits just below it.
        private void CreateStandings()
        {
            if (result == null) return;
            standings = Instantiate(result, result.transform.parent);
            standings.name = "Standings";
            standings.transform.SetSiblingIndex(result.transform.GetSiblingIndex() + 1);
            standings.fontSize = 20;
            standings.supportRichText = true;
            standings.alignment = TextAnchor.MiddleCenter;
            standingsSize = standings.GetComponent<LayoutElement>();
            if (standingsSize == null) standingsSize = standings.gameObject.AddComponent<LayoutElement>();
            standings.gameObject.SetActive(false);
        }

        //One line per player in place order, such as "2nd  Sam  8 points", each name in its player's color.
        private void ShowStandings()
        {
            if (standings == null) return;
            var places = match.Places;
            bool show = match.Players.Count > 1 && places.Length == match.Players.Count;
            standings.gameObject.SetActive(show);
            if (!show) return;
            var lines = new System.Text.StringBuilder();
            for (int place = 1; place <= places.Length; place++)
                for (int i = 0; i < places.Length; i++)
                {
                    if (places[i] != place || match.Players[i] == null) continue;
                    var player = match.Players[i];
                    string color = ColorUtility.ToHtmlStringRGB(match.GetPlayerColor(player.Slot));
                    string detail = match.StandingDetail(player);
                    if (lines.Length > 0) lines.Append('\n');
                    lines.Append("<b>").Append(ArenaMatch.PlaceName(place)).Append("</b>   <color=#").Append(color).Append('>')
                        .Append(player.name).Append("</color>");
                    if (detail.Length > 0) lines.Append("   ").Append(detail);
                }
            standings.text = lines.ToString();
            standingsSize.minHeight = standingsSize.preferredHeight = StandingLine * places.Length;
        }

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
