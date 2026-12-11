// Plays looping background music for the menus and each game mode, at the volume of the Music setting.

using Escape4Now.Arena;
using Escape4Now.GameModes;
using Escape4Now.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Escape4Now.Audio
{
    //Starts by itself when the game runs, so no scene needs a music object.
    //Each track is a file in Assets/Resources/Music named after its screen, for example "Race".
    //A track that has not been added yet is simply silent.
    public sealed class GameMusic : MonoBehaviour
    {
        //The Music setting (0 to 8), saved by the Settings page and the pause menus.
        private const string MusicKey = GameVolume.MusicKey;
        private const int DefaultMusic = GameVolume.DefaultMusic;
        //Checks the Music setting and the pause menu this often, in seconds, so changes are heard right away.
        private const float VolumeCheckInterval = 0.25f;
        //How loud the music stays while the game is paused, compared with normal.
        private const float PausedLevel = 0.4f;
        //How loud the music stays under the title and game mode announcements, compared with normal.
        private const float SpeakingLevel = 0.35f;
        //How fast the music fades down or back up, in full volume changes per second.
        private const float FadeSpeed = 3f;

        private static GameMusic instance;
        private AudioSource source;
        private string playing;
        //How much the playing track is turned down so every track sounds about as loud as the others.
        private float trackLevel = 1f;
        private float nextVolumeCheck;
        //The Music slider's volume, read every VolumeCheckInterval.
        private float sliderLevel;
        //Fades toward PausedLevel while paused and back to 1 when play continues.
        private float pauseLevel = 1f;
        private bool paused;
        //Fades toward SpeakingLevel while an announcement plays and back to 1 after it.
        private float voiceLevel = 1f;

        //Creates the music player once, before the first scene finishes loading.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            if (instance != null) return;
            var player = new GameObject("Game Music");
            DontDestroyOnLoad(player);
            instance = player.AddComponent<GameMusic>();
        }

        //How loud each track is played, so switching screens does not change the loudness.
        //Measured after Unity evens out the peaks on import; Survival is the quietest, so it plays
        //at full and the louder tracks are turned down to match it.
        private static float LevelOf(string track) => track switch
        {
            "Main Menu" => 0.38f,
            "Race" => 0.54f,
            "King of the Hill" => 0.44f,
            "Hot Potato" => 0.71f,
            _ => 1f
        };

        //Picks the track for a scene. Tutorials and online rooms use their game mode's track.
        private static string TrackFor(string scene) => scene switch
        {
            "StartScreen" or "MainMenu" => "Main Menu",
            "Race_Gamemode" or "OnlineRace" or "Tutorial" => "Race",
            "SurvivalMode" or "OnlineSurvival" or "Survival_Tutorial" or "Monster_Tutorial" => "Survival",
            "FreeForAll" or "OnlineFreeForAll" or "King_of_the_Hill_Tutorial" => "King of the Hill",
            "HotPotato" or "OnlineHotPotato" or "Hot_Potato_Tutorial" => "Hot Potato",
            _ => null
        };

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            //Music uses its own slider, so the Sound effects setting (the listener volume) must not lower it too.
            source.ignoreListenerVolume = true;
            SceneManager.activeSceneChanged += OnSceneChanged;
            OnSceneChanged(default, SceneManager.GetActiveScene());
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            if (instance == this) instance = null;
        }

        //Follows the Music slider and the pause menu while the game runs.
        private void Update()
        {
            if (Time.unscaledTime >= nextVolumeCheck)
            {
                nextVolumeCheck = Time.unscaledTime + VolumeCheckInterval;
                sliderLevel = GameVolume.FromSlider(PlayerPrefs.GetInt(MusicKey, DefaultMusic));
                paused = GamePaused();
            }
            //Real time, since a paused game stops the normal clock.
            pauseLevel = Mathf.MoveTowards(pauseLevel, paused ? PausedLevel : 1f, FadeSpeed * Time.unscaledDeltaTime);
            //Checked every frame so the dip starts with the voice, not up to a quarter second late.
            voiceLevel = Mathf.MoveTowards(voiceLevel, MainScreenAudio.Speaking ? SpeakingLevel : 1f, FadeSpeed * Time.unscaledDeltaTime);
            ApplyVolume();
        }

        //True while a pause menu is open: Race and Survival use the session's pause menu,
        //King of the Hill and Hot Potato use the arena match's.
        private static bool GamePaused()
        {
            if (LocalMultiplayerSession.GameplayPaused) return true;
            return GameMode.Current is ArenaMatch arena && arena.Playing && arena.Paused;
        }

        //The track's own level times the Music slider, lowered while paused or under an announcement.
        private void ApplyVolume() => source.volume = trackLevel * sliderLevel * pauseLevel * voiceLevel;

        //Switches track when the new scene needs a different one. The same track keeps playing
        //across scenes that share it, such as the start screen and main menu, or a match restart.
        private void OnSceneChanged(Scene previous, Scene next)
        {
            string track = TrackFor(next.name);
            if (track == playing) return;
            playing = track;
            source.Stop();
            trackLevel = LevelOf(track);
            sliderLevel = GameVolume.FromSlider(PlayerPrefs.GetInt(MusicKey, DefaultMusic));
            //A new screen starts at full volume rather than fading up from a pause.
            paused = false;
            pauseLevel = 1f;
            ApplyVolume();
            AudioClip clip = track != null ? Resources.Load<AudioClip>("Music/" + track) : null;
            source.clip = clip;
            if (clip != null) source.Play();
        }
    }
}
