using UnityEngine;

// Iets dat precies één dag raar is, zoals een auto op zijn kop. De dag erna is alles weer gewoon.
public static class StrangeDay
{
    public const string Car = "strange_car_day";
    public const string Shopkeeper = "strange_shopkeeper_day";

    // 's Nachts aanroepen: DayManager telt dan al de nieuwe dag
    public static void Begin(string what) => PlayerPrefs.SetInt(what, DayManager.Instance.currentDay);

    public static bool IsNow(string what) =>
        DayManager.Instance != null && PlayerPrefs.GetInt(what, -1) == DayManager.Instance.currentDay;
}
