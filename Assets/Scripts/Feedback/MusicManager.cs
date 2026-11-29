using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Plays background music, looping each song when it reaches the end.
//   Main menu:   menu
//   Each world:  a song for the normal (survival) part, then a DIFFERENT one
//                when apocalypse mode starts (some worlds sometimes play a rare
//                song when you arrive, see RareWorldSongs)
// Songs fade into each other instead of cutting.
//
// The songs live in Assets/Resources/Music and are found by file name, so to
// add or swap a song, drop the file in there and change the names below.
//
// Creates itself when the game starts, like SoundManager. To change the volume
// in the Inspector, add a MusicManager to an object in the Boot scene.
public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    // ---- Which song plays where (file names in Assets/Resources/Music) ----
    const string MenuScene = "MainMenu";
    const string MenuSong = "menu";

    // Worlds with their own songs: world scene name -> (normal song, apocalypse song)
    static readonly Dictionary<string, (string normal, string apocalypse)> WorldSongs =
        new Dictionary<string, (string, string)>
        {
            { "FreakyTaxiWorld", ("freaky", "freaky_apocalypse") },
        };

    // Rare songs: when you enter one of these worlds there's a chance (0.2 = 20%)
    // it plays this song instead of its usual one. Apocalypse music is unchanged.
    static readonly Dictionary<string, (string song, float chance)> RareWorldSongs =
        new Dictionary<string, (string, float)>
        {
            { "ChristmasWorld", ("christmas_special", 0.2f) },
        };

    // Every other world picks at random from these, each time you enter it
    static readonly string[] RandomSongs = { "evil_song", "ufo_music", "naruto", "glistening", "tip_toe" };

    [Range(0f, 1f)] public float volume = 0.5f;
    [Tooltip("Seconds to fade from one song into the next.")]
    public float fadeSeconds = 1.5f;
    [Tooltip("When a run starts, the first world's song fades in this slowly (seconds). The menu song still fades out at the normal speed.")]
    public float runStartFadeSeconds = 10f;

    // Two players so one song can fade out while the next fades in
    AudioSource[] players = new AudioSource[2];
    int current;          // which player is the one fading in / playing
    float fadeTimer = float.MaxValue;   // seconds since the last song change (big = not fading)
    float fadeInSeconds = 1.5f;         // how long the new song takes to fade in this time
    bool subscribed;
    bool muted;

    const string MutedSaveKey = "MusicMuted";   // remembered between play sessions

    // ---- Volume level 1-5, from the Music - / + buttons in the pause and main menus ----
    // 3 = normal (the Volume above), 1 = a third as loud, 5 = 5/3 as loud.
    // The - and + buttons go Off, 1, 2, 3, 4, 5. Remembered next time the game starts.
    public const int MaxLevel = 5;
    const int NormalLevel = 3;
    const string LevelSaveKey = "MusicLevel";
    int level = NormalLevel;

    public int Level
    {
        get => level;
        set
        {
            level = Mathf.Clamp(value, 1, MaxLevel);
            PlayerPrefs.SetInt(LevelSaveKey, level);
            PlayerPrefs.Save();
        }
    }

    // How loud the current level is compared to normal
    float LevelScale => (float)level / NormalLevel;

    /// The + button: one level louder (Off -> 1 -> 2 ... -> 5).
    public void Louder()
    {
        if (IsMuted) { IsMuted = false; Level = 1; }
        else Level = level + 1;   // Level stops at 5
    }

    /// The - button: one level quieter (5 -> ... -> 1 -> Off).
    public void Quieter()
    {
        if (IsMuted) return;
        if (level <= 1) IsMuted = true;
        else Level = level - 1;
    }

    /// The text between the - and + buttons, e.g. "Music: 3/5" or "Music: Off"
    public string ButtonLabel => IsMuted ? "Music: Off" : "Music: " + level + "/" + MaxLevel;

    /// Mutes or unmutes the music. Songs keep playing silently, so unmuting
    /// carries on where the song has got to. Remembered next time the game starts.
    public bool IsMuted
    {
        get => muted;
        set
        {
            muted = value;
            foreach (AudioSource player in players) player.mute = muted;
            PlayerPrefs.SetInt(MutedSaveKey, muted ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearOldInstance() { Instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateAutomatically()
    {
        if (Instance == null && FindAnyObjectByType<MusicManager>() == null)
            new GameObject("MusicManager").AddComponent<MusicManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        for (int i = 0; i < players.Length; i++)
        {
            players[i] = gameObject.AddComponent<AudioSource>();
            players[i].loop = true;            // start again when the song ends
            players[i].playOnAwake = false;
            players[i].spatialBlend = 0f;      // 2D
            players[i].ignoreListenerPause = true;
            players[i].volume = 0f;
        }

        level = Mathf.Clamp(PlayerPrefs.GetInt(LevelSaveKey, NormalLevel), 1, MaxLevel);
        IsMuted = PlayerPrefs.GetInt(MutedSaveKey, 0) == 1;

        SceneManager.sceneLoaded += OnSceneLoaded;
        if (SceneManager.GetActiveScene().name == MenuScene) Play(MenuSong);
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == MenuScene) Play(MenuSong);
    }

    void Update()
    {
        // GameManager may appear after this does, so hook up its announcements when it's there
        if (!subscribed && GameManager.Instance != null)
        {
            GameManager.Instance.WorldEntered += _ => PlayWorldSong(apocalypse: false);
            GameManager.Instance.ApocalypseStarted += _ => PlayWorldSong(apocalypse: true);
            subscribed = true;
        }

        // Crossfade. Real time, so it still fades while the game is paused or frozen.
        // The old song fades out over Fade Seconds; the new one fades in over
        // fadeInSeconds (usually the same, but slower when a run starts).
        float longest = Mathf.Max(fadeSeconds, fadeInSeconds);
        if (fadeTimer < longest)
        {
            fadeTimer += Time.unscaledDeltaTime;
            float fadeIn = Mathf.Clamp01(fadeTimer / Mathf.Max(0.01f, fadeInSeconds));
            float fadeOut = Mathf.Clamp01(fadeTimer / Mathf.Max(0.01f, fadeSeconds));
            AudioSource incoming = players[current];
            AudioSource outgoing = players[1 - current];
            incoming.volume = volume * LevelScale * fadeIn;
            outgoing.volume = volume * LevelScale * (1f - fadeOut);
            if (fadeOut >= 1f && outgoing.isPlaying) outgoing.Stop();
        }
        else
        {
            players[current].volume = volume * LevelScale;   // so changing Volume or the level works straight away
        }
    }

    void PlayWorldSong(bool apocalypse)
    {
        string world = GameManager.Instance.CurrentWorldName;

        // Starting a run (arriving in the first world): fade the music in slowly
        float fadeIn = !apocalypse && GameManager.Instance.CurrentWorldIndex == 0 ? runStartFadeSeconds : -1f;

        // Sometimes a world plays its rare song instead (only when you arrive, not at apocalypse)
        if (!apocalypse && RareWorldSongs.TryGetValue(world, out var rare) && Random.value < rare.chance)
        {
            Play(rare.song, fadeIn);
            return;
        }

        if (WorldSongs.TryGetValue(world, out var songs))
        {
            Play(apocalypse ? songs.apocalypse : songs.normal, fadeIn);
            return;
        }

        // Never pick the song that's already playing, so the music always changes
        Play(RandomSongExcept(CurrentSong), fadeIn);
    }

    // The name of the song playing now (or fading in), or null if none
    string CurrentSong
    {
        get
        {
            AudioSource playing = players[current];
            return playing.isPlaying && playing.clip != null ? playing.clip.name : null;
        }
    }

    // A random song from RandomSongs that isn't "skip"
    static string RandomSongExcept(string skip)
    {
        List<string> choices = new List<string>(RandomSongs);
        choices.Remove(skip);
        if (choices.Count == 0) return skip;   // only one song in the list
        return choices[Random.Range(0, choices.Count)];
    }

    /// Fades to a song from Assets/Resources/Music (by file name, without .ogg).
    /// Does nothing if that song is already playing.
    /// Fades into a song. fadeIn = seconds for it to fade in (leave out for the normal Fade Seconds).
    public void Play(string songName, float fadeIn = -1f)
    {
        AudioSource playing = players[current];
        if (playing.isPlaying && playing.clip != null && playing.clip.name == songName) return;

        AudioClip clip = Resources.Load<AudioClip>("Music/" + songName);
        if (clip == null)
        {
            Debug.LogWarning($"MusicManager: no song called '{songName}' in Assets/Resources/Music");
            return;
        }

        // The old song fades out on the other player while the new one fades in
        current = 1 - current;
        AudioSource next = players[current];
        next.clip = clip;
        next.volume = 0f;
        next.Play();
        fadeInSeconds = fadeIn > 0f ? fadeIn : fadeSeconds;
        fadeTimer = 0f;
    }
}
