using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Aandenken: een klein ufootje, half achter de schuur geparkeerd. Verschijnt als alle vier de echte graancirkels gezien zijn.
// Hij staat stil tot je hem aantikt. Dan giechelt hij, gaan zijn lampjes draaien en is de komende nacht een ufofeest
// in een willekeurige kleur. Dat kan één keer per dag, en de dag erna staat hij weer stil.
public class UfoSouvenir : MonoBehaviour, IPointerDownHandler
{
    public Image image;
    public Sprite[] frames;
    [Tooltip("Lampjes wisselen (seconden)")]
    public float frameTime = 0.25f;
    public CropCircles cropCircles;
    public NightTransition nightTransition;

    [Header("Testen (werkt alleen in de Unity editor)")]
    public bool showNow = false;

    private const string TappedDayKey = "souvenir_tapped_day";

    // dag: de dag die net voorbij is
    public static bool WasTappedOn(int day) => PlayerPrefs.GetInt(TappedDayKey, -1) == day;

    private int shownDay = -1;
    private bool awake;

    private void Update()
    {
        // Nieuwe dag: pas wisselen als de boerderij uit beeld is
        int today = DayManager.Instance.currentDay;
        if (shownDay != today && !nightTransition.IsMovingUp)
        {
            shownDay = today;
            awake = WasTappedOn(today);

            bool visible = cropCircles.HasSeenAllShows;
#if UNITY_EDITOR
            visible |= showNow;
#endif
            image.enabled = visible;
        }

        image.sprite = awake ? frames[(int)(Time.time / frameTime) % frames.Length] : frames[0];
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (awake || nightTransition.IsPlaying || SceneTransition.IsBusy) return;

        awake = true;
        PlayerPrefs.SetInt(TappedDayKey, shownDay);
        SoundManager.Play(s => s.alien);
    }
}
