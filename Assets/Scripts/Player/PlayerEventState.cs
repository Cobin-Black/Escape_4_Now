// Remembers one player's pending effects and consumes them when their turn or roll uses them.

using System;

namespace Escape4Now.Player
{
    //Remembers pending turn effects and temporary protection from direct player actions.
    public sealed class PlayerEventState
    {
        private bool frozen;
        private bool nextLuckyRoll;
        private bool luckyRoll;
        private bool nextBadRoll;
        private bool badRoll;
        // Keep next-turn changes separate until BeginTurn makes them ready for the player's next roll.
        private int nextMovementBonus, nextMovementPenalty, movementModifier;
        public void GiveMovementBonus(int amount) { nextMovementBonus = Math.Max(0, amount); }
        public void GiveMovementPenalty(int amount) { nextMovementPenalty = Math.Max(0, amount); }
        public bool HasSecondChance { get; private set; }
        public bool HasRollBonus { get; private set; }
        public bool HasBadRoll => badRoll;
        public bool HasPendingFreeze => frozen;
        // These read-only checks let messages follow the real effect instead of inventing another timer.
        public bool HasLuckyEffect => nextLuckyRoll || luckyRoll;
        public bool HasBadRollEffect => nextBadRoll || badRoll;
        public bool HasMovementBonus => nextMovementBonus > 0 || movementModifier > 0;
        public bool HasMovementPenalty => nextMovementPenalty > 0 || movementModifier < 0;

        public bool HasLuckyRoll => luckyRoll;
        public bool IsProtectedFromPlayers { get; private set; }

        //Used by successful direct actions and by the host's network state.
        internal void SetPlayerProtection(bool value) { IsProtectedFromPlayers = value; }

        // Move change saved for the player's next turn, and the one ready for their current roll.
        public int NextMovementChange => nextMovementBonus - nextMovementPenalty;
        public int ReadyMovementChange => movementModifier;

        // All the effects packed into one number, so online guests can show them on the HUD.
        // Bits 0-7 are on/off effects. Moves are stored with +16 so negative numbers fit.
        public int NetworkEffects =>
            (frozen ? 1 : 0) | (nextLuckyRoll ? 2 : 0) | (luckyRoll ? 4 : 0) | (nextBadRoll ? 8 : 0) | (badRoll ? 16 : 0)
            | (HasSecondChance ? 32 : 0) | (HasRollBonus ? 64 : 0)
            | (Math.Min(15, nextMovementBonus) << 8) | (Math.Min(15, nextMovementPenalty) << 12)
            | ((Math.Max(-16, Math.Min(15, movementModifier)) + 16) << 16);

        // Guests copy the host's effects for the HUD. The host still decides what actually happens.
        internal void ApplyNetworkEffects(int packed)
        {
            frozen = (packed & 1) != 0;
            nextLuckyRoll = (packed & 2) != 0;
            luckyRoll = (packed & 4) != 0;
            nextBadRoll = (packed & 8) != 0;
            badRoll = (packed & 16) != 0;
            HasSecondChance = (packed & 32) != 0;
            HasRollBonus = (packed & 64) != 0;
            nextMovementBonus = (packed >> 8) & 15;
            nextMovementPenalty = (packed >> 12) & 15;
            // 0 means no effects were sent at all, so the move change is 0 too.
            movementModifier = packed == 0 ? 0 : ((packed >> 16) & 31) - 16;
        }

        //Skips the next turn. Getting Freeze again does not add extra skipped turns.
        public void GiveFreeze() { frozen = true; }

        //Saves Lucky Roll for the next turn the player can take. Extra Lucky Rolls do not stack.
        public void GiveLuckyRoll() { nextLuckyRoll = true; nextBadRoll = false; }

        //The newest roll effect replaces the opposite effect instead of stacking.
        public void GiveBadRoll() { nextBadRoll = true; nextLuckyRoll = false; }

        //These bonuses are saved until used. Receiving another copy does not stack.
        public void GiveSecondChance() { HasSecondChance = true; }
        public void GiveRollBonus() { HasRollBonus = true; }

        //Blocks one negative event, but never a global event.
        public bool BlockNegativeEvent()
        {
            if (!HasSecondChance) return false;
            HasSecondChance = false;
            return true;
        }

        //Returns false to skip a frozen turn; otherwise makes any saved Lucky Roll ready.
        public bool BeginTurn()
        {
            IsProtectedFromPlayers = false;
            luckyRoll = false;
            badRoll = false;
            if (frozen)
            {
                frozen = false;
                return false;
            }
            luckyRoll = nextLuckyRoll;
            nextLuckyRoll = false;
            badRoll = nextBadRoll;
            nextBadRoll = false;
            movementModifier = nextMovementBonus - nextMovementPenalty;
            nextMovementBonus = nextMovementPenalty = 0;
            return true;
        }

        //Accepts dice from 1 to 6. Lucky Roll keeps the higher roll and is then removed.
        public int UseRoll(int first, int second)
        {
            if (first < 1 || first > 6 || second < 1 || second > 6)
            {
                throw new ArgumentOutOfRangeException("Dice must be between 1 and 6.");
            }
            int movement = luckyRoll ? Math.Max(first, second) : badRoll ? Math.Min(first, second) : first;
            luckyRoll = false;
            badRoll = false;
            if (HasRollBonus) movement++;
            HasRollBonus = false;
            movement += movementModifier;
            movementModifier = 0;
            return movement;
        }
    }
}
