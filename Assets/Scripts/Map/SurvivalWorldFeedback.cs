//Plays the assigned outdoor cues without changing movement, inventory or event placement.
using System;
using Escape4Now.Player;
using UnityEngine;

namespace Escape4Now.Map
{
    public sealed class SurvivalWorldFeedback : MonoBehaviour
    {
        [Serializable] private sealed class Cue { public SurvivalEventType type; public SurvivalWorldBurst prefab; }
        [Header("Outdoor Feedback Prefabs")]
        [SerializeField] private Cue[] cues = new Cue[0];
        // Raised for every cue shown, so an online host can send it to guests.
        public event Action<SurvivalEventType, PlayerCharacter> Emitted;
        // Find the assigned cue for this event and show it at the affected player.
        public void Emit(SurvivalEventType type, PlayerCharacter player)
        {
            if (player == null || Escape4Now.Multiplayer.LocalMultiplayerSession.GameplayPaused) return;
            Emitted?.Invoke(type, player);
            foreach (var cue in cues)
                if (cue.type == type && cue.prefab != null)
                {
                    var effect = Instantiate(cue.prefab,player.transform.position,Quaternion.identity,transform);
                    effect.Follow(player.transform);
                    return;
                }
            // Events without a cue of their own get a sound that says whether they help or hurt.
            Escape4Now.Audio.GameSfx.Play(EventSound(type));
        }

        // The shared sound for an event, or null for events whose sound plays elsewhere:
        // rain, the school bell, the car alarm and the falling branch have their own.
        private static string EventSound(SurvivalEventType type) => type switch
        {
            SurvivalEventType.LuckyRoll or SurvivalEventType.AdrenalineRush or SurvivalEventType.SecondChance
                or SurvivalEventType.OpenGate or SurvivalEventType.RandomEvent or SurvivalEventType.EnergyDrink
                or SurvivalEventType.TrackBoost => "Event Good",
            SurvivalEventType.Trip or SurvivalEventType.Exhausted or SurvivalEventType.BadRoll
                or SurvivalEventType.Freeze or SurvivalEventType.Mud or SurvivalEventType.PoolsideSlip => "Event Bad",
            SurvivalEventType.Warp or SurvivalEventType.AreaSwitch or SurvivalEventType.LocationSwitch
                or SurvivalEventType.LocationShuffle => "Event Teleport",
            SurvivalEventType.Blackout => "Event Blackout",
            _ => null
        };
    }
}
