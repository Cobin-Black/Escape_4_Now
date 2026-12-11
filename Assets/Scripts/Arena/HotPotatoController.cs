using Escape4Now.GameModes;
using UnityEngine;
using UnityEngine.Events;

namespace Escape4Now.Arena
{
    public sealed class HotPotatoController : ArenaMatch
    {
        [Header("Potato Rules")]
        [SerializeField, Min(1), Tooltip("Round length on Normal, in seconds.")]
        private float roundSeconds = 25;
        [SerializeField, Min(.1f)]
        private float passDistance = 1.3f;
        [SerializeField, Min(0)]
        private float passCooldown = .6f;
        [SerializeField, Min(0)]
        private float roundDelay = 2;
        [SerializeField]
        private bool transferOnContact;
        [SerializeField]
        private bool repositionBetweenRounds = true;
        [Header("Difficulty (Options page)")]
        [SerializeField, Min(1), Tooltip("Round length on Easy, in seconds.")] private float easyRoundSeconds = 35;
        [SerializeField, Min(1), Tooltip("Round length on Hard, in seconds.")] private float hardRoundSeconds = 15;
        [Header("Presentation")]
        [SerializeField, TextArea]
        private string objective = "Pass the potato before it explodes. Last player standing wins.";
        [SerializeField]
        private string roundFormat = "ROUND {0}";
        [SerializeField]
        private string passNotice = "{0} passed to {1}";
        [SerializeField]
        private string explosionNotice = "{0} was eliminated!";
        [SerializeField]
        private UnityEvent onPass, onExplosion;

        [Header("Dash")]
        [SerializeField, Tooltip("Players can dash with the Dash button (Space / A / Cross).")]
        private bool dashEnabled = true;
        [SerializeField, Min(0f), Tooltip("Seconds before a player can dash again. Inspector only; not in the Options page.")]
        private float dashCooldown = 3f;
        [SerializeField, Min(0f), Tooltip("How far a dash carries the player, in world units (about one tile at 1). Keep it short.")]
        private float dashDistance = 1f;
        [SerializeField, Min(.01f), Tooltip("How long the dash burst lasts, in seconds.")]
        private float dashSeconds = .15f;

        // ---- Tutorial hooks ----
        // Stops the potato clock and passing until the tutorial reaches its passing lesson.
        public bool TutorialFreezeClock { get; set; }
        public bool TutorialNoPass { get; set; }
        // When time runs out nobody is eliminated; the tutorial gets TutorialTimeUp with the holder instead.
        public bool TutorialNoElimination { get; set; }
        public event System.Action<ArenaParticipant> TutorialTimeUp;
        public void TutorialSetHolder(ArenaParticipant player, float seconds)
        {
            Holder = player;
            RemainingSeconds = seconds;
            cooldown = passCooldown;
            delay = 0;
        }

        public bool DashEnabled => dashEnabled;
        public float DashCooldown => dashCooldown;
        public float DashDistance => dashDistance;
        public float DashSeconds => dashSeconds;
        public override GameModeType Type => GameModeType.HotPotato;
        public override string Objective => objective;
        public override string MatchInfo => string.Format(roundFormat, Round);
        public ArenaParticipant Holder { get; private set; }
        public float RemainingSeconds { get; private set; }
        // The Options page shows these same values, so what players pick is what they get.
        public float RoundSecondsFor(int level) => ModeOptions.PickForDifficulty(level, easyRoundSeconds, roundSeconds, hardRoundSeconds);
        // Round length: a Custom match's own, otherwise the current difficulty's. Online this is the host's pick.
        public float RoundSeconds => PotatoCustomRules.InPlay ? PotatoCustomRules.Current.roundSeconds : RoundSecondsFor(ModeOptions.GetDifficulty());
        public override CustomMatchRules CustomRules => PotatoCustomRules.InPlay ? PotatoCustomRules.Current : null;



        public int Round { get; private set; }
        public bool BetweenRounds => delay > 0;

        // A presentation-only signal, sent before the eliminated holder is hidden.
        public event System.Action<Vector3> PotatoExploded;
        private float cooldown, delay;

        // Copy the host's holder, timer and round so guests do not run another elimination clock.
        public void ApplyOnlineRound(int round, float seconds, int holder, bool betweenRounds)
        {
            Round = round;
            RemainingSeconds = seconds;
            Holder = holder >= 0 ? Players[holder] : null;
            delay = betweenRounds ? 1 : 0;
        }

