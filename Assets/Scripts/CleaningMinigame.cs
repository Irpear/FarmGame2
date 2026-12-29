using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CleaningMinigame : MonoBehaviour
{
    public float brushSize = 100f;
    public float cleanPercentToWin = 0.95f;

    private Texture2D dirtTexture;
    private Color32[] dirtPixels;   // eigen kopie van het vuil, veel sneller dan steeds de texture uitlezen
    private int cleanPixels;        // hoeveel pixels er al schoon zijn
    private const byte CleanAlpha = 25; // zo doorzichtig (van de 255) telt als schoon
    private RectTransform rectTransform;
    private bool finished = false;

    public Image Dirt;

    private Canvas canvas;

    [Header("Timer")]
    public float timeLimit = 10f;

    [Header("The rest")]
    public GameObject minigamePanel;
    public bool Correct;
    public TextMeshProUGUI Timer;

    public GameObject wrongYell;
    public GameObject correctYell;
    public AudioSource audioSource;
    public AudioClip angryMan;
    public AudioClip happyMan;

    [Header("Streak Settings")]
    public int maxStreak = 9;
    public float timePenaltyPerStreak = 1f;
    public float minimumTimeLimit = 1f;

    private float timeRemaining;

    private Vector2? lastErasePos = null;

    void Start()
    {
        rectTransform = Dirt.GetComponent<RectTransform>();

        Sprite sprite = Dirt.sprite;

        Texture2D source = sprite.texture;
        dirtPixels = source.GetPixels32();
        foreach (Color32 p in dirtPixels)
        {
            if (p.a <= CleanAlpha) cleanPixels++;
        }

        dirtTexture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
        dirtTexture.wrapMode = source.wrapMode;
        dirtTexture.filterMode = source.filterMode;
        ShowDirt();

        Dirt.sprite = Sprite.Create(
            dirtTexture,
            sprite.rect,
            new Vector2(0.5f, 0.5f),
            sprite.pixelsPerUnit
        );

        canvas = Dirt.canvas;

        timeRemaining = GetStartTime();
        Debug.Log($"Cleaning time limit: {timeRemaining}");
    }

    void Update()
    {
        if (finished) return;

        if (timeRemaining > 0)
        {
            timeRemaining -= Time.deltaTime;

            Timer.text = timeRemaining.ToString("F1");

            if (timeRemaining <= 0 && finished == false)
            {
                TimeUp();   
            }
        }

#if UNITY_EDITOR
        if (Input.GetMouseButton(0))
        {
            EraseLine(Input.mousePosition);
        }
        else
        {
            lastErasePos = null;
        }
#else
if (Input.touchCount > 0)
{
    EraseLine(Input.GetTouch(0).position);
}
else
{
    lastErasePos = null;
}
#endif

    }

    // Starttijd inclusief de aftrek voor de reeks, wordt ook op de opdrachtkaart getoond
    public float GetStartTime()
    {
        int streak = Mathf.Clamp(PlayerPrefs.GetInt("CleaningStreak", 0), 0, maxStreak);
        return Mathf.Max(timeLimit - (streak * timePenaltyPerStreak), minimumTimeLimit);
    }

    void EraseAt(Vector2 screenPos)
    {
        if (finished) return; // al schoon, anders telt één winst meerdere keren

        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform, screenPos, canvas.worldCamera, out localPoint);

        Rect rect = rectTransform.rect;

        if (!rect.Contains(localPoint))
            return;


        float x = (localPoint.x - rect.x) / rect.width;
        float y = (localPoint.y - rect.y) / rect.height;

        int px = Mathf.RoundToInt(x * dirtTexture.width);
        int py = Mathf.RoundToInt(y * dirtTexture.height);

        EraseCircle(px, py);

        if (GetCleanPercent() >= cleanPercentToWin)
        {
            finished = true;
            OnClean();
        }
    }

    void EraseLine(Vector2 screenPos)
    {
        if (lastErasePos == null)
        {
            EraseAt(screenPos);
            ShowDirt();
            lastErasePos = screenPos;
            return;
        }

        Vector2 prev = lastErasePos.Value;
        float dist = Vector2.Distance(prev, screenPos);
        int steps = Mathf.Max(1, Mathf.CeilToInt(dist / (brushSize * 0.5f)));

        for (int i = 0; i <= steps; i++)
        {
            Vector2 p = Vector2.Lerp(prev, screenPos, i / (float)steps);
            EraseAt(p);
        }

        ShowDirt();

        lastErasePos = screenPos;
    }


    void EraseCircle(int cx, int cy)
    {
        int r = Mathf.RoundToInt(brushSize);

        for (int x = -r; x < r; x++)
        {
            for (int y = -r; y < r; y++)
            {
                if (x * x + y * y <= r * r)
                {
                    int px = cx + x;
                    int py = cy + y;

                    if (px >= 0 && px < dirtTexture.width &&
                        py >= 0 && py < dirtTexture.height)
                    {
                        int index = py * dirtTexture.width + px;
                        if (dirtPixels[index].a > CleanAlpha) cleanPixels++;
                        dirtPixels[index] = new Color32(0, 0, 0, 0);
                    }
                }
            }
        }
    }

    // Het bijgewerkte vuil op het scherm zetten, één keer per veeg is genoeg
    void ShowDirt()
    {
        dirtTexture.SetPixels32(dirtPixels);
        dirtTexture.Apply();
    }

    float GetCleanPercent()
    {
        return (float)cleanPixels / dirtPixels.Length;
    }

    private void TimeUp()
    {
        timeRemaining = 0;

        if (finished) return;

        finished = true;

        Debug.Log("Time's up!");

        wrongYell.SetActive(true);
        Correct = false;
        audioSource.PlayOneShot(angryMan);

        PlayerPrefs.SetInt("CleaningStreak", 0);
        MinigameController.Instance.GameFinished(false, "The floor is still dirty! The shopkeeper will do it himself");

        StartCoroutine(CloseMinigame());
    }

    private void OnClean()
    {
        // VOEG HIER JE CODE TOE VOOR CORRECT ANTWOORD
        Debug.Log("Correct!");

        correctYell.SetActive(true);
        Correct = true;

        int streak = PlayerPrefs.GetInt("CleaningStreak", 0);
        streak++;
        PlayerPrefs.SetInt("CleaningStreak", streak);
        PlayerPrefs.Save();

        audioSource.PlayOneShot(happyMan);
        MinigameController.Instance.GameFinished(true);
        StartCoroutine(CloseMinigame());
    }

    private IEnumerator CloseMinigame()
    {
        yield return new WaitForSeconds(2.5f);
        MinigameController.Instance.ReturnToShop();
    }
}