// Inspector settings for the AI monster's attack warning.

using System;
using UnityEngine;

namespace Escape4Now.Bots
{
    // How the AI monster warns survivors before Charge, Roar or Stomp. A player-controlled monster doesn't use these.
    [Serializable]
    public sealed class MonsterBotSettings
    {
        [Min(0), Tooltip("How long the warning shows before an AI monster attack, so survivors can see it coming.")] public float abilityWarningSeconds = .65f;
        [Tooltip("Color of the attack warning.")] public Color warningColor = new Color(1f, .55f, .15f);
    }
}
