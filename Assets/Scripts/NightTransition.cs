using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

// End day: de camera beweegt omhoog, van de boerderij naar de nachtlucht, en daarna weer terug.
// De nachtlucht (NightSky) hangt in de GameCanvas precies één scherm boven de boerderij.
public class NightTransition : MonoBehaviour
{
    [Header("Tijden (seconden)")]
    public float panDuration = 1.5f;  // omhoog, en daarna even lang weer omlaag
    public float holdDuration = 2.5f; // zo lang blijft de nachtlucht met de tekst staan

    [Header("Kleur")]
    public Color skyColor = new Color32(29, 35, 115, 255); // zelfde kleur als de onderkant van de nachtachtergrond
    [Range(0f, 1f)] public float dusk = 0.35f;             // hoe donker de boerderij wordt tijdens het bewegen

    [Header("Tekst")]
    public TextMeshProUGUI dayText;
    public TextMeshProUGUI profitSummary;
    public TextMeshProUGUI highscoreText;

    [Header("Onderdelen")]
    public Image tapBlocker;      // ligt over de boerderij: wordt donker en houdt alle tikken tegen
    public Image softEdge;        // zachte overgang tussen de boerderij en de lucht
    public Image sky;             // egale kleur achter de nachtachtergrond
    public Image nightBackground; // de tekening, altijd over de hele breedte en tegen de bovenkant

    private enum Phase { Farm, Up, Night, Down }
    private Phase phase = Phase.Farm;

    public bool IsPlaying => phase != Phase.Farm;
    public bool IsMovingUp => phase == Phase.Up;

    // 0 = geldbordje gewoon zichtbaar, 1 = weg. Verdwijnt in het eerste stukje van de beweging.
    public float HudFade { get; private set; }

    private Canvas canvas;
    private Transform cam;
    private Vector3 farmPosition;
    private Vector3 nightPosition;
    private int oldFrameRate;

    private void Awake()
    {
        canvas = GetComponentInParent<Canvas>().rootCanvas;

        // Een andere tekening met een andere vorm past zo vanzelf
        Rect drawing = nightBackground.sprite.rect;
        nightBackground.GetComponent<AspectRatioFitter>().aspectRatio = drawing.width / drawing.height;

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
        canvas.renderMode = RenderMode.WorldSpace;
        ShowSky(true);
        nightPosition = farmPosition;
        nightPosition.y = sky.rectTransform.TransformPoint(sky.rectTransform.rect.center).y;
        Move(0f);
        yield return null; // het opslaan van de avond valt zo niet in de beweging

        yield return Pan(0f, 1f);

        phase = Phase.Night;
        yield return new WaitForSeconds(holdDuration);

        phase = Phase.Down;
        yield return Pan(1f, 0f);

        BackToFarm();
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

        tapBlocker.color = WithAlpha(dusk * Mathf.SmoothStep(0f, 1f, t * 2f));
        softEdge.color = WithAlpha(Mathf.SmoothStep(0f, 1f, t * 4f));
        HudFade = Mathf.SmoothStep(0f, 1f, t * 4f);
    }

    private Color WithAlpha(float alpha) => new Color(skyColor.r, skyColor.g, skyColor.b, alpha);

    private void ShowSky(bool show)
    {
        sky.color = skyColor;
        sky.gameObject.SetActive(show);
        softEdge.gameObject.SetActive(show);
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
