using UnityEngine;
using UnityEngine.SceneManagement;

// Laat het geldbordje meedoen met de rest van het scherm:
// - het vervaagt mee als het scherm zwart wordt (andere scene, ander scherm of een nieuwe dag)
// - het is weg in de scenes uit 'hiddenScenes' (de minigames)
[RequireComponent(typeof(CanvasGroup))]
public class CoinDisplayFade : MonoBehaviour
{
    public string[] hiddenScenes = { "MinigameScene" };

    private CanvasGroup group;
    private bool hidden;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.blocksRaycasts = false; // alleen om naar te kijken

        SceneManager.sceneLoaded += OnSceneLoaded;
        CheckScene(SceneManager.GetActiveScene());
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => CheckScene(scene);

    private void CheckScene(Scene scene)
    {
        hidden = System.Array.IndexOf(hiddenScenes, scene.name) >= 0;
        UpdateAlpha();
    }

    private void LateUpdate() => UpdateAlpha();

    private void UpdateAlpha()
    {
        group.alpha = hidden ? 0f : 1f - Mathf.Clamp01(Blackness());
    }

    // 0 = scherm normaal zichtbaar, 1 = helemaal zwart
    private static float Blackness()
    {
        float black = 0f;

        SceneTransition scene = SceneTransition.Instance;
        if (scene != null && scene.fadeImage != null) black = scene.fadeImage.color.a;

        NightTransition night = DayManager.Instance != null ? DayManager.Instance.nightTransition : null;
        if (night != null && night.blackPanel != null) black = Mathf.Max(black, night.blackPanel.color.a);

        return black;
    }
}
