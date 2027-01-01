using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BarnButton : MonoBehaviour
{

    public Button barnButton;
    public Image barnButtonImage;

    public Sprite barnLockedSprite;
    public Sprite barnSprite;

    public int barnCost = 300;

    [Header("Prijskaartje (verdwijnt na het kopen)")]
    public GameObject priceTag;
    public TMP_Text costText;

    private const string PREF_KEY = "barn_unlocked";

    private bool Purchased
    {
        get => PlayerPrefs.GetInt(PREF_KEY, 0) == 1;
        set { PlayerPrefs.SetInt(PREF_KEY, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    void Awake()
    {
        UpdateUI();
    }

    public void ClickBarn()
    {
        if (Purchased) LoadBarn();
        else
        {
            if (CoinManager.Instance.coins < barnCost)
            {
                NotificationManager.Instance.ShowNotification($"You need {barnCost} coins!");
                return;
            }

            // pay
            CoinManager.Instance.AddCoins(-barnCost);
            SoundManager.Play(s => s.buy);
            Purchased = true;

            UpdateUI();

            NotificationManager.Instance.ShowNotification("Barn unlocked!");
            ShopManager.UnlockSeed("wheat");
            PlayerPrefs.SetInt("scythe_available", 1);
            NotificationManager.Instance.ShowNotification("More items have been unlocked at the store");
            Trophies.CheckBuyEverything();
        }
    }

    private void UpdateUI()
    {
        if (Purchased) barnButtonImage.sprite = barnSprite;
        else barnButtonImage.sprite = barnLockedSprite;

        costText.text = barnCost.ToString();
        priceTag.SetActive(!Purchased);
    }


    public void LoadBarn()
    {
        if (SceneTransition.IsBusy) return; // dubbel getikt

        SoundManager.Play(s => s.barnDoor);
        DayManager.Instance.SavePlotStates();
        SceneTransition.Instance.LoadSceneWithFade("BarnScene");
    }
}
