using TMPro;
using UnityEngine;

// Eén regel op de kassabon: vult de ruimte tussen de omschrijving en het bedrag met puntjes.
// Werkt omdat elke letter van het kassabon-lettertype even breed is.
public class ReceiptLine : MonoBehaviour
{
    public TMP_Text label;
    public TMP_Text value;
    public TMP_Text dots; // begint op dezelfde plek als het label

    [Tooltip("Hoeveel tekens er op één regel van de bon passen")]
    public int lineLength = 37;

    private int shownStart = -1;
    private int shownCount = -1;

    private void LateUpdate()
    {
        int start = label.text.Length;
        // Een groter bedrag neemt de plek van meer tekens in
        int valueLength = Mathf.CeilToInt(value.text.Length * value.fontSize / label.fontSize);
        int count = Mathf.Max(0, lineLength - start - valueLength);
        if (start == shownStart && count == shownCount) return;

        shownStart = start;
        shownCount = count;
        dots.text = new string(' ', start) + new string('.', count);
    }
}
