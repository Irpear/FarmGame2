using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Het tandwiel in de winkel. Een tik laat het instellingenscherm van onderaf omhoogkomen.
// Sluiten kan met het kruisje of door ernaast te tikken.
//
// Nieuwe instelling toevoegen: zet hem in de scene onder SettingsPanel (maak het paneel zo nodig hoger,
// de rand rekt netjes mee) en koppel hem hieronder in Awake.
public class SettingsMenu : MonoBehaviour
{
    [Header("Openen en sluiten")]
    public Button gearButton;
    public Button closeButton;
    public Button outsideButton;      // schermvullend en donker: ernaast tikken sluit het scherm
    public RectTransform panel;
    public float slideDuration = 0.3f;

    [Header("Draaitje van het tandwiel")]
    [Tooltip("45 graden is precies een tand verder (8 tanden). Bij het sluiten draait hij weer terug.")]
    public float gearTurnDegrees = 45f;
    public float gearTurnDuration = 0.3f;
    [Tooltip("Zo lang wacht het scherm met omhoogkomen, zodat je het tandwiel ziet draaien.")]
    public float waitForGear = 0.15f;

    [Header("Instellingen")]
    public Slider musicSlider;
    public Slider effectsSlider;

    private CanvasGroup outsideGroup;
    private float shownY;
    private float HiddenY => shownY - (((RectTransform)transform).rect.height + panel.rect.height) / 2f - 50f;
    private bool open;
    private bool effectsChanged;
    private Coroutine sliding;
    private Quaternion gearStart;
    private float gearTurn; // 0 = ligt stil, 1 = helemaal gedraaid

    private void Awake()
    {
        shownY = panel.anchoredPosition.y;
        gearStart = gearButton.transform.localRotation;
        outsideGroup = outsideButton.GetComponent<CanvasGroup>();

        musicSlider.SetValueWithoutNotify(SoundSettings.Music);
        effectsSlider.SetValueWithoutNotify(SoundSettings.Effects);

        gearButton.onClick.AddListener(() => SetOpen(true));
        closeButton.onClick.AddListener(() => SetOpen(false));
        outsideButton.onClick.AddListener(() => SetOpen(false));
        musicSlider.onValueChanged.AddListener(OnMusicChanged);
        effectsSlider.onValueChanged.AddListener(OnEffectsChanged);
    }

    private void OnEnable()
    {
        panel.gameObject.SetActive(false);
        outsideButton.gameObject.SetActive(false);
        TurnGear(0f);
    }

    // Naar een andere scene terwijl het scherm nog open is
    private void OnDisable()
    {
        if (open) SoundSettings.Save();
        open = false;
        sliding = null;
    }

    private void Update()
    {
        float gearTarget = open ? 1f : 0f;
        if (gearTurn != gearTarget)
            TurnGear(Mathf.MoveTowards(gearTurn, gearTarget, Mathf.Min(Time.deltaTime, 0.05f) / Mathf.Max(gearTurnDuration, 0.01f)));

        // Schuifje losgelaten: even laten horen hoe hard de geluiden nu zijn
        if (effectsChanged && !Input.GetMouseButton(0))
        {
            effectsChanged = false;
            SoundManager.Play(s => s.coins);
        }
    }

    private void SetOpen(bool value)
    {
        if (open == value) return;
        open = value;

        SoundManager.Play(s => s.button);
        if (!open) SoundSettings.Save();

        if (sliding != null) StopCoroutine(sliding);
        sliding = StartCoroutine(Slide());
    }

    private IEnumerator Slide()
    {
        bool fromStart = !panel.gameObject.activeSelf;
        if (fromStart) Place(0f);
        panel.gameObject.SetActive(true);
        outsideButton.gameObject.SetActive(true);
        outsideGroup.blocksRaycasts = open; // tijdens het dichtgaan kan de speler alweer verder

        // Het donkere vlak staat al aan (nog onzichtbaar), dus tijdens het wachten kun je nergens anders op tikken
        if (fromStart && open) yield return new WaitForSeconds(waitForGear);

        float from = outsideGroup.alpha;
        float to = open ? 1f : 0f;

        for (float time = 0f; time < slideDuration; time += Mathf.Min(Time.deltaTime, 0.05f))
        {
            Place(Mathf.SmoothStep(from, to, time / slideDuration));
            yield return null;
        }

        Place(to);
        panel.gameObject.SetActive(open);
        outsideButton.gameObject.SetActive(open);
        sliding = null;
    }

    // 0 = onder het scherm, 1 = op zijn plek
    private void Place(float amount)
    {
        panel.anchoredPosition = new Vector2(panel.anchoredPosition.x, Mathf.Lerp(HiddenY, shownY, amount));
        outsideGroup.alpha = amount;
    }

    private void TurnGear(float amount)
    {
        gearTurn = amount;
        gearButton.transform.localRotation = gearStart * Quaternion.Euler(0f, 0f, -gearTurnDegrees * Mathf.SmoothStep(0f, 1f, amount));
    }

    private void OnMusicChanged(float value)
    {
        SoundSettings.SetMusic(value);
        MusicPlayer.SkipSilence();
    }

    private void OnEffectsChanged(float value)
    {
        SoundSettings.SetEffects(value);
        effectsChanged = true;
    }
}
