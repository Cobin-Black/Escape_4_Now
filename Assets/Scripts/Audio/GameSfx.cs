// Plays the game's short sound effects (dice, searching, items, hits, jingles) at the Sound effects volume.

using System.Collections.Generic;
using UnityEngine;

namespace Escape4Now.Audio
{
    //Any script can call GameSfx.Play("Name") to play Assets/Resources/Sfx/Name.
    //The clips were evened out before they were added, so one base volume suits them all.
    //They follow the Sound effects setting through the listener volume, like the game's other sounds.
    public sealed class GameSfx : MonoBehaviour
    {
        //Matches the puzzle and event sounds already in the game, a little under the music at the default settings.
        private const float BaseVolume = 0.35f;
        //Enough players for several sounds at once, such as a hit and a knockout together.
        private const int Voices = 8;
        //The same sound asked for twice this close together, in seconds, only plays once.
        //This stops double sounds when two scripts notice the same moment.
        private const float RepeatGap = 0.12f;

        //The one copy kept between scenes.
        private static GameSfx instance;
        //Several players so sounds can overlap; each new sound takes the next one in turn.
        private readonly AudioSource[] voices = new AudioSource[Voices];
        private int nextVoice;
        //Clips already loaded by name, and when each name last played.
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

        //Raised with each sound's name as it plays, so the editor checks can see which sounds a match made.
        public static event System.Action<string> Played;

        //Plays one effect. volume scales it (1 is normal), delay waits before it starts, in seconds,
        //and pitchVariety makes repeated sounds less samey by changing their pitch a little at random.
        public static void Play(string name, float volume = 1f, float delay = 0f, float pitchVariety = 0f)
        {
            if (string.IsNullOrEmpty(name)) return;
            if (instance == null) Create();
            instance.PlayClip(name, volume, delay, pitchVariety);
        }

        //Cuts off a sound that is still playing, such as the dice rattle when the die lands.
        public static void Stop(string name)
        {
            if (instance == null || string.IsNullOrEmpty(name)) return;
            if (!instance.clips.TryGetValue(name, out var clip) || clip == null) return;
            foreach (var voice in instance.voices)
                if (voice.clip == clip && voice.isPlaying) voice.Stop();
        }

        //Made the first time a sound is played and kept between scenes.
        private static void Create()
        {
            var player = new GameObject("Game Sound Effects");
            DontDestroyOnLoad(player);
            instance = player.AddComponent<GameSfx>();
        }

        //Sets up the players once.
        private void Awake()
        {
            for (int i = 0; i < Voices; i++)
            {
                var voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                //Heard the same everywhere on screen, the way the camera shows the whole map.
                voice.spatialBlend = 0f;
                voices[i] = voice;
            }
        }

        //Lets a new copy be made if this one is ever destroyed.
        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        //Plays the named clip on the next free player, skipping repeats that come too close together.
        private void PlayClip(string name, float volume, float delay, float pitchVariety)
        {
            //Real time, so paused games and slowed time do not change the gap.
            float now = Time.unscaledTime + delay;
            if (lastPlayed.TryGetValue(name, out float last) && Mathf.Abs(now - last) < RepeatGap) return;
            var clip = Clip(name);
            if (clip == null) return;
            lastPlayed[name] = now;
            Played?.Invoke(name);

            //Use a free player, or the one that started longest ago when all are busy.
            AudioSource voice = null;
            for (int i = 0; i < Voices && voice == null; i++)
            {
                var candidate = voices[(nextVoice + i) % Voices];
                if (!candidate.isPlaying) voice = candidate;
            }
            voice ??= voices[nextVoice];
            nextVoice = (System.Array.IndexOf(voices, voice) + 1) % Voices;

            voice.clip = clip;
            voice.volume = BaseVolume * Mathf.Clamp01(volume);
            voice.pitch = pitchVariety > 0f ? 1f + Random.Range(-pitchVariety, pitchVariety) : 1f;
            if (delay > 0f) voice.PlayDelayed(delay);
            else voice.Play();
        }

        //Loads each clip once; a missing clip is remembered as missing and stays silent.
        private AudioClip Clip(string name)
        {
            if (!clips.TryGetValue(name, out var clip))
            {
                clip = Resources.Load<AudioClip>("Sfx/" + name);
                clips[name] = clip;
            }
            return clip;
        }
    }
}
