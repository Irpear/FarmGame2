using UnityEngine;

// De geluidsinstellingen van de speler (de schuifjes in het instellingenscherm).
// Worden onthouden in PlayerPrefs, ook na opnieuw beginnen.
public static class SoundSettings
{
    private const float DefaultVolume = 0.65f;

    // Stand van de schuifjes: 0 = stil, 1 = hardst
    public static float Music { get; private set; } = PlayerPrefs.GetFloat("volume_music", DefaultVolume);
    public static float Effects { get; private set; } = PlayerPrefs.GetFloat("volume_effects", DefaultVolume);

    // Het echte volume. Niet recht evenredig met het schuifje, want dan gebeurt er in de bovenste helft bijna niets.
    public static float MusicVolume => Mathf.Pow(Music, 1.5f);
    public static float EffectsVolume => Mathf.Pow(Effects, 1.5f);

    public static void SetMusic(float value)
    {
        Music = Mathf.Clamp01(value);
    }

    public static void SetEffects(float value)
    {
        Effects = Mathf.Clamp01(value);
        if (SoundManager.Instance != null) SoundManager.Instance.ApplyVolume();
    }

    public static void Save()
    {
        PlayerPrefs.SetFloat("volume_music", Music);
        PlayerPrefs.SetFloat("volume_effects", Effects);
        PlayerPrefs.Save();
    }
}
