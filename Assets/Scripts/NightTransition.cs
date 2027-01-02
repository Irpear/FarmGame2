using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

// End day: de camera beweegt omhoog, van de boerderij naar de nachtlucht, en daarna weer terug.
// Boven de boerderij hangt eerst de schemering (NightEdge), en daarboven de nachtlucht (NightSky).
public class NightTransition : MonoBehaviour
{
    [Header("Tijden (seconden)")]
    public float panDuration = 1.9f;  // omhoog, en daarna even lang weer omlaag
    public float holdDuration = 2.5f; // zo lang blijft de nachtlucht met de tekst staan

    [Header("Tekst")]
    public TextMeshProUGUI dayText;
    public TextMeshProUGUI profitSummary;
    public TextMeshProUGUI highscoreText;

    [Header("Onderdelen")]
    public Image tapBlocker;      // onzichtbaar, houdt 's nachts alle tikken op de boerderij tegen
    public Image nightSky;        // de tekening van de nacht
    public Image twilight;        // loopt van de daglucht naar de nacht (NightEdge.png)
    [Range(0f, 0.9f)] public float twilightOverlap = 0.267f; // welk deel daarvan over de nachttekening heen vervaagt
    public SpriteRenderer farmBackground;
    public RectTransform nightView; // het stuk dat je 's nachts ziet, de tekst staat hierin
    public Ufo ufo;
    public CropCircles cropCircles; // na een graancirkel is er een show

    private enum Phase { Farm, Up, Night, Down }
    private Phase phase = Phase.Farm;

    public bool IsPlaying => phase != Phase.Farm;
    public bool IsMovingUp => phase == Phase.Up;
    public bool IsMovingDown => phase == Phase.Down;

    // 0 = geldbordje gewoon zichtbaar, 1 = weg. Verdwijnt in het eerste stukje van de beweging.
    public float HudFade { get; private set; }

    // 0 = boerderij in beeld, 1 = nachtlucht in beeld
    public float Progress { get; private set; }

    // Zo lang blijft de camera vannacht eerst nog op de boerderij (ontvoering), anders 0
    public float IntroDuration => cropCircles.Tonight != null ? cropCircles.Tonight.IntroDuration : 0f;

    // Trillen als het moederschip overkomt. Alleen omlaag, anders zie je de bovenrand van de nachttekening.
    public float Shake { get; set; }

    private Canvas canvas;
    private Transform cam;
    private Vector3 farmPosition;
    private Vector3 nightPosition;
    private int oldFrameRate;

    private void Awake()
    {
        canvas = GetComponentInParent<Canvas>().rootCanvas;

        ShowSky(false);
        tapBlocker.color = Color.clear;
        tapBlocker.raycastTarget = false;
    }

    public void ShowSummary(int day, int coins, int highscore, bool newHighscore)
    {
        dayText.text = $"Day {day}";
        profitSummary.text = coins == 1 ? "You earned 1 coin today" : $"You earned {coins} coins today";
        highscoreText.text = newHighscore ? "New highscore!" : $"Highscore: {highscore}";
    }

    public void PlayTransition()
    {
        if (IsPlaying) return;
        StartCoroutine(NightCoroutine());
    }

    private IEnumerator NightCoroutine()
    {
        phase = Phase.Up;
        tapBlocker.raycastTarget = true;
        oldFrameRate = Application.targetFrameRate;
        Application.targetFrameRate = 60; // telefoons staan standaard vaak op 30, dat hapert bij bewegen

        // De canvas staat normaal vast aan de camera. Nu even niet, anders beweegt hij met de camera mee.
        cam = canvas.worldCamera.transform;
        farmPosition = cam.position;
        FitSky();
        canvas.renderMode = RenderMode.WorldSpace;
        ShowSky(true);
        nightPosition = farmPosition;
        nightPosition.y = nightView.TransformPoint(nightView.rect.center).y;
        Move(0f);

        NightShow show = cropCircles.Tonight;
        if (show != null) show.Begin(cropCircles.TonightColor, canvas.worldCamera);

        yield return null; // het opslaan van de avond valt zo niet in de beweging

        if (IntroDuration > 0f) yield return new WaitForSeconds(IntroDuration);

        yield return Pan(0f, 1f);

        phase = Phase.Night;
        yield return new WaitForSeconds(show != null ? show.duration : holdDuration);
        while (ufo != null && ufo.IsFlying) yield return null; // eerst de ufo voorbij laten gaan

        phase = Phase.Down;
        yield return Pan(1f, 0f);

        if (show != null) show.End();
        BackToFarm();
    }

    private void Update()
    {
        if (phase == Phase.Night)
            cam.position = nightPosition + Vector3.down * (Shake * canvas.transform.lossyScale.y);
    }

    private IEnumerator Pan(float from, float to)
    {
        float time = 0f;
        while (time < panDuration)
        {
            // Een beeldje dat te lang duurt geeft zo geen sprong
            time += Mathf.Min(Time.deltaTime, 0.05f);
            Move(Mathf.Lerp(from, to, time / panDuration));
            yield return null;
        }
        Move(to);
    }

    // t: 0 = boerderij, 1 = nachtlucht
    private void Move(float t)
    {
        float smooth = t * t * t * (t * (t * 6f - 15f) + 10f); // rustig op gang en rustig tot stilstand
        cam.position = Vector3.LerpUnclamped(farmPosition, nightPosition, smooth);
        Progress = t;
        HudFade = Mathf.SmoothStep(0f, 1f, t * 4f);
    }

    // Zet de schemering precies op de bovenrand van de boerderij, en de nachttekening daar weer boven.
    // Alles is even breed als de achtergrond van de boerderij en past zo op elk scherm.
    private void FitSky()
    {
        Transform space = canvas.transform;
        Vector2 screen = ((RectTransform)space).rect.size;
        Vector3 farmLeft = space.InverseTransformPoint(farmBackground.bounds.min);
        Vector3 farmRight = space.InverseTransformPoint(farmBackground.bounds.max);
        float width = farmRight.x - farmLeft.x;
        float aboveScreen = farmRight.y - ((RectTransform)space).rect.yMax; // op brede schermen steekt de boerderij uit

        Vector2 edge = twilight.sprite.rect.size;
        Vector2 edgeSize = edge * (width / edge.x);
        twilight.rectTransform.sizeDelta = edgeSize;
        twilight.rectTransform.anchoredPosition = new Vector2(0f, aboveScreen - 1f); // 1 overlap, dan nooit een kiertje

        Vector2 drawing = nightSky.sprite.rect.size;
        nightSky.rectTransform.sizeDelta = drawing * Mathf.Max(width / drawing.x, screen.y / drawing.y);
        nightSky.rectTransform.anchoredPosition = new Vector2(0f, aboveScreen + edgeSize.y * (1f - twilightOverlap));

        nightView.sizeDelta = screen;
    }

    private void ShowSky(bool show)
    {
        nightSky.gameObject.SetActive(show);
        twilight.gameObject.SetActive(show);
    }

    private void BackToFarm()
    {
        cam.position = farmPosition;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        ShowSky(false);
        tapBlocker.raycastTarget = false;
        HudFade = 0f;
        Application.targetFrameRate = oldFrameRate;
        phase = Phase.Farm;
    }
}
