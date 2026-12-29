using UnityEngine;
using UnityEngine.EventSystems;

// Eén toets van het cijferbord in de boekhoud-minigame.
// Reageert al bij het indrukken (niet pas bij het loslaten), zodat snel typen goed werkt.
public class KeypadKey : MonoBehaviour, IPointerDownHandler
{
    public AccountingMinigame minigame;

    [Tooltip("0 t/m 9, of -1 voor de wis-toets")]
    [Range(-1, 9)] public int digit;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (digit < 0) minigame.EraseDigit();
        else minigame.TypeDigit(digit);
    }
}
