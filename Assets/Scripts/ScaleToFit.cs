using UnityEngine;

// Maakt dit object (met alles erin) kleiner als het scherm te laag is om alles te laten zien.
// Op schermen waar het wel past verandert er niets.
public class ScaleToFit : MonoBehaviour
{
    [Tooltip("Zoveel hoogte heeft de inhoud nodig")]
    public float neededHeight = 2120f;

    private void OnEnable()
    {
        Fit();
    }

    private void OnRectTransformDimensionsChange()
    {
        Fit();
    }

    private void Fit()
    {
        RectTransform parent = transform.parent as RectTransform;
        if (parent == null || parent.rect.height <= 0f) return;

        float scale = Mathf.Min(1f, parent.rect.height / neededHeight);
        transform.localScale = new Vector3(scale, scale, 1f);
    }
}
