// Turns the Music and Sound effects slider steps (0 to 8) into volumes.

using UnityEngine;

namespace Escape4Now.Audio
{
    //Both Settings sliders go through here, so they behave the same way.
    public static class GameVolume
    {
        //The sliders have 8 steps above silent.
        public const int Steps = 8;
        //Where the two settings are saved, and their values before the player changes them.
        //The main menu's Settings page uses the same keys and defaults.
        public const string MusicKey = "E4N_Music";
        public const string SfxKey = "E4N_Sfx";
        public const int DefaultMusic = 5;
        public const int DefaultSfx = 6;

        //Ears hear volume on a curve, so a straight line makes the top steps sound alike and the
        //bottom steps jump. Squaring the step makes each step sound about as big as the last.
        //Step 0 is silent and step 8 is full volume.
        public static float FromSlider(int step)
        {
            float part = Mathf.Clamp(step, 0, Steps) / (float)Steps;
            return part * part;
        }

        //Sets the sound effects volume. It applies to every sound except the music,
        //which ignores it and follows the Music slider instead.
        public static void ApplySoundEffects(int step) => AudioListener.volume = FromSlider(step);
    }
}
