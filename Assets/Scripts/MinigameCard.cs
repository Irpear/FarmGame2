using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// De teksten en het plaatje van één minigame, in te vullen op de MinigameController.
[Serializable]
public class MinigameInfo
{
    public string title;
    [TextArea(2, 3)] public string shopkeeperLine; // tekstballon
    [TextArea(4, 8)] public string steps;          // uitleg, eerste keer en via de ?-knop
    public Sprite picture;
    public string difficultyLabel;                 // bv. "Time"
    public string difficultyFormat = "{0}";        // {0} = het getal, bv. "{0} sec"
}

// Opdrachtkaart die vóór elke minigame verschijnt.
// - Alleen de startknop start het spel, en pas na 'inputDelay' (tegen per ongeluk dubbel tikken).
// - De uitleg staat er de eerste keer bij, daarna klapt de speler hem open met de ?-knop.
// - Na Start volgt 3-2-1 en dan pas begint de minigame (en dus de tijd).
public class MinigameCard : MonoBehaviour
{
    [Header("Onderdelen")]
    public RectTransform card;          // wordt hoger/lager als de uitleg open/dicht gaat
    public CanvasGroup cardGroup;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI shopkeeperText;
    public Image picture;
    public TextMeshProUGUI stepsText;
    public CanvasGroup stepsGroup;
    public TextMeshProUGUI difficultyLabel;
    public TextMeshProUGUI difficultyValue;
    public TextMeshProUGUI streakValue;
    public TextMeshProUGUI rewardValue;
    public Button startButton;
    public Button helpButton;

    [Header("Formaat")]
    public float heightWithSteps = 1250f;
    public float heightWithoutSteps = 980f;

    [Header("Timing (seconden)")]
    public float inputDelay = 0.5f;     // zo lang doen de knoppen nog niets
    public float popDuration = 0.35f;
    public float resizeDuration = 0.2f;

    [Header("Aftellen")]
    public Image countdownImage;
    public Sprite[] countdownSprites;   // 3, 2, 1. Leeg laten = niet aftellen
    public float countdownStep = 0.6f;  // seconden per cijfer

    public event Action Started; // de speler drukt op Start, het aftellen begint

    private Action onStart;
    private Coroutine resizing;
    private bool stepsOpen;
    private bool started;

    private void Awake()
    {
        startButton.onClick.AddListener(OnStartClicked);
        helpButton.onClick.AddListener(OnHelpClicked);
        countdownImage.gameObject.SetActive(false);
    }

    public void Show(MinigameInfo info, float difficulty, int streak, bool showSteps, Action startMinigame)
    {
        onStart = startMinigame;
        started = false;

        titleText.text = info.title;
        shopkeeperText.text = info.shopkeeperLine;
        stepsText.text = info.steps;
        picture.sprite = info.picture;
        difficultyLabel.text = info.difficultyLabel;
        difficultyValue.text = string.Format(info.difficultyFormat, difficulty);
        streakValue.text = streak.ToString();

        SetStepsAmount(showSteps ? 1f : 0f);
        stepsOpen = showSteps;

        gameObject.SetActive(true);
        StartCoroutine(PopIn());
    }

    public void SetReward(int coins)
    {
        rewardValue.text = coins.ToString();
    }

    private IEnumerator PopIn()
    {
        cardGroup.blocksRaycasts = false; // tikken doet nog niets
        cardGroup.alpha = 0f;

        float elapsed = 0f;
        float total = Mathf.Max(popDuration, inputDelay);
        while (elapsed < total)
        {
            yield return null;
            // Begrensd, want de eerste frame na het laden van de scene duurt vaak lang
            elapsed += Mathf.Min(Time.deltaTime, 0.05f);

            float t = popDuration > 0f ? Mathf.Clamp01(elapsed / popDuration) : 1f;
            cardGroup.alpha = Mathf.Clamp01(t * 2f);
            card.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, Overshoot(t));
        }

        cardGroup.blocksRaycasts = true;
    }

    private void OnHelpClicked()
    {
        if (started) return;

        SoundManager.Play(s => s.button);
        stepsOpen = !stepsOpen;
        if (resizing != null) StopCoroutine(resizing);
        resizing = StartCoroutine(ResizeCard(stepsOpen ? 1f : 0f));
    }

    private IEnumerator ResizeCard(float target)
    {
        float from = stepsGroup.alpha;
        for (float elapsed = 0f; elapsed < resizeDuration; elapsed += Time.deltaTime)
        {
            SetStepsAmount(Mathf.SmoothStep(from, target, elapsed / resizeDuration));
            yield return null;
        }
        SetStepsAmount(target);
    }

    // 0 = uitleg dicht, 1 = uitleg open
    private void SetStepsAmount(float amount)
    {
        stepsGroup.alpha = amount;
        card.sizeDelta = new Vector2(card.sizeDelta.x, Mathf.Lerp(heightWithoutSteps, heightWithSteps, amount));
    }

    private void OnStartClicked()
    {
        if (started) return;
        started = true;
        SoundManager.Play(s => s.button);
        StartCoroutine(CountDownAndStart());
    }

    private IEnumerator CountDownAndStart()
    {
        Started?.Invoke();
        cardGroup.blocksRaycasts = false;

        for (float elapsed = 0f; elapsed < 0.15f; elapsed += Time.deltaTime)
        {
            float t = elapsed / 0.15f;
            cardGroup.alpha = 1f - t;
            card.localScale = Vector3.one * Mathf.Lerp(1f, 0.9f, t);
            yield return null;
        }
        cardGroup.alpha = 0f;

        foreach (Sprite number in countdownSprites)
        {
            countdownImage.sprite = number;
            countdownImage.gameObject.SetActive(true);

            for (float elapsed = 0f; elapsed < countdownStep; elapsed += Time.deltaTime)
            {
                float pop = Mathf.Clamp01(elapsed / Mathf.Min(0.25f, countdownStep));
                countdownImage.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, Overshoot(pop));
                yield return null;
            }
        }

        onStart?.Invoke();
        gameObject.SetActive(false);
    }

    // Loopt van 0 naar 1 en schiet onderweg iets door, voor een verend effect
    private static float Overshoot(float t)
    {
        const float s = 1.70158f;
        t -= 1f;
        return t * t * ((s + 1f) * t + s) + 1f;
    }
}
