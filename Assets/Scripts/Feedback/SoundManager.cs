using System;
using UnityEngine;

// Every sound effect in the game
public enum Sound
{
    EnemyHit,
    EnemyDeath,
    PlayerHurt,
    XpPickup,
    HealthPickup,
    LevelUp,
    BossAppears,
    BossDefeated,
    WorldEscape,
    GameOver,
    Victory
}

// Plays sound effects. From any script: SoundManager.Play(Sound.LevelUp);
//
// There are no sound files in the project yet, so each sound is a simple
// placeholder BUILT IN CODE (beeps, blips and noise, like an old games console).
//
// To use real sound files: in the Boot scene, make an empty GameObject, add a
// SoundManager component to it, and fill in its "Clips" list (pick the Sound,
// drag in the audio file). Sounds with a real clip use it; the rest stay placeholders.
//
// If there's no SoundManager in Boot, one creates itself when the game starts.
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Serializable]
    public class SoundClip
    {
        public Sound sound;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Tooltip("Real audio files to use instead of the placeholders.")]
    public SoundClip[] clips = new SoundClip[0];

    [Range(0f, 1f)] public float masterVolume = 0.5f;

    [Tooltip("The same sound can't play more often than this (seconds), so 50 enemies dying at once isn't deafening.")]
    public float minGapBetweenSameSound = 0.05f;

    const int Voices = 12;   // how many sounds can play at the same time
    AudioSource[] voices;
    int nextVoice;
    AudioClip[] generated;   // the placeholder for each Sound
    float[] lastPlayed;
    int pickupStreak;        // XP pickups in quick succession play higher and higher
    float lastPickupTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearOldInstance() { Instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateAutomatically()
    {
        if (Instance == null && FindAnyObjectByType<SoundManager>() == null)
            new GameObject("SoundManager").AddComponent<SoundManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        voices = new AudioSource[Voices];
        for (int i = 0; i < Voices; i++)
        {
            voices[i] = gameObject.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
            voices[i].spatialBlend = 0f;   // 2D: same volume wherever it happens
        }

        int count = Enum.GetValues(typeof(Sound)).Length;
        lastPlayed = new float[count];
        for (int i = 0; i < count; i++) lastPlayed[i] = -1f;
        generated = new AudioClip[count];
        BuildPlaceholders();

        level = Mathf.Clamp(PlayerPrefs.GetInt(LevelSaveKey, NormalLevel), 1, MaxLevel);
        IsMuted = PlayerPrefs.GetInt(MutedSaveKey, 0) == 1;
    }

    bool muted;
    const string MutedSaveKey = "SfxMuted";   // remembered between play sessions

    // ---- Volume level 1-5, from the Sound - / + buttons in the pause and main menus ----
    // 3 = normal (the Volume above), 1 = a third as loud, 5 = 5/3 as loud.
    // The - and + buttons go Off, 1, 2, 3, 4, 5. Remembered next time the game starts.
    public const int MaxLevel = 5;
    const int NormalLevel = 3;
    const string LevelSaveKey = "SfxLevel";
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

    /// The text between the - and + buttons, e.g. "Sound: 3/5" or "Sound: Off"
    public string ButtonLabel => IsMuted ? "Sound: Off" : "Sound: " + level + "/" + MaxLevel;

    /// Mutes or unmutes every sound effect (not the music). Remembered next time the game starts.
    public bool IsMuted
    {
        get => muted;
        set
        {
            muted = value;
            foreach (AudioSource voice in voices) voice.mute = muted;   // also silences sounds already playing
            PlayerPrefs.SetInt(MutedSaveKey, muted ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    bool subscribed;
    void Update()
    {
        // Big moments come straight from GameManager's announcements
        if (!subscribed && GameManager.Instance != null)
        {
            GameManager gm = GameManager.Instance;
            gm.ApocalypseStarted += _ => Play(Sound.BossAppears);
            gm.BossKilled += _ => Play(Sound.BossDefeated);
            gm.WorldEscaped += (_, __) => Play(Sound.WorldEscape);
            gm.PlayerDied += () => Play(Sound.GameOver);
            gm.RunWon += () => Play(Sound.Victory);
            subscribed = true;
        }
    }

    public static void Play(Sound sound)
    {
        if (Instance != null) Instance.PlaySound(sound);
    }

    void PlaySound(Sound sound)
    {
        if (muted) return;
        int index = (int)sound;
        float now = Time.unscaledTime;
        if (now - lastPlayed[index] < minGapBetweenSameSound) return;
        lastPlayed[index] = now;

        AudioClip clip = generated[index];
        float volume = 1f;
        foreach (SoundClip custom in clips)
            if (custom != null && custom.sound == sound && custom.clip != null) { clip = custom.clip; volume = custom.volume; }
        if (clip == null) return;

        // Each XP gem in a quick chain plays a little higher, like a rising "ding ding ding"
        float pitch = 1f;
        if (sound == Sound.XpPickup)
        {
            pickupStreak = now - lastPickupTime < 0.4f ? Mathf.Min(pickupStreak + 1, 12) : 0;
            lastPickupTime = now;
            pitch = Mathf.Pow(1.06f, pickupStreak);
        }
        else if (sound == Sound.EnemyHit || sound == Sound.EnemyDeath)
        {
            pitch = UnityEngine.Random.Range(0.9f, 1.1f);   // a bit of variety
        }

        AudioSource voice = voices[nextVoice];
        nextVoice = (nextVoice + 1) % Voices;
        voice.pitch = pitch;
        voice.PlayOneShot(clip, volume * masterVolume * LevelScale);
    }

    // ---------- Placeholder sounds, built from simple waves ----------

    void BuildPlaceholders()
    {
        Set(Sound.EnemyHit,     Tone(0.04f, 320f, 180f, Wave.Square, 0.25f));
        Set(Sound.EnemyDeath,   Mix(Tone(0.12f, 300f, 80f, Wave.Square, 0.35f), Noise(0.1f, 0.25f)));
        Set(Sound.PlayerHurt,   Mix(Tone(0.25f, 160f, 60f, Wave.Saw, 0.6f), Noise(0.15f, 0.4f)));
        Set(Sound.XpPickup,     Tone(0.07f, 1200f, 1600f, Wave.Sine, 0.35f));
        Set(Sound.HealthPickup, Notes(new[] { 660f, 880f }, 0.08f, Wave.Sine, 0.5f));
        Set(Sound.LevelUp,      Notes(new[] { 523f, 659f, 784f, 1047f }, 0.09f, Wave.Square, 0.35f));
        Set(Sound.BossAppears,  Mix(Tone(1.2f, 70f, 55f, Wave.Saw, 0.6f), Tone(1.2f, 105f, 82f, Wave.Square, 0.3f)));
        Set(Sound.BossDefeated, Mix(Noise(0.9f, 0.5f), Tone(0.9f, 400f, 40f, Wave.Square, 0.4f)));
        Set(Sound.WorldEscape,  Tone(0.45f, 200f, 1400f, Wave.Sine, 0.5f));
        Set(Sound.GameOver,     Notes(new[] { 392f, 330f, 262f, 196f }, 0.22f, Wave.Square, 0.4f));
        Set(Sound.Victory,      Notes(new[] { 523f, 659f, 784f, 1047f, 784f, 1047f }, 0.13f, Wave.Square, 0.4f));
    }

    void Set(Sound sound, float[] samples)
    {
        AudioClip clip = AudioClip.Create(sound.ToString(), samples.Length, 1, Rate, false);
        clip.SetData(samples, 0);
        generated[(int)sound] = clip;
    }

    const int Rate = 44100;   // samples per second
    enum Wave { Sine, Square, Saw }

    // A note that slides from one pitch to another and fades out
    static float[] Tone(float seconds, float startHz, float endHz, Wave wave, float volume)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        float[] s = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            phase += Mathf.Lerp(startHz, endHz, t) / Rate;
            float p = phase - Mathf.Floor(phase);
            float v = wave == Wave.Sine ? Mathf.Sin(p * Mathf.PI * 2f)
                    : wave == Wave.Square ? (p < 0.5f ? 1f : -1f)
                    : p * 2f - 1f;
            s[i] = v * volume * Envelope(t);
        }
        return s;
    }

    // Static/hiss, for hits and explosions
    static float[] Noise(float seconds, float volume)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        float[] s = new float[n];
        var random = new System.Random(1234);
        for (int i = 0; i < n; i++)
            s[i] = ((float)random.NextDouble() * 2f - 1f) * volume * Envelope((float)i / n);
        return s;
    }

    // Several notes one after another (a little tune)
    static float[] Notes(float[] hz, float secondsEach, Wave wave, float volume)
    {
        var all = new System.Collections.Generic.List<float>();
        foreach (float f in hz) all.AddRange(Tone(secondsEach, f, f, wave, volume));
        return all.ToArray();
    }

    // Plays two sounds on top of each other
    static float[] Mix(float[] a, float[] b)
    {
        float[] s = new float[Mathf.Max(a.Length, b.Length)];
        for (int i = 0; i < s.Length; i++)
            s[i] = Mathf.Clamp((i < a.Length ? a[i] : 0f) + (i < b.Length ? b[i] : 0f), -1f, 1f);
        return s;
    }

    // Quick fade in (no click), then fade out to silence
    static float Envelope(float t)
    {
        float attack = Mathf.Clamp01(t / 0.02f);
        return attack * (1f - t) * (1f - t);
    }
}
