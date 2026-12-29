using TMPro;
using UnityEngine;

// Past de breedte van dit bordje/prijskaartje aan op het aantal tekens in de tekst.
// De linkerkant blijft op zijn plek, het groeit naar rechts (pivot X = 0).

[RequireComponent(typeof(RectTransform))]
public class WidthByLength : MonoBehaviour
{
    public TMP_Text text;

    [Tooltip("Breedte bij 1 teken, 2 tekens, 3 tekens, enz.")]
    public float[] widths = { 200f, 200f, 240f, 280f };

    [Tooltip("Zoveel breder per teken als de tekst langer is dan de lijst hierboven")]
    public float extraPerCharacter = 40f;

    [Tooltip("Hoe lang het groeien/krimpen duurt in seconden (0 = meteen)")]
    public float smoothTime = 0f;

    [Header("Optioneel")]
    [Tooltip("Deze munt verdwijnt als er geen getal staat, bijvoorbeeld bij MAX")]
    public GameObject coin;
    [Tooltip("Ruimte die de munt inneemt")]
    public float coinSpace = 0f;

    private RectTransform rect;
    private float textLeft;
    private float velocity;

    private void Awake()
    {
        rect = (RectTransform)transform;
        if (text != null) textLeft = text.rectTransform.offsetMin.x;
    }

    private void OnEnable()
    {
        UpdateCoin();
        SetWidth(TargetWidth()); // bij het verschijnen meteen goed, zonder animatie
    }

    private void LateUpdate()
    {
        UpdateCoin();

        float target = TargetWidth();
        float current = rect.sizeDelta.x;
        if (Mathf.Approximately(current, target)) return;

        if (smoothTime <= 0f || Mathf.Abs(current - target) < 0.5f)
            SetWidth(target);
        else
            SetWidth(Mathf.SmoothDamp(current, target, ref velocity, smoothTime, Mathf.Infinity, Time.deltaTime));
    }

    private float TargetWidth()
    {
        if (text == null || widths == null || widths.Length == 0) return rect.sizeDelta.x;

        int length = Mathf.Max(1, text.text.Length);
        int index = Mathf.Min(length, widths.Length) - 1;
        float width = widths[index] + Mathf.Max(0, length - widths.Length) * extraPerCharacter;
        return coin != null && !coin.activeSelf ? width - coinSpace : width;
    }

    private void UpdateCoin()
    {
        if (coin == null || text == null) return;

        bool isNumber = int.TryParse(text.text, out _);
        if (coin.activeSelf == isNumber) return;

        coin.SetActive(isNumber);
        Vector2 offset = text.rectTransform.offsetMin;
        offset.x = isNumber ? textLeft : textLeft - coinSpace;
        text.rectTransform.offsetMin = offset;
    }

    private void SetWidth(float width)
    {
        rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
    }
}
