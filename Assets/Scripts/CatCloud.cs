using UnityEngine;
using UnityEngine.EventSystems;

// Wie op de kattenwolk tikt hoort hem miauwen, één keer per wolk. Clouds zet dit op elke kattenwolk.
public class CatCloud : MonoBehaviour, IPointerDownHandler
{
    private bool meowed;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (meowed) return;

        meowed = true;
        SoundManager.Play(s => s.catCloud);
    }
}
