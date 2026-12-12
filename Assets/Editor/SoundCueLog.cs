// Writes each sound effect to the log while the checks run, so a run shows which sounds each match made.

using Escape4Now.Audio;
using UnityEditor;
using UnityEngine;

// Starts listening as soon as the editor loads the scripts.
[InitializeOnLoad]
public static class SoundCueLog
{
    // Only during command-line check runs, so normal editor play stays quiet.
    static SoundCueLog()
    {
        if (!Application.isBatchMode && !System.Environment.CommandLine.Contains("-executeMethod")) return;
        GameSfx.Played += name => Debug.Log("SFX: " + name);
    }
}
