// Data sent between the LAN host and clients for setup, player actions and shared match state.

using System;
using Escape4Now.Map;

namespace Escape4Now.Multiplayer
{
    //Only these fields are accepted from the network. No object types or code are deserialized.
    [Serializable]
    public sealed class LanMessage
    {
        //Older builds share or use the host's Custom rules differently (Race, Survival, King of the Hill, Hot Potato), so they cannot join this one.
        public const int Version = 23;
        public int version = Version;
        public string kind;
        public string code;
        public string action;
        public string modeState;
        public int player, count, sequence, turn, round, x, y, value;
        public LanSnapshot state;
    }

    [Serializable]
    public sealed class LanSnapshot
    {
        public int seed, exitX, exitY, turn, round, blackout;
        public bool hasOptions;
        // Display is the host's packed reveal flags, applied with difficulty before the guest builds its board.
        public int difficulty, display;
        // The host's Custom Race, so a guest's clock uses the same match time.
        public Escape4Now.GameModes.RaceCustomRules custom;
        public bool paused;
        public SchoolMapGenerationSettings mapSettings;
        public SchoolFurnitureSettings furnitureSettings;
        public string message;
        public string battleMessage = "";
        //The current key battle, so every screen can roll the same two dice above the right players.
        public int battleNumber, battleChallengerRoll, battleOpponentRoll;
        public int battleChallenger = -1, battleOpponent = -1;
        public bool storageOpen;
        public string storageName = "";
        public int storageItem;
        public float secondsRemaining;
        public LanPlayerState[] players;
        public int[] turnOrder;
        public LanObjectState[] objects;
    }

    [Serializable]
    public sealed class LanPlayerState
    {
        public int x, y, roll, moves, item, firstDie, secondDie;
        public int health = -1;
        public string displayName;
        public int skin;
        public float worldX, worldY;
        public bool rolled, rolling, moving, won, protectedFromPlayers, hasKey;
        // The player's event effects (Lucky Roll, Freeze, move changes...) so guests can show them on the HUD.
        public int effects;
    }

    [Serializable]
    public sealed class LanObjectState
    {
        public int id, kind, type, x, y, facing;
        public bool interactable, containsKey;
    }
}
