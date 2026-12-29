using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class PlotUnlockBarrier : MonoBehaviour
{
    public string barrierID = "plotBarrier_x";
    public int unlockCost = 50;
    public TextMeshPro costText;
    private GameObject forceCompostScreen;
    private GameObject nightOverlay;
    private Image nightOverlayImage;

    private void Start()
    {
        costText.text = unlockCost.ToString();

        nightOverlay = GameObject.Find("NightOverlay");
        if (nightOverlay != null)
        {
            nightOverlayImage = nightOverlay.GetComponent<Image>();
        }

        forceCompostScreen = GameObject.Find("ForceCompostScreen");

        if (PlayerPrefs.GetInt(barrierID, 0) == 1)
        {
            Destroy(gameObject);
        }
    }

    private void OnMouseDown()
    {
        
        //if (EventSystem.current.IsPointerOverGameObject()) return;

        // UI checks die erboven kliks moeten blokkeren
        if (NotificationManager.Instance.IsUnderNotification(Input.mousePosition)) return; // tik op de melding zelf
        if (CompletionPopup.IsOpen) return;
        if (SceneTransition.IsBusy) return;
        if (nightOverlayImage != null && nightOverlayImage.raycastTarget) return;
        if (forceCompostScreen != null && forceCompostScreen.activeSelf) return;

        if (CoinManager.Instance.coins >= unlockCost)
        {
            CoinManager.Instance.AddCoins(-unlockCost);

            int plots = PlayerPrefs.GetInt("totalUnlockedPlots", 6);
            PlayerPrefs.SetInt("totalUnlockedPlots", plots + 1);

            PlayerPrefs.SetInt(barrierID, 1);

            // Laatste barrière? (deze zelf telt nog mee, Destroy gebeurt pas aan het eind van de frame)
            if (FindObjectsByType<PlotUnlockBarrier>(FindObjectsSortMode.None).Length <= 1)
            {
                PlayerPrefs.SetInt("all_plots_unlocked", 1);
            }

            PlayerPrefs.Save();
            Trophies.CheckBuyEverything();

            // geluid/particle hier eventueel
            Destroy(gameObject); // maakt plot eronder vrij
        }
        else
        {
            NotificationManager.Instance.ShowNotification("You don't have enough coins!");
        }
    }
}
