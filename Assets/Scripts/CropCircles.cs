using System.Collections.Generic;
using UnityEngine;

// Easter egg: graancirkels. Er zijn 4 cirkels, elk van 6 velden rondom één veld. Ze werken op twee manieren:
// - Graan op de cirkel en nergens anders: de komende nacht is een ufofeest (UfoParty) in de kleur van die cirkel.
// - De echte graancirkel: de cirkel helemaal leeg en graan op alle 10 andere velden. Dan is er een bijzondere show
//   (Mothership, UfoDance, Abduction of ShopkeeperShow). Wie ze alle vier gezien heeft krijgt een aandenken (UfoSouvenir).
// Er gebeurt alleen iets op de avond dat de cirkel afkomt, niet elke nacht zolang hij er staat:
// er is die dag graan geplant, of de echte graancirkel is die dag leeggemaakt.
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
        [Tooltip("De show als deze cirkel juist leeg is, met graan op alle andere velden")]
        public NightShow realShow;
    }

    public Circle[] circles;
    public UfoParty party;

    [Header("Meldingen na het tikken op een ufo")]
    public string[] hints =
    {
        "The UFO seemed very\ninterested in your wheat...",
        "Wheeeat... Wheeeeeaaat..."
    };

    [Header("Onderdelen")]
    public Ufo ufo;

    [Header("Testen (werkt alleen in de Unity editor)")]
    [Range(0, 8), Tooltip("0 = uit. 1 tot en met 4 = elke nacht het feest van die cirkel, zonder graan te planten. " +
                          "5 tot en met 8 = de show van de echte graancirkel 1 tot en met 4.")]
    public int testCircle = 0;

    private const string FoundKey = "cropcircle_found";
    private const string HintsKey = "ufo_hints_given";
    private const string LastKey = "cropcircle_last"; // wat er gisteravond stond
    private static string GiftKey(int circle) => $"cropcircle_gift_{circle}";
    private static string SeenKey(int circle) => $"cropcircle_show_{circle}";

    private int giftCircle = -1; // welke cirkel vannacht een cadeautje geeft, -1 = geen

    // De show van vannacht, null = gewone nacht
    public NightShow Tonight { get; private set; }
    public Color TonightColor { get; private set; }

    public bool HasSeenAllShows
    {
        get
        {
            for (int i = 0; i < circles.Length; i++)
            {
                if (PlayerPrefs.GetInt(SeenKey(i), 0) == 0) return false;
            }
            return true;
        }
    }

    // Aan het begin van de nacht, voordat de planten groeien. DayManager telt dan al de nieuwe dag.
    public void CheckTonight(Plot[] allPlots)
    {
        Tonight = null;
        giftCircle = -1;

        // 0 = geen cirkel, 1 tot en met 4 = cirkel van graan, 5 tot en met 8 = echte graancirkel
        int found = FindCircle(allPlots);
        bool emptiedToday = found > circles.Length && found != PlayerPrefs.GetInt(LastKey, 0);
        PlayerPrefs.SetInt(LastKey, found);
        if (!emptiedToday && !PlantedWheatToday(allPlots)) found = 0;

#if UNITY_EDITOR
        if (testCircle > 0) found = testCircle;
#endif

        if (found > circles.Length)
        {
            int circle = found - circles.Length - 1;
            Tonight = circles[circle].realShow;
            PlayerPrefs.SetInt(SeenKey(circle), 1);
        }
        else if (found > 0)
        {
            giftCircle = found - 1;
            Tonight = party;
            TonightColor = circles[giftCircle].color;
        }
        else if (UfoSouvenir.WasTappedOn(DayManager.Instance.currentDay - 1))
        {
            Tonight = party;
            TonightColor = Color.HSVToRGB(Random.value, 0.9f, 1f);
        }

        if (found > 0) PlayerPrefs.SetInt(FoundKey, 1);
    }

    private int FindCircle(Plot[] allPlots)
    {
        for (int i = 0; i < circles.Length; i++)
        {
            if (IsWheatCircle(circles[i], allPlots)) return i + 1;
            if (IsRealCircle(circles[i], allPlots)) return i + 1 + circles.Length;
        }
        return 0;
    }

    private static bool InRing(Circle circle, Plot plot) => System.Array.IndexOf(circle.ring, plot) >= 0;

    private static bool IsWheatCircle(Circle circle, Plot[] allPlots)
    {
        foreach (Plot plot in allPlots)
        {
            if (HasWheat(plot) != InRing(circle, plot)) return false; // gat in de cirkel, of graan ernaast
        }
        return true;
    }

    private static bool IsRealCircle(Circle circle, Plot[] allPlots)
    {
        foreach (Plot plot in allPlots)
        {
            if (InRing(circle, plot) ? !IsEmpty(plot) : !HasWheat(plot)) return false;
        }
        return true;
    }

    // Graan in het eerste stadium is altijd van vandaag: na een nacht is het gegroeid, of weg als het geen water kreeg
    private static bool PlantedWheatToday(Plot[] allPlots)
    {
        foreach (Plot plot in allPlots)
        {
            if (HasWheat(plot) && plot.growthStage == 1) return true;
        }
        return false;
    }

    private static bool IsEmpty(Plot plot) => plot.plantedPlant == null || plot.growthStage == 0;
    private static bool HasPlant(Plot plot) => plot.plantedPlant != null && plot.growthStage > 0 && !plot.dead;
    private static bool HasWheat(Plot plot) => HasPlant(plot) && plot.plantedPlant.seedType == "wheat";

    // Na het groeien en het weer, zodat het cadeautje niet meteen weer verdwijnt
    public void GiveGift()
    {
        if (giftCircle < 0 || PlayerPrefs.GetInt(GiftKey(giftCircle), 0) == 1) return;

        Plot plot = ChooseGift(circles[giftCircle]);
        if (plot == null) return; // alles was uitgedroogd of kapot gewaaid: het cadeautje blijft bewaard

        plot.isShiny = true;
        plot.UpdateSprite();
        PlayerPrefs.SetInt(GiftKey(giftCircle), 1);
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
