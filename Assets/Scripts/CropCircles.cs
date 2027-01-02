using System.Collections.Generic;
using UnityEngine;

// Easter egg: de graancirkel. Staat er graan op de 6 velden rondom één veld, en nergens anders,
// dan is de komende nacht een ufofeest (UfoParty) in de kleur van die cirkel.
// Het feest is alleen op de avond dat de cirkel afkomt, dus als er die dag nog graan voor geplant is.
//
// - Cadeautje, één keer per cirkel: de plant in het midden wordt shiny. Staat daar niets, dan één graanplant uit de cirkel.
// - Hints: wie op een gewone ufo weet te tikken krijgt de volgende ochtend een melding. Twee keer in het hele spel.
public class CropCircles : MonoBehaviour
{
    [System.Serializable]
    public class Circle
    {
        public string name;
        public Color color = Color.green;
        public Plot middle;
        public Plot[] ring;
    }

    public Circle[] circles;

    [Header("Meldingen na het tikken op een ufo")]
    public string[] hints =
    {
        "The UFO seemed very\ninterested in your wheat...",
        "Wheeeat... Wheeeeeaaat..."
    };

    [Header("Onderdelen")]
    public Ufo ufo;

    [Header("Testen (werkt alleen in de Unity editor)")]
    [Range(0, 4), Tooltip("0 = uit. 1 tot en met 4 = elke nacht het feest van die cirkel, zonder graan te planten.")]
    public int testCircle = 0;

    private const string FoundKey = "cropcircle_found";
    private const string HintsKey = "ufo_hints_given";
    private static string GiftKey(int circle) => $"cropcircle_gift_{circle}";

    private int tonight = -1; // welke cirkel het feest geeft, -1 = gewone nacht

    public Circle Tonight => tonight >= 0 ? circles[tonight] : null;

    // Aan het begin van de nacht, voordat de planten groeien
    public void CheckTonight(Plot[] allPlots)
    {
        tonight = -1;

        for (int i = 0; i < circles.Length; i++)
        {
            if (IsFinishedToday(circles[i], allPlots)) tonight = i;
        }

#if UNITY_EDITOR
        if (testCircle > 0) tonight = testCircle - 1;
#endif

        if (tonight >= 0) PlayerPrefs.SetInt(FoundKey, 1);
    }

    private static bool IsFinishedToday(Circle circle, Plot[] allPlots)
    {
        bool plantedToday = false;

        foreach (Plot plot in allPlots)
        {
            bool inRing = System.Array.IndexOf(circle.ring, plot) >= 0;
            if (HasWheat(plot) != inRing) return false; // gat in de cirkel, of graan ernaast

            // Graan in het eerste stadium is altijd van vandaag: na een nacht is het gegroeid, of weg als het geen water kreeg
            if (inRing && plot.growthStage == 1) plantedToday = true;
        }

        return plantedToday;
    }

    private static bool HasPlant(Plot plot) => plot.plantedPlant != null && plot.growthStage > 0 && !plot.dead;
    private static bool HasWheat(Plot plot) => HasPlant(plot) && plot.plantedPlant.seedType == "wheat";

    // Na het groeien en het weer, zodat het cadeautje niet meteen weer verdwijnt
    public void GiveGift()
    {
        if (tonight < 0 || PlayerPrefs.GetInt(GiftKey(tonight), 0) == 1) return;

        Plot plot = ChooseGift(circles[tonight]);
        if (plot == null) return; // alles was uitgedroogd of kapot gewaaid: het cadeautje blijft bewaard

        plot.isShiny = true;
        plot.UpdateSprite();
        PlayerPrefs.SetInt(GiftKey(tonight), 1);
    }

    private static Plot ChooseGift(Circle circle)
    {
        if (HasPlant(circle.middle) && !circle.middle.isShiny) return circle.middle;

        List<Plot> wheat = new List<Plot>();
        foreach (Plot plot in circle.ring)
        {
            if (HasWheat(plot) && !plot.isShiny) wheat.Add(plot);
        }

        return wheat.Count > 0 ? wheat[Random.Range(0, wheat.Count)] : null;
    }

    // 's Ochtends. Wie al een graancirkel gevonden heeft, heeft geen hint meer nodig.
    public void ShowHint()
    {
        int given = PlayerPrefs.GetInt(HintsKey, 0);
        if (!ufo.WasTapped || given >= hints.Length || PlayerPrefs.GetInt(FoundKey, 0) == 1) return;

        NotificationManager.Instance.ShowNotification(hints[given], 4f);
        PlayerPrefs.SetInt(HintsKey, given + 1);
    }
}
