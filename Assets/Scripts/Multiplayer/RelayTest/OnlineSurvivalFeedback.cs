// Lets online guests see and hear the same Survival event bursts as the host: an event going off, an Energy
// Drink, stepping through mud or sprinklers, the School Bell. The host numbers each burst and sends the latest ones with its
// updates; each guest plays the ones it has not played yet. The bursts are only effects and never change play.

using System;
using System.Collections.Generic;
using Escape4Now.Map;
using Escape4Now.Player;

namespace Escape4Now.Multiplayer.RelayTesting
{
    // One per online Survival match. The host uses Host and Capture; guests use Join and Apply.
    public sealed class OnlineSurvivalFeedback
    {
        // One burst: its number, the event type and which player it happened to.
        [Serializable]
        public struct Cue
        {
            public int id, type, player;
        }

        // Enough for every burst between two host updates.
        private const int Kept = 16;
        private readonly List<Cue> recent = new List<Cue>();
        private SurvivalWorldFeedback hostFeedback;
        private IReadOnlyList<PlayerCharacter> hostPlayers;
        private int nextId;
        private int lastPlayed;
        private bool guestStarted;

        // Host: start recording bursts for a new match.
        public void Host(SurvivalWorldFeedback feedback, IReadOnlyList<PlayerCharacter> players)
        {
            if (hostFeedback != null) hostFeedback.Emitted -= Record;
            recent.Clear();
            hostFeedback = feedback;
            hostPlayers = players;
            if (hostFeedback != null) hostFeedback.Emitted += Record;
        }

        // Guest: forget the last match, so the next update sets a new starting point.
        public void Join()
        {
            Host(null, null);
            guestStarted = false;
        }

        // The latest bursts, sent with each host update.
        public Cue[] Capture() => recent.ToArray();

        // Guest: play bursts newer than the last one played. The first update only sets the starting point,
        // so a guest that joins or reconnects mid-match does not replay old bursts.
        public void Apply(Cue[] cues, Action<SurvivalEventType, PlayerCharacter> show, IReadOnlyList<PlayerCharacter> players)
        {
            if (cues == null) return;
            int newest = guestStarted ? lastPlayed : -1;
            foreach (var cue in cues)
            {
                if (cue.id > newest) newest = cue.id;
                if (!guestStarted || cue.id <= lastPlayed || show == null) continue;
                if (cue.player < 0 || cue.player >= players.Count || !Enum.IsDefined(typeof(SurvivalEventType), cue.type)) continue;
                show((SurvivalEventType)cue.type, players[cue.player]);
            }
            lastPlayed = newest;
            guestStarted = true;
        }

        // Host: remember a burst that just played, keeping only the newest few.
        private void Record(SurvivalEventType type, PlayerCharacter player)
        {
            int index = -1;
            for (int i = 0; i < hostPlayers.Count; i++)
                if (hostPlayers[i] == player) index = i;
            if (index < 0) return;
            recent.Add(new Cue { id = nextId++, type = (int)type, player = index });
            if (recent.Count > Kept) recent.RemoveAt(0);
        }
    }
}
