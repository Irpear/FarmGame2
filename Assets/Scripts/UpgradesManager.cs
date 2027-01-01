using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgradesManager : MonoBehaviour
{
    public int composterCost = 140;
    public int scytheCost = 70;
    public int processorCost = 160;
    public int feeder2Cost = 40;
    public int plantBookCost = 120;

    public Button buyComposterButton;
    public Button buyScytheButton;
    public Button buyProcessorButton;
    public Button buyFeeder2Button;
    public Button buyPlantBookButton;

    public TextMeshProUGUI costTextComposter;
    public TextMeshProUGUI infoTextComposter;
    public Image coinImageComposter;

    public TextMeshProUGUI costTextScythe;
    public TextMeshProUGUI infoTextScythe;
    public Image coinImageScythe;

    public TextMeshProUGUI costTextProcessor;
    public TextMeshProUGUI infoTextProcessor;
    public Image coinImageProcessor;

    public TextMeshProUGUI costTextFeeder2;
    public TextMeshProUGUI infoTextFeeder2;
    public Image coinImageFeeder2;

    public TextMeshProUGUI costTextPlantBook;
    public TextMeshProUGUI infoTextPlantBook;
    public Image coinImagePlantBook;


    void Awake()
    {
        UpdateUI();
    }

    public void BuyComposterUpgrade()
    {

        if (CoinManager.Instance.coins < composterCost)
        {
            NotificationManager.Instance.ShowNotification("Not enough coins!");
            return;
        }

        // pay
        CoinManager.Instance.AddCoins(-composterCost);
        SoundManager.Play(s => s.buy);
        PlayerPrefs.SetInt("composter_unlocked", 1);
        PlayerPrefs.Save();

        UpdateUI();

        NotificationManager.Instance.ShowNotification("Composter unlocked!");
        Trophies.CheckBuyEverything();
        ShopManager.UnlockSeed("potato");
    }

    public void BuyScytheUpgrade()
    {

        if (CoinManager.Instance.coins < scytheCost)
        {
            NotificationManager.Instance.ShowNotification("Not enough coins!");
            return;
        }

        // pay
        CoinManager.Instance.AddCoins(-scytheCost);
        SoundManager.Play(s => s.buy);
        PlayerPrefs.SetInt("scythe_unlocked", 1);
        PlayerPrefs.Save();

        UpdateUI();

        NotificationManager.Instance.ShowNotification("Scythe unlocked!");
        Trophies.CheckBuyEverything();
    }

    public void BuyProcessor()
    {

        if (CoinManager.Instance.coins < processorCost)
        {
            NotificationManager.Instance.ShowNotification("Not enough coins!");
            return;
        }

        // pay
        CoinManager.Instance.AddCoins(-processorCost);
        SoundManager.Play(s => s.buy);
        PlayerPrefs.SetInt("processor_unlocked", 1);
        PlayerPrefs.Save();

        UpdateUI();

        NotificationManager.Instance.ShowNotification("Food Processor unlocked!");
        Trophies.CheckBuyEverything();
    }

    public void BuyFeeder2()
    {

        if (CoinManager.Instance.coins < feeder2Cost)
        {
            NotificationManager.Instance.ShowNotification("Not enough coins!");
            return;
        }

        // pay
        CoinManager.Instance.AddCoins(-feeder2Cost);
        SoundManager.Play(s => s.buy);
        PlayerPrefs.SetInt("feeder2_unlocked", 1);
        PlayerPrefs.SetInt("chicken2_available", 1);
        PlayerPrefs.Save();

        UpdateUI();

        NotificationManager.Instance.ShowNotification("A second feeder unlocked!");
        Trophies.CheckBuyEverything();
        NotificationManager.Instance.ShowNotification("More items have been unlocked at the store");
    }

    public void BuyPlantBook()
    {

        if (CoinManager.Instance.coins < plantBookCost)
        {
            NotificationManager.Instance.ShowNotification("Not enough coins!");
            return;
        }

        // pay
        CoinManager.Instance.AddCoins(-plantBookCost);
        SoundManager.Play(s => s.buy);
        PlayerPrefs.SetInt("plantbook_unlocked", 1);
        PlayerPrefs.Save();

        UpdateUI();

        NotificationManager.Instance.ShowNotification("You bought a book! It can be found in the barn");
        Trophies.CheckBuyEverything();
    }

    private void UpdateUI()
    {
        // Prijzen altijd uit de Inspector-waarden, zodat tekst en prijs niet uit elkaar lopen
        costTextComposter.text = composterCost.ToString();
        costTextScythe.text = scytheCost.ToString();
        costTextProcessor.text = processorCost.ToString();
        costTextFeeder2.text = feeder2Cost.ToString();
        costTextPlantBook.text = plantBookCost.ToString();

        if (PlayerPrefs.GetInt("composter_unlocked", 0) == 1)
        {
            ButtonUtils.SetInteractable(buyComposterButton, false);
            costTextComposter.gameObject.SetActive(false);
            infoTextComposter.gameObject.SetActive(false);
            coinImageComposter.gameObject.SetActive(false);
        }

        if (PlayerPrefs.GetInt("scythe_unlocked", 0) == 1 || PlayerPrefs.GetInt("scythe_available", 0) == 0)
        {
            ButtonUtils.SetInteractable(buyScytheButton, false);
            costTextScythe.gameObject.SetActive(false);
            infoTextScythe.gameObject.SetActive(false);
            coinImageScythe.gameObject.SetActive(false);
        }

        if (PlayerPrefs.GetInt("processor_unlocked", 0) == 1 || PlayerPrefs.GetInt("processor_available", 0) == 0)
        {
            ButtonUtils.SetInteractable(buyProcessorButton, false);
            costTextProcessor.gameObject.SetActive(false);
            infoTextProcessor.gameObject.SetActive(false);
            coinImageProcessor.gameObject.SetActive(false);
        }

        if (PlayerPrefs.GetInt("feeder2_unlocked", 0) == 1 || PlayerPrefs.GetInt("feeder2_available", 0) == 0)
        {
            ButtonUtils.SetInteractable(buyFeeder2Button, false);
            costTextFeeder2.gameObject.SetActive(false);
            infoTextFeeder2.gameObject.SetActive(false);
            coinImageFeeder2.gameObject.SetActive(false);
        }

        if (PlayerPrefs.GetInt("plantbook_unlocked", 0) == 1 || PlayerPrefs.GetInt("plantbook_available", 0) == 0)
        {
            ButtonUtils.SetInteractable(buyPlantBookButton, false);
            costTextPlantBook.gameObject.SetActive(false);
            infoTextPlantBook.gameObject.SetActive(false);
            coinImagePlantBook.gameObject.SetActive(false);
        }
    }
}
