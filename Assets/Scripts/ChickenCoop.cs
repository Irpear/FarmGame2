using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChickenCoop : MonoBehaviour
{

    public Image ChickenCoopImage;

    public Sprite ChickenCoopLockedSprite;
    public Sprite ChickenCoopSprite;

    public GameObject ChickenCoopPanel;
    public GameObject foodSelectionPanel;

    public GameObject chicken1;
    public GameObject chicken2;

    public int coopCost = 80;

    [Header("Prijskaartje (verdwijnt na het kopen)")]
    public GameObject priceTag;
    public TMP_Text costText;


    void Awake()
    {
        UpdateUI();
    }

    public void ClickCoop()
    {
        if (PlayerPrefs.GetInt("coop_unlocked", 0) == 1) ShowChickenCoop();
        else
        {
            if (CoinManager.Instance.coins < coopCost)
            {
                NotificationManager.Instance.ShowNotification($"You need {coopCost} coins!");
                return;
            }

            // pay
            CoinManager.Instance.AddCoins(-coopCost);
            SoundManager.Play(s => s.buy);
            PlayerPrefs.SetInt("coop_unlocked", 1);
            PlayerPrefs.SetInt("processor_available", 1);
            PlayerPrefs.Save();
            NotificationManager.Instance.ShowNotification("Chicken coop unlocked!");
            NotificationManager.Instance.ShowNotification("More items have been unlocked at the store");
            Trophies.CheckBuyEverything();

            UpdateUI();
        }
    }


    private void UpdateUI()
    {
        bool unlocked = PlayerPrefs.GetInt("coop_unlocked", 0) == 1;
        ChickenCoopImage.sprite = unlocked ? ChickenCoopSprite : ChickenCoopLockedSprite;

        costText.text = coopCost.ToString();
        priceTag.SetActive(!unlocked);
    }

    public void ShowChickenCoop()
    {
        SceneTransition.Instance.SwitchPanels(() => {
            ChickenCoopPanel.SetActive(true);
            foodSelectionPanel.SetActive(false);
            if (PlayerPrefs.GetInt("chicken1_unlocked", 0) == 1) chicken1.SetActive(true);
            if (PlayerPrefs.GetInt("chicken2_unlocked", 0) == 1) chicken2.SetActive(true);
        });
    }

    public void ShowBarn()
    {
        SceneTransition.Instance.SwitchPanels(() =>
        {
            ChickenCoopPanel.SetActive(false);
        });
    }

}
