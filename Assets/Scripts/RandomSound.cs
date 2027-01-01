using UnityEngine;

// Een lijstje geluiden waarvan er steeds één willekeurig wordt afgespeeld, nooit twee keer achter elkaar hetzelfde.
// Gebruik in een script:
//   public RandomSound catPet;            → verschijnt als uitklapmenu in de Inspector (zie SoundManager)
//   SoundManager.Play(s => s.catPet);     → speelt er één af (doet niets als de lijst leeg is)

[System.Serializable]
public class RandomSound
{
    public AudioClip[] clips;
    [Range(0f, 1f)] public float volume = 1f;

    private AudioClip lastClip;

    public void Play(AudioSource source, float volumeScale = 1f)
    {
        AudioClip clip = Pick();
        if (clip == null || source == null) return;

        lastClip = clip;
        source.PlayOneShot(clip, volume * volumeScale);
    }

    // Kiest uit alle ingevulde geluiden, behalve het vorige (tenzij er maar één is)
    private AudioClip Pick()
    {
        if (clips == null) return null;

        AudioClip choice = null;
        int count = 0;

        foreach (AudioClip clip in clips)
        {
            if (clip == null || clip == lastClip) continue;

            count++;
            if (Random.Range(0, count) == 0) choice = clip;
        }

        return choice != null ? choice : (System.Array.IndexOf(clips, lastClip) >= 0 ? lastClip : null);
    }
}
