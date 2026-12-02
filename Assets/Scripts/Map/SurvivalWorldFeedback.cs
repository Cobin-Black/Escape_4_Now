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
        }
    }
}
