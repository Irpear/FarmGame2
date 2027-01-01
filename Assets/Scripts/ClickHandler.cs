using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;


public class ClickHandler : MonoBehaviour
{

    public GameObject seedsPanel;
    public GameObject upgradesPanel;
    public GameObject talismanPanel;
    public GameObject animalPanel;


    public void LoadStore()
    {
        if (SceneTransition.IsBusy) return; // dubbel getikt

        SoundManager.Play(s => s.carHorn);
        DayManager.Instance.SavePlotStates();
        SceneTransition.Instance.LoadSceneWithFade("ShopScene");
    }

    public void LoadBarn()
    {
        DayManager.Instance.SavePlotStates();
        SceneTransition.Instance.LoadSceneWithFade("BarnScene");
    }

    public void LoadFarm()
    {
        if (SceneTransition.IsBusy) return; // dubbel getikt

        // Deze knop zit in de schuur en in de winkel
        if (SceneManager.GetActiveScene().name == "BarnScene") SoundManager.Play(s => s.barnDoor);
        DayManager.Instance.SavePlotStates();
        SceneTransition.Instance.LoadSceneWithFade("FarmScene");

    }

    public void LoadMinigames()
    {
        SceneTransition.Instance.LoadSceneWithFade("MinigameScene");
    }

    public void ShowSeeds()
    {
        SceneTransition.Instance.SwitchPanels(() => {
            seedsPanel.SetActive(true);
        upgradesPanel.SetActive(false);
        talismanPanel.SetActive(false);
        animalPanel.SetActive(false);
        });
    }

    public void ShowUpgrades()
    {
        SceneTransition.Instance.SwitchPanels(() => {
            seedsPanel.SetActive(false);
            upgradesPanel.SetActive(true);
            talismanPanel.SetActive(false);
            animalPanel.SetActive(false);
        });
    }

    public void ShowTalisman()
    {
        SceneTransition.Instance.SwitchPanels(() => {
            seedsPanel.SetActive(false);
        upgradesPanel.SetActive(false);
        talismanPanel.SetActive(true);
        animalPanel.SetActive(false);
        });
    }

    public void ShowAnimals()
    {
        SceneTransition.Instance.SwitchPanels(() => {
            seedsPanel.SetActive(false);
        upgradesPanel.SetActive(false);
        talismanPanel.SetActive(false);
        animalPanel.SetActive(true);
        });
    }

    public void ShowShopHub()
    {
        SceneTransition.Instance.SwitchPanels(() => {
            seedsPanel.SetActive(false);
        upgradesPanel.SetActive(false);
        talismanPanel.SetActive(false);
        animalPanel.SetActive(false);
        });
    }



    public void RESETALLPROGRESS()
    {
        SaveManager.ResetAllProgress();
    }
}
