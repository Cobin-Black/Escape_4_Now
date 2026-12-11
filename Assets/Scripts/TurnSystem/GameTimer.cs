// Counts down the configured match time. The game mode decides what happens when it reaches zero.

using UnityEngine;

namespace Escape4Now.TurnSystem
{
    //Counts down the shared match clock for either game mode.
    public sealed class GameTimer : MonoBehaviour
    {
        [Header("Match Settings")]
        [SerializeField, Min(1), Tooltip("Match time on Normal, in seconds.")] private float timeLimit = 300f;
        [SerializeField] private Escape4Now.GameModes.GameModeController gameMode;
        [Header("Difficulty (Options page)")]
        [SerializeField, Min(.1f), Tooltip("Easy match time = Time Limit x this.")] private float easyTimeMultiplier = 1.5f;
        [SerializeField, Min(.1f), Tooltip("Hard match time = Time Limit x this.")] private float hardTimeMultiplier = .6f;

        private float timeRemaining;
        
        private float activeLimit;

        //Read-only access to the remaining time.
        public float TimeRemaining => timeRemaining;

        public float BaseLimit => timeLimit;
        // The Options page shows these same values, so what players pick is what they get.
        public float LimitForDifficulty(int level) => Escape4Now.GameModes.ModeOptions.PickForDifficulty(level,
            timeLimit * easyTimeMultiplier, timeLimit, timeLimit * hardTimeMultiplier);
        // The time this match uses: a Custom Race or Custom Survival's own timer, otherwise the selected difficulty's.
        public float CurrentLimit => Escape4Now.GameModes.RaceCustomRules.InPlay ? Escape4Now.GameModes.RaceCustomRules.Current.timerSeconds
            : Escape4Now.GameModes.SurvivalCustomRules.InPlay ? Escape4Now.GameModes.SurvivalCustomRules.Current.timerSeconds
            : LimitForDifficulty(Escape4Now.GameModes.ModeOptions.GetDifficulty());
        //How long the match has been running, not counting pauses.
        public float Elapsed => activeLimit - timeRemaining;
        

        public bool HasExpired => hasStarted && timeRemaining <= 0f;
        public bool ExpirationIsWin => gameMode != null && gameMode.TimerExpirationIsWin;
        private bool timerRunning;
        private bool hasStarted;

        //Starts the timer at the selected time limit.
        private void Start()
        {
            activeLimit = CurrentLimit;
            if (Escape4Now.Multiplayer.LanMultiplayerSession.IsClient) return;
            timeRemaining = activeLimit;
            timerRunning = true;
            hasStarted = true;
        }

        //Counts down the remaining game time.
        private void Update()
        {
            if (Escape4Now.Multiplayer.LanMultiplayerSession.IsClient) return;
            if (!timerRunning || Escape4Now.Multiplayer.LocalMultiplayerSession.GameplayPaused || Frozen)
            {
                return;
            }

            timeRemaining -= Time.deltaTime;

            if (timeRemaining <= 0f)
            {
                timeRemaining = 0f;
                timerRunning = false;

                Debug.Log("Match timer expired.");
                Time.timeScale = 0f;
            }
        }

        //Guests display the host's clock instead of starting their own countdown.
        // A client displays the host's remaining time instead of deciding its own match expiry.
        // Tutorials stop the clock completely so it never interrupts a lesson.
        public bool Frozen { get; set; }

        // Tutorials: put the clock back to this many seconds so a lesson never runs out of time.
        public void Refill(float seconds)
        {
            if (timeRemaining < seconds) timeRemaining = seconds;
        }

        public void ApplyNetworkTime(float seconds)
        {
            if (!Escape4Now.Multiplayer.LanMultiplayerSession.IsClient) return;
            // A guest's elapsed-time display must use the host's selected difficulty or Custom timer too.
            activeLimit = CurrentLimit;
            timeRemaining = seconds;
            hasStarted = true;
            if (seconds <= 0f) Time.timeScale = 0f;
        }
    }
}

