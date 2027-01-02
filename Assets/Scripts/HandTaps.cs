using UnityEngine;
using UnityEngine.EventSystems;

// Easter egg: tik vaak genoeg achter elkaar op het handje linksonderin, en er komt een kattenwolk voorbij.
public class HandTaps : MonoBehaviour, IPointerClickHandler
{
    public Clouds clouds;
    public int tapsNeeded = 10;
    [Tooltip("Wacht de speler langer dan dit tussen twee tikken, dan begint het tellen opnieuw (seconden)")]
    public float maxPause = 1.5f;

    private int taps;
    private float lastTap;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (Time.time - lastTap > maxPause) taps = 0;
        lastTap = Time.time;

        taps++;
        if (taps < tapsNeeded) return;

        taps = 0;
        clouds.CallCat();
    }
}
