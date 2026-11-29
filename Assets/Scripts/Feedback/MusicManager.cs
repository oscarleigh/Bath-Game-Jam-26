using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Plays background music, looping each song when it reaches the end.
//   Main menu:   menu
//   Each world:  a song for the normal (survival) part, then a DIFFERENT one
//                when apocalypse mode starts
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

    // Every other world picks at random from these, each time you enter it
    static readonly string[] RandomSongs = { "evil_song", "ufo_music", "naruto", "glistening", "tip_toe" };

    [Range(0f, 1f)] public float volume = 0.5f;
    [Tooltip("Seconds to fade from one song into the next.")]
    public float fadeSeconds = 1.5f;

    // Two players so one song can fade out while the next fades in
    AudioSource[] players = new AudioSource[2];
    int current;          // which player is the one fading in / playing
    float fadeProgress = 1f;
    bool subscribed;
    bool muted;

    const string MutedSaveKey = "MusicMuted";   // remembered between play sessions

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
        if (fadeProgress < 1f)
        {
            fadeProgress = Mathf.Min(1f, fadeProgress + Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeSeconds));
            AudioSource incoming = players[current];
            AudioSource outgoing = players[1 - current];
            incoming.volume = volume * fadeProgress;
            outgoing.volume = volume * (1f - fadeProgress);
            if (fadeProgress >= 1f) outgoing.Stop();
        }
        else
        {
            players[current].volume = volume;   // so changing Volume in the Inspector works straight away
        }
    }

    void PlayWorldSong(bool apocalypse)
    {
        string world = GameManager.Instance.CurrentWorldName;

        if (WorldSongs.TryGetValue(world, out var songs))
        {
            Play(apocalypse ? songs.apocalypse : songs.normal);
            return;
        }

        // Never pick the song that's already playing, so the music always changes
        Play(RandomSongExcept(CurrentSong));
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
    public void Play(string songName)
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
        fadeProgress = 0f;
    }
}
