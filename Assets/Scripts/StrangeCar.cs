using UnityEngine;

// Staat op de auto van de boerderij. De dag na de ontvoering (Abduction) ligt hij op zijn kop.
// Hij brengt je dan nog gewoon naar de winkel.
public class StrangeCar : MonoBehaviour
{
    [Tooltip("Zoveel verschuift hij op zijn kop, zodat zijn dak op de grond ligt")]
    public Vector2 upsideDownOffset = new Vector2(0f, -12f);
    public float upsideDownAngle = 174f;

    public NightTransition nightTransition;

    private Vector3 normalPosition;
    private int shownDay = -1;

    private void Start()
    {
        normalPosition = transform.localPosition;
    }

    private void Update()
    {
        // Nieuwe dag: pas wisselen als de boerderij uit beeld is
        int today = DayManager.Instance.currentDay;
        if (shownDay == today || nightTransition.IsMovingUp) return;
        shownDay = today;

        bool strange = StrangeDay.IsNow(StrangeDay.Car);
        transform.localPosition = normalPosition + (strange ? (Vector3)upsideDownOffset : Vector3.zero);
        transform.localRotation = Quaternion.Euler(0f, 0f, strange ? upsideDownAngle : 0f);
    }
}
