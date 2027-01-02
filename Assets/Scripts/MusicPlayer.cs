using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

[Serializable]
public class MusicTrack
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 0.5f;
}

// Achtergrondmuziek. Staat op hetzelfde object als de SoundManager.
// - Boerderij, winkel en schuur: de nummers in geschudde volgorde met steeds even stilte ertussen.
//   Pas als alle nummers geweest zijn wordt er opnieuw geschud, en nooit twee keer hetzelfde na elkaar.
// - Minigame: de rustige muziek pauzeert en gaat daarna verder waar hij was.
// - Nacht: de muziek zakt weg zodat je de uil en het weer hoort.
public class MusicPlayer : MonoBehaviour
{
    public static MusicPlayer Instance;

    [Header("Boerderij, winkel en schuur")]
    public MusicTrack[] tracks;

    [Header("Minigames")]
    public MusicTrack accounting;
    public MusicTrack packing;
    public MusicTrack cleaning;
    public MusicTrack cat;

    [Header("Stilte tussen twee nummers (seconden)")]
    public float minSilence = 6f;
    public float maxSilence = 15f;

    [Header("In- en uitfaden (seconden)")]
    public float trackFadeIn = 2f;
    public float trackFadeOut = 4f; // einde van elk nummer, zodat niets plotseling stopt
    public float switchFade = 0.8f; // naar een minigame en terug, nacht, en schuifje op 0 of weer omhoog

    [Header("Nacht")]
    [Range(0f, 1f)] public float nightVolume = 0.15f;

    private const string LastTrackKey = "music_last_track";

    private AudioSource calm;
    private AudioSource minigame;
    private MusicTrack calmTrack;
    private MusicTrack minigameTrack; // null = geen minigame bezig

    private readonly List<int> queue = new List<int>();
    private float silence = 1.5f; // zo lang duurt het nog tot het volgende nummer
    private bool calmPaused;
    private bool inMinigameScene;    // vanaf de start van een minigame tot je weer in de winkel bent
    private float calmFade;
    private float minigameFade;
    private float leaveVolume;       // zo hard stond de minigamemuziek bij het teruggaan naar de winkel
    private float nightFade = 1f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false; // de SoundManager haalt dit dubbele object weg
            return;
        }

        Instance = this;
        calm = CreateSource(false);
        minigame = CreateSource(true);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }

    private AudioSource CreateSource(bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.priority = 0; // muziek valt nooit weg als er veel geluiden tegelijk zijn
        source.volume = 0f;
        return source;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StopMinigame();
        inMinigameScene = false;
        leaveVolume = minigame.volume;
    }

    // ================= MINIGAMES =================

    public static void PlayMinigame(MinigameController.Minigame game)
    {
        if (Instance != null) Instance.StartMinigame(game);
    }

    private void StartMinigame(MinigameController.Minigame game)
    {
        minigameTrack = game switch
        {
            MinigameController.Minigame.Accounting => accounting,
            MinigameController.Minigame.Packing => packing,
            MinigameController.Minigame.Cleaning => cleaning,
            _ => cat
        };

        inMinigameScene = true;
        minigame.clip = minigameTrack.clip;
        minigame.volume = 0f;
        minigameFade = 0f;
        if (minigame.clip != null) minigame.Play();
    }

    // Fadet uit. De rustige muziek gaat verder zodra de speler terug is in de winkel
    public static void StopMinigame()
    {
        if (Instance != null) Instance.minigameTrack = null;
    }

    // Bij het verschuiven van het muziekschuifje: is het net stil tussen twee nummers, begin dan snel met het volgende,
    // anders hoort de speler niet hoe hard de muziek wordt
    public static void SkipSilence()
    {
        if (Instance != null) Instance.silence = Mathf.Min(Instance.silence, 0.3f);
    }

    // ================= AFSPELEN =================

    private void Update()
    {
        // Het laden van een scene is één heel lang beeldje. Zonder deze grens slaat de muziek dan de fade over.
        float step = Mathf.Min(Time.unscaledDeltaTime, 0.05f) / Mathf.Max(0.01f, switchFade);
        bool inMinigame = minigameTrack != null;
        float volume = SoundSettings.MusicVolume;
        bool musicOn = volume > 0f;

        nightFade = Mathf.MoveTowards(nightFade, IsNight() ? nightVolume : 1f, step);

        minigameFade = Mathf.MoveTowards(minigameFade, inMinigame && musicOn ? 1f : 0f, step);
        if (minigame.isPlaying)
        {
            if (inMinigame) minigame.volume = minigameFade * minigameTrack.volume * volume;
            else if (minigameFade <= 0f) minigame.Stop();
            else if (inMinigameScene) minigame.volume = Mathf.Min(minigame.volume, minigameFade);
            else minigame.volume = leaveVolume * minigameFade;
        }

        UpdateCalm(musicOn && !inMinigameScene, step);
    }

    private void UpdateCalm(bool wanted, float step)
    {
        calmFade = Mathf.MoveTowards(calmFade, wanted ? 1f : 0f, step);

        // Helemaal weggefaded: pauzeren, zodat het nummer straks verdergaat waar het was
        if (!wanted && calmFade <= 0f && calm.isPlaying)
        {
            calm.Pause();
            calmPaused = true;
        }

        if (!wanted) { SetCalmVolume(); return; }

        if (calmPaused)
        {
            calm.UnPause();
            calmPaused = false;
        }
        else if (!calm.isPlaying)
        {
            silence -= Time.unscaledDeltaTime;
            if (silence <= 0f) PlayNext();
        }

        SetCalmVolume();
    }

    private void SetCalmVolume()
    {
        if (calmTrack == null || calm.clip == null) return;

        float start = Mathf.Clamp01(calm.time / Mathf.Max(0.01f, trackFadeIn));
        float end = Mathf.Clamp01((calm.clip.length - calm.time) / Mathf.Max(0.01f, trackFadeOut));
        calm.volume = calmTrack.volume * SoundSettings.MusicVolume * calmFade * nightFade * start * end;
    }

    private void PlayNext()
    {
        silence = Random.Range(minSilence, maxSilence); // alvast voor na dit nummer
        if (tracks == null || tracks.Length == 0) return;

        if (queue.Count == 0) Shuffle();

        int next = queue[0];
        queue.RemoveAt(0);
        PlayerPrefs.SetInt(LastTrackKey, next);

        calmTrack = tracks[next];
        calm.clip = calmTrack.clip;
        calm.volume = 0f;
        if (calm.clip != null) calm.Play();
    }

    private void Shuffle()
    {
        for (int i = 0; i < tracks.Length; i++) queue.Insert(Random.Range(0, queue.Count + 1), i);

        // Niet beginnen met het nummer dat net geweest is (ook niet na opnieuw opstarten)
        if (queue.Count > 1 && queue[0] == PlayerPrefs.GetInt(LastTrackKey, -1))
        {
            int other = Random.Range(1, queue.Count);
            (queue[0], queue[other]) = (queue[other], queue[0]);
        }
    }

    private static bool IsNight()
    {
        DayManager day = DayManager.Instance;
        return day != null && day.nightTransition != null && day.nightTransition.IsPlaying;
    }
}
