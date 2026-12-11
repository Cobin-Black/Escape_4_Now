// Plays looping background music for the menus and each game mode, at the volume of the Music setting.

using UnityEngine;
using UnityEngine.SceneManagement;

namespace Escape4Now.Audio
{
    //Starts by itself when the game runs, so no scene needs a music object.
    //Each track is a file in Assets/Resources/Music named after its screen, for example "Race".
    //A track that has not been added yet is simply silent.
    public sealed class GameMusic : MonoBehaviour
    {
        //The Settings menu saves the Music slider (0 to 8) under this key. Its default is 5.
        private const string MusicKey = "E4N_Music";
        private const int DefaultMusic = 5;
        //Checks the Music setting this often, in seconds, so moving the slider is heard right away.
        private const float VolumeCheckInterval = 0.25f;

        private static GameMusic instance;
        private AudioSource source;
        private string playing;
        //How much the playing track is turned down so every track sounds about as loud as the others.
        private float trackLevel = 1f;
        private float nextVolumeCheck;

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

        //Follows the Music slider while the game runs.
        private void Update()
        {
            if (Time.unscaledTime < nextVolumeCheck) return;
            nextVolumeCheck = Time.unscaledTime + VolumeCheckInterval;
            ApplyVolume();
        }

        //The track's own level times the Music slider.
        private void ApplyVolume() => source.volume = trackLevel * GameVolume.FromSlider(PlayerPrefs.GetInt(MusicKey, DefaultMusic));

        //Switches track when the new scene needs a different one. The same track keeps playing
        //across scenes that share it, such as the start screen and main menu, or a match restart.
        private void OnSceneChanged(Scene previous, Scene next)
        {
            string track = TrackFor(next.name);
            if (track == playing) return;
            playing = track;
            source.Stop();
            trackLevel = LevelOf(track);
            ApplyVolume();
            AudioClip clip = track != null ? Resources.Load<AudioClip>("Music/" + track) : null;
            source.clip = clip;
            if (clip != null) source.Play();
        }
    }
}