        // Guests animate the clock between updates. The host decides expiry and elimination.
        public void AdvanceOnlineClock(float seconds)
        {
            if (Replica && Playing && !Paused && !BetweenRounds)
                RemainingSeconds = Mathf.Max(0, RemainingSeconds - Mathf.Max(0, seconds));
        }

        public void ShowOnlineExplosion(Vector3 position) => PotatoExploded?.Invoke(position);
        protected override void BeginRules()
        {
            Round = 0;
            StartRound();
        }

        // Keep the current rules: clear round effects, safely reposition living players and choose a holder.
        private void StartRound()
        {
            foreach (var p in Players)
                p.ClearRoundEffects();
            if (repositionBetweenRounds && Round > 0 && Map.Layout.TrySpawns(Remaining, Map.Settings, Map.Random, out var spawns))
            {
                int index = 0;
                foreach (var p in Players)
                    if (p.Alive)
                        p.Place(spawns[index++]);
            }

            Round++;
            RemainingSeconds = RoundSeconds;
            cooldown = passCooldown;
            delay = 0;
            ShuffleHolder();
        }

        // Choose a new potato holder through the same rules used by normal rounds.
        public void ShuffleHolder(bool excludeCurrent = false)
        {
            var alive = Players.FindAll(p => p.Alive && (!excludeCurrent || p != Holder));
            if (alive.Count > 0)
                Holder = alive[Map.Random.Next(alive.Count)];
            cooldown = passCooldown;
        }

        public void AdjustTime(float amount)
        {
            RemainingSeconds = Mathf.Max(0, RemainingSeconds + amount);
        }

        protected override void Tick(float dt)
        {
            if (delay > 0)
            {
                delay -= dt;
                if (delay <= 0)
                    StartRound();
                return;
            }

            if (Holder == null || !Holder.Alive)
            {
                ShuffleHolder();
                return;
            }

            if (TutorialFreezeClock) return;
            RemainingSeconds = Mathf.Max(0, RemainingSeconds - dt);
            cooldown = Mathf.Max(0, cooldown - dt);
            // Resolve expiry before tag input so a late pass cannot escape an expired countdown.
            if (RemainingSeconds <= 0)
            {
                if (TutorialNoElimination)
                {
                    var holder = Holder;
                    TutorialFreezeClock = true;
                    TutorialNoPass = true;
                    PotatoExploded?.Invoke(holder.transform.position);
                    TutorialTimeUp?.Invoke(holder);
                    return;
                }
                var lost = Holder;
                Holder = null;
                Notify(string.Format(explosionNotice, lost.name));
                PotatoExploded?.Invoke(lost.transform.position);
                onExplosion?.Invoke();
                lost.Eliminate();
                if (Playing)
                    delay = Mathf.Max(.01f, roundDelay);
                return;
            }

            if (TutorialNoPass) return;
            bool tag = Holder.TagPressed;
            if (cooldown <= 0 && (transferOnContact || tag))
                TryPass();
        }

        // Pass only on a valid tag attempt, within range and with no solid obstruction.
        public bool TryPass()
        {
            if (!Playing || Paused || BetweenRounds || cooldown > 0 || Holder == null || RemainingSeconds <= 0)
                return false;
            ArenaParticipant target = null;
            float nearest = passDistance;
            foreach (var other in Players)
            {
                if (!other.Alive || other == Holder || other.Shield)
                    continue;
                float d = Vector2.Distance(other.Position, Holder.Position);
                if (d <= nearest && ClearPass(Holder.Position, other.Position))
                {
                    nearest = d;
                    target = other;
                }
            }

            if (target == null)
                return false;
            string previous = Holder.name;
            Holder = target;
            cooldown = passCooldown;
            Notify(string.Format(passNotice, previous, target.name));
            onPass?.Invoke();
            return true;
        }

        // A short tag cannot reach through a wall, chair row or equipment.
        private bool ClearPass(Vector2 a, Vector2 b)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / Map.Settings.playerRadius));
            for (int i = 0; i <= steps; i++)
                if (!Map.Layout.Fits(Vector2.Lerp(a, b, i / (float)steps), .05f))
                    return false;
            return true;
        }

        // Finish when one player remains, or prepare the next round if the holder was eliminated.
        protected override void ParticipantEliminated(ArenaParticipant player)
        {
            if (CheckLastPlayer())
            {
                Holder = null;
                return;
            }

            if (Holder == player)
            {
                Holder = null;
                delay = Mathf.Max(.01f, roundDelay);
            }
        }
    }
}
