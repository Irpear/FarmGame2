using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static System.Net.Mime.MediaTypeNames;

public class RainTalisman : MonoBehaviour
{
    public int maxLevel = 5;
    public int baseCost = 100;
    public int costIncrease = 10;

    public float increasePercent = 10f; // +10% regen per level

    public TextMeshProUGUI costText;
    public TextMeshProUGUI percentageInfoText;
    public Sprite[] levelSprites;
    public UnityEngine.UI.Image coinImage;

    private Button btn;
    private UnityEngine.UI.Image img;

    private int Level
    {
        get => PlayerPrefs.GetInt("RainUpgradeLevel", 0);
        set { PlayerPrefs.SetInt("RainUpgradeLevel", value); PlayerPrefs.Save(); }
    }

    // Awake i.p.v. Start: anders is de talisman bij het openen van het panel 1 frame ontgrendeld te zien
    private void Awake()
    {
        btn = GetComponent<Button>();
        img = GetComponent<UnityEngine.UI.Image>();
        UpdateUI();
    }

    public void BuyUpgrade()
    {
        int cost = GetCurrentCost();

        if (CoinManager.Instance.coins < cost)
        {
            NotificationManager.Instance.ShowNotification("Not enough coins!");
            return;
        }

        // pay
        CoinManager.Instance.AddCoins(-cost);
        SoundManager.Play(s => s.buy);

        // level up
        Level++;

        // upgrade effect
        ApplyRainIncrease();

        // voor de trofee "alles gekocht"
        if (Level >= maxLevel)
        {
            PlayerPrefs.SetInt("rainTalisman_maxed", 1);
            PlayerPrefs.Save();
        }
        Trophies.CheckBuyEverything();

        // update visuals
        UpdateUI();
    }

    private int GetCurrentCost()
    {
        return baseCost + (Level * costIncrease);
    }

    private void ApplyRainIncrease()
    {
        DayManager.Instance.rainChancePercent += increasePercent;

        // cap at 100%
        DayManager.Instance.rainChancePercent = Mathf.Min(100f, DayManager.Instance.rainChancePercent);
    }

    private void UpdateUI()
    {

        if (PlayerPrefs.GetInt("rainTalisman_available", 0) == 0)
        {
            ButtonUtils.SetInteractable(btn, false);
            costText.gameObject.SetActive(false);
            percentageInfoText.gameObject.SetActive(false);
            coinImage.gameObject.SetActive(false);
            return;
        }

        if (Level >= maxLevel)
        {
            costText.text = "MAX";
            percentageInfoText.text = $"Rain chance\n= {DayManager.Instance.rainChancePercent}%";
            btn.enabled = false; // niet meer klikbaar, maar wel zichtbaar (SetInteractable zou hem onzichtbaar maken)
        }
        else
        {
            int cost = GetCurrentCost();
            float current = DayManager.Instance.rainChancePercent;
            float next = current + increasePercent;

            costText.text = $"{cost}";
            percentageInfoText.text = $"+{increasePercent}% chance to rain\n({current}% → {next}%)";
        }

        // Het plaatje laat de talisman zien die je nu kunt kopen, en bij MAX de laatste
        if (img != null && levelSprites.Length > 0)
            img.sprite = levelSprites[Mathf.Min(Level, levelSprites.Length - 1)];
    }
}
