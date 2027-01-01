using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AnimalManager : MonoBehaviour
{

    public int chicken1Cost = 100;
    public int chicken2Cost = 150;

    public Button buyChicken1Button;
    public Button buyChicken2Button;
    public GameObject costTextChicken1;
    public GameObject costTextChicken2;
    public GameObject infoTextChicken1;
    public GameObject infoTextChicken2;
    public GameObject coinImageChicken1;
    public GameObject coinImageChicken2;


    void Awake()
    {
        UpdateUI();
    }

    void OnEnable()
    {
        StartCoroutine(DesyncChickens());
    }

    // De twee kippen elk op een ander punt in de animatie laten beginnen, anders bewegen ze precies gelijk
    private IEnumerator DesyncChickens()
    {
        yield return null; // de animators zijn pas na 1 frame klaar

        float start = Random.value;
        StartAnimationAt(buyChicken1Button, start);
        StartAnimationAt(buyChicken2Button, start + Random.Range(0.15f, 0.35f));
    }

    private void StartAnimationAt(Button chickenButton, float normalizedTime)
    {
        Animator animator = chickenButton.GetComponent<Animator>();
        if (animator != null && animator.isActiveAndEnabled)
            animator.Play("Chicken_Idle", 0, normalizedTime);
    }


    public void BuyChicken1()
    {
        if (CoinManager.Instance.coins < chicken1Cost)
        {
            NotificationManager.Instance.ShowNotification("Not enough coins!");
            return;
        }

        // pay
        CoinManager.Instance.AddCoins(-chicken1Cost);
        SoundManager.Play(s => s.buy);
        Chicken.UnlockChicken(1);
        Trophies.CheckBuyEverything();
        UpdateUI();

    }

    public void BuyChicken2()
    {
        if (CoinManager.Instance.coins < chicken2Cost)
        {
            NotificationManager.Instance.ShowNotification("Not enough coins!");
            return;
        }

        // pay
        CoinManager.Instance.AddCoins(-chicken2Cost);
        SoundManager.Play(s => s.buy);
        Chicken.UnlockChicken(2);
        Trophies.CheckBuyEverything();
        UpdateUI();

    }


    private void UpdateUI()
    {
        // Prijzen altijd uit de Inspector-waarden, zodat tekst en prijs niet uit elkaar lopen
        SetCostText(costTextChicken1, chicken1Cost);
        SetCostText(costTextChicken2, chicken2Cost);

        if (PlayerPrefs.GetInt("chicken1_unlocked", 0) == 1 || PlayerPrefs.GetInt("chicken1_available", 0) == 0)
        {
            ButtonUtils.SetInteractable(buyChicken1Button, false);
            costTextChicken1.gameObject.SetActive(false);
            infoTextChicken1.gameObject.SetActive(false);
            coinImageChicken1.gameObject.SetActive(false);
        }

        if (PlayerPrefs.GetInt("chicken2_unlocked", 0) == 1 || PlayerPrefs.GetInt("chicken2_available", 0) == 0)
        {
            ButtonUtils.SetInteractable(buyChicken2Button, false);
            costTextChicken2.gameObject.SetActive(false);
            infoTextChicken2.gameObject.SetActive(false);
            coinImageChicken2.gameObject.SetActive(false);
        }
    }

    private void SetCostText(GameObject textObject, int cost)
    {
        var text = textObject != null ? textObject.GetComponent<TMP_Text>() : null;
        if (text != null) text.text = cost.ToString();
    }
}
