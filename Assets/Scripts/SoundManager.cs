using System;
using System.Collections;
using UnityEngine;

// Alle geluidseffecten van het spel op één plek. Staat in de FarmScene en blijft tussen scenes bestaan.
// Per geluid kun je in de Inspector de bestanden en het volume kiezen. Meer bestanden = afwisselen. Leeg = stil.
//
// Afspelen vanuit een script:
//   SoundManager.Play(s => s.buy);
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance;

    [Header("Boerderij")]
    public RandomSound plantSeed;
    public RandomSound water;
    [Tooltip("Wortel en aardappel")] public RandomSound harvestRoots;
    [Tooltip("Tomaat en druif")] public RandomSound harvestSoft;
    [Tooltip("Tarwe en mais, zonder zeis")] public RandomSound harvestGrain;
    public RandomSound scythe;
    public RandomSound pickUpDeadPlant;
    public RandomSound dropInTrashcan;
    public RandomSound dropInComposter;
    [Tooltip("De speler tikt op de kattenwolk")] public RandomSound catCloud;

    [Header("Geld")]
    [Tooltip("Geld verdienen en zaadjes kopen")] public RandomSound coins;
    [Tooltip("Shiny plant geoogst, in plaats van Coins")] public RandomSound shinyHarvest;
    [Tooltip("Alles wat je maar één keer koopt, en de talismannen")] public RandomSound buy;

    [Header("Schuur en winkel")]
    public RandomSound chicken;
    public RandomSound pickUpEgg;
    public RandomSound feedMachine;
    public RandomSound cleanUpTrash;
    public RandomSound barnDoor;
    public RandomSound carHorn;

    [Header("Menu en trofee")]
    public RandomSound button;
    public RandomSound trophy;

    [Header("Minigames")]
    public RandomSound shopkeeperHappy;
    public RandomSound shopkeeperAngry;
    public RandomSound catPet;
    public RandomSound catHappy;
    public RandomSound catAngry;
    public RandomSound typeDigit;
    public RandomSound signature;

    [Header("Nacht")]
    public RandomSound owl;
    [Tooltip("Rustige nacht: willekeurig één van deze, of geen krekels")] public RandomSound crickets;
    public RandomSound rain;
    public RandomSound thunder;
    [Tooltip("De ufo schiet voorbij")] public RandomSound ufo;
    [Tooltip("De speler tikt op de ufo")] public RandomSound alien;
    [Tooltip("Ufofeest na een graancirkel, deze klinken door elkaar")] public RandomSound ufoParty;
    [Tooltip("Zoveel zachter is de regen als het ook onweert")]
    [Range(0f, 1f)] public float rainDuringThunder = 0.67f;

    [Header("Echte graancirkels")]
    [Tooltip("Het moederschip schuift over het scherm")] public RandomSound mothership;
    [Tooltip("De speler tikt op het moederschip")] public RandomSound mothershipAlien;
    [Tooltip("Muziekje bij de dansende ufo's")] public RandomSound ufoDance;
    [Tooltip("De straal die de auto optilt")] public RandomSound ufoBeam;

    [Header("Nacht: wanneer (seconden na End day)")]
    public float owlDelay = 0.3f;
    public float weatherDelay = 1.1f; // krekels en regen, die komen langzaam op
    public float thunderDelay = 1.9f;

    [Header("Nieuwe dag (als het beeld weer omlaag gaat)")]
    public RandomSound morning;
    public RandomSound morningAfterRain;
    public RandomSound morningAfterStorm;

    private AudioSource source;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;

        ApplyVolume();
    }

    // Geldt ook meteen voor geluiden die nu nog klinken
    public void ApplyVolume()
    {
        source.volume = SoundSettings.EffectsVolume;
    }

    public static void Play(Func<SoundManager, RandomSound> choose, float volume = 1f)
    {
        if (Instance != null) Play(choose(Instance), volume);
    }

    public static void Play(RandomSound sound, float volume = 1f)
    {
        if (Instance == null || sound == null) return;
        sound.Play(Instance.source, volume);
    }

    // Een geluid iets later afspelen, bv. het muntje na het oprapen van een ei
    public static void PlayAfter(float seconds, Func<SoundManager, RandomSound> choose)
    {
        if (Instance != null) Instance.StartCoroutine(Instance.Later(seconds, choose(Instance)));
    }

    private IEnumerator Later(float seconds, RandomSound sound)
    {
        yield return new WaitForSeconds(seconds);
        Play(sound);
    }

    // De stem van de winkelier. De dag nadat hij in een ufo gezien is (ShopkeeperShow) giechelt hij als een alien.
    public static void PlayShopkeeper(bool happy)
    {
        if (StrangeDay.IsNow(StrangeDay.Shopkeeper)) Play(s => s.alien);
        else if (happy) Play(s => s.shopkeeperHappy);
        else Play(s => s.shopkeeperAngry);
    }

    public static void PlayHarvest(string seedType)
    {
        switch (seedType)
        {
            case "carrot":
            case "potato":
                Play(s => s.harvestRoots);
                break;
            case "tomato":
            case "grape":
                Play(s => s.harvestSoft);
                break;
            case "wheat":
            case "corn":
                Play(s => s.harvestGrain);
                break;
        }
    }

    // Het geluid bij het opvliegende muntje
    public static RandomSound EarnSound(bool shiny)
    {
        if (Instance == null) return null;
        return shiny ? Instance.shinyHarvest : Instance.coins;
    }

    // ================= NACHT =================

    // Eerst de uil, dan het weer van die nacht, en bij het terugkomen de ochtend
    public void PlayNight(NightTransition night, bool isRaining, bool isStorming)
    {
        StartCoroutine(NightRoutine(night, isRaining, isStorming));
    }

    private IEnumerator NightRoutine(NightTransition night, bool isRaining, bool isStorming)
    {
        if (night.IntroDuration > 0f) yield return new WaitForSeconds(night.IntroDuration);

        StartCoroutine(Later(owlDelay, owl));
        if (isStorming) StartCoroutine(Later(thunderDelay, thunder));

        yield return new WaitForSeconds(weatherDelay);

        if (isRaining) Play(rain, isStorming ? rainDuringThunder : 1f);
        else if (!isStorming && UnityEngine.Random.Range(0, crickets.clips.Length + 1) > 0) Play(crickets); // soms alleen de uil

        yield return new WaitUntil(() => night == null || night.IsMovingDown || !night.IsPlaying);

        if (isStorming) Play(morningAfterStorm);
        else if (isRaining) Play(morningAfterRain);
        else Play(morning);
    }
}
