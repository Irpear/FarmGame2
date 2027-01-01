using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// zo aanroepen:
// NotificationManager.Instance.ShowNotification("Not enough coins!");
// NotificationManager.Instance.ShowNotification("Wrong tool!", 1.5f);
// Met geluid erbij, dat klinkt precies als de melding in beeld komt (ook als hij eerst moet wachten):
// NotificationManager.Instance.ShowNotification("Trophy!", 3f, SoundManager.Instance?.trophy);

public class NotificationManager : MonoBehaviour
{
    public static NotificationManager Instance;

    public GameObject notificationPanel;
    public TextMeshProUGUI notificationText;
    public CanvasGroup canvasGroup;  // Voeg dit toe aan je panel!

    public float displayDuration = 3f;
    public float fadeDuration = 0.4f;

    private Queue<NotificationData> notificationQueue = new Queue<NotificationData>();
    private bool isShowingNotification = false;

    private struct NotificationData
    {
        public string message;
        public float duration;
        public RandomSound sound;
    }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        notificationPanel.SetActive(false);

        // Als je geen CanvasGroup hebt, voeg hem automatisch toe
        if (canvasGroup == null)
            canvasGroup = notificationPanel.GetComponent<CanvasGroup>();
    }

    public void ShowNotification(string message, float duration = -1, RandomSound sound = null)
    {
        // Als geen duration gegeven, gebruik default
        if (duration < 0) duration = displayDuration;

        foreach (var notification in notificationQueue)
        {
            if (notification.message == message)
            {
                return; // Skip, zit er al in
            }
        }

        notificationQueue.Enqueue(new NotificationData { message = message, duration = duration, sound = sound });

        if (!isShowingNotification)
        {
            StartCoroutine(ProcessQueue());
        }
    }

    private IEnumerator ProcessQueue()
    {
        isShowingNotification = true;

        while (notificationQueue.Count > 0)
        {
            // Tijdens de nacht wachten, zodat er niets over de nachtlucht heen komt
            yield return new WaitWhile(IsNight);

            NotificationData data = notificationQueue.Dequeue();
            yield return StartCoroutine(ShowNotificationCoroutine(data));
        }

        isShowingNotification = false;
    }

    private bool IsNight()
    {
        DayManager day = DayManager.Instance;
        return day != null && day.nightTransition != null && day.nightTransition.IsPlaying;
    }

    private IEnumerator ShowNotificationCoroutine(NotificationData data)
    {
        notificationText.text = data.message;
        notificationPanel.SetActive(true);
        canvasGroup.blocksRaycasts = false; // een melding is alleen om te lezen, tikken gaat erdoorheen

        SoundManager.Play(data.sound);

        // Fade in
        yield return StartCoroutine(FadeTo(1f, fadeDuration));

        // Wacht
        yield return new WaitForSeconds(data.duration);

        // Fade out
        yield return StartCoroutine(FadeTo(0f, fadeDuration));

        notificationPanel.SetActive(false);
    }

    private IEnumerator FadeTo(float targetAlpha, float duration)
    {
        float startAlpha = canvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
    }

    // Ligt dit punt op het scherm onder de melding die nu in beeld staat?
    public bool IsUnderNotification(Vector2 screenPoint)
    {
        if (!IsShowing()) return false;

        Canvas canvas = notificationPanel.GetComponentInParent<Canvas>();
        return RectTransformUtility.RectangleContainsScreenPoint(
            (RectTransform)notificationPanel.transform, screenPoint, canvas.worldCamera);
    }

    public bool IsShowing()
    {
        return notificationPanel.activeSelf;
    }
}