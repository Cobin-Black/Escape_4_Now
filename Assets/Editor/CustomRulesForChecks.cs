// Lets the checks test the normal rules even when this computer has a Custom match turned on.

using Escape4Now.GameModes;
using UnityEditor;
using UnityEngine;

// A Custom match changes the timer, events, items, tasks and scores, so checks of the normal rules
// turn Custom off in every mode while they run, then put this computer's saved Custom choices back.
// The saved choices are kept in SessionState, which lasts through the domain reload when Play starts.
public static class CustomRulesForChecks
{
    // The PlayerPrefs keys of Custom Race, Survival, King of the Hill and Hot Potato.
    private static readonly string[] Keys = { "E4N_Race_Custom", "E4N_Survival_Custom", "E4N_Hill_Custom", "E4N_Potato_Custom" };
    // Stored in place of a choice that was never saved, so PutBack deletes the key instead.
    private const string NotSaved = "\u0001";

    // Call when the check starts, before entering Play Mode.
    public static void TurnOff()
    {
        foreach (string key in Keys)
            SessionState.SetString("CustomRulesForChecks." + key, PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : NotSaved);
        RaceCustomRules.Local.enabled = false;
        RaceCustomRules.SaveLocal();
        SurvivalCustomRules.Local.enabled = false;
        SurvivalCustomRules.SaveLocal();
        HillCustomRules.Local.enabled = false;
        HillCustomRules.SaveLocal();
        PotatoCustomRules.Local.enabled = false;
        PotatoCustomRules.SaveLocal();
    }

    // Call when the check finishes. Does nothing if TurnOff was not called first.
    public static void PutBack()
    {
        foreach (string key in Keys)
        {
            string saved = SessionState.GetString("CustomRulesForChecks." + key, null);
            if (saved == null) continue;
            if (saved == NotSaved) PlayerPrefs.DeleteKey(key);
            else PlayerPrefs.SetString(key, saved);
            SessionState.EraseString("CustomRulesForChecks." + key);
        }
        PlayerPrefs.Save();
    }
}
