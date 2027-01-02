using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Easter egg in de nacht: heel soms schiet er een ufo voorbij.
// Of altijd, als de speler in één nacht vaak genoeg op de maan tikt (MoonButton, onzichtbaar).
// Wie op de ufo weet te tikken hoort de alien.
// Staat op NightSky, die elke nacht aan- en weer uitgaat.
public class Ufo : MonoBehaviour, IPointerDownHandler
{
    [Header("Hoe vaak?")]
    [Range(0f, 1f), Tooltip("0.02 = 1 op de 50 nachten. Zet hem even op 1 om te testen.")]
    public float chancePerNight = 0.02f;
    public int moonTaps = 5;

    [Header("Vlucht")]
    public float flightDuration = 1.3f;
    [Tooltip("Zo snel wisselen de twee plaatjes (seconden)")]
    public float frameTime = 0.07f;
    [Tooltip("Hoogte in beeld: 0 = onderkant van het scherm, 1 = bovenkant (min, max)")]
    public Vector2 heightOnScreen = new Vector2(0.62f, 0.9f);
    public float climb = 180f;  // zoveel hoger komt hij aan de andere kant aan
    public float wobble = 18f;
    public float tilt = 10f;

    [Header("Onderdelen")]
    public Image ufoImage;      // staat in NightView, achter de tekst
    public Sprite[] frames;
    public Button moonButton;
    public NightTransition nightTransition;

    public bool IsFlying { get; private set; }

    public bool WasTapped { get; private set; } // afgelopen nacht, voor de hint van CropCircles

    private int taps;
    private bool greeted;

    private void Awake()
    {
        moonButton.onClick.AddListener(OnMoonTapped);
    }

    // Elke nacht opnieuw
    private void OnEnable()
    {
        taps = 0;
        IsFlying = false;
        ufoImage.enabled = false;
        WasTapped = false;

        if (IsParty) return; // dan vliegen er al genoeg
        if (Random.value < chancePerNight) StartCoroutine(FlyByItself());
    }

    private void OnDisable()
    {
        IsFlying = false;
    }

    private bool IsParty => nightTransition.cropCircles.Tonight != null;

    private void OnMoonTapped()
    {
        if (IsParty) return;

        taps++;
        if (taps != moonTaps) return;

        // Recht voor de maan langs
        RectTransform view = nightTransition.nightView;
        RectTransform moon = (RectTransform)moonButton.transform;
        StartCoroutine(Fly(view.InverseTransformPoint(moon.TransformPoint(moon.rect.center)).y));
    }

    // PointerDown en niet Click: voor een klik moet hij bij het loslaten nog onder je vinger zijn, daar is hij te snel voor
    public void OnPointerDown(PointerEventData eventData)
    {
        if (greeted || eventData.pointerCurrentRaycast.gameObject != ufoImage.gameObject) return;

        greeted = true; // één keer per vlucht
        WasTapped = true;
        SoundManager.Play(s => s.alien);
    }

    private IEnumerator FlyByItself()
    {
        yield return new WaitUntil(() => nightTransition.IsPlaying && !nightTransition.IsMovingUp);
        yield return new WaitForSeconds(Random.Range(0.3f, 0.9f));

        Rect view = nightTransition.nightView.rect;
        float height = Mathf.Lerp(view.yMin, view.yMax, Random.Range(heightOnScreen.x, heightOnScreen.y));
        yield return Fly(height);
    }

    // middleY: hoogte halverwege het scherm
    private IEnumerator Fly(float middleY)
    {
        // Wachten tot de nachtlucht stilstaat, en nooit twee ufo's tegelijk
        while (IsFlying || nightTransition.IsMovingUp) yield return null;
        IsFlying = true;
        greeted = false;
        SoundManager.Play(s => s.ufo);

        RectTransform ufo = ufoImage.rectTransform;
        float edge = (nightTransition.nightView.rect.width + ufo.rect.width) / 2f + 20f;
        float direction = Random.value < 0.5f ? -1f : 1f;

        for (float time = 0f; time < flightDuration; time += Mathf.Min(Time.deltaTime, 0.05f))
        {
            // Van -1 naar 1: schiet het beeld in, houdt in het midden even in en is weer weg
            float t = time / flightDuration * 2f - 1f;
            float path = 0.4f * t + 0.6f * t * t * t;

            float x = direction * path * edge;
            float y = middleY + path * climb / 2f + Mathf.Sin(time * 14f) * wobble;
            ufo.localPosition = new Vector3(x, y, 0f);
            ufo.localRotation = Quaternion.Euler(0f, 0f, direction * tilt * path * path - direction * 3f);
            ufoImage.sprite = frames[(int)(time / frameTime) % frames.Length];
            ufoImage.enabled = true;

            yield return null;
        }

        ufoImage.enabled = false;
        IsFlying = false;
    }
}
