using UnityEngine;

// Kiest een willekeurige minigame, toont eerst de opdrachtkaart en zet daarna het spel aan.
public class MinigameController : MonoBehaviour
{
    // Volgorde niet wijzigen, het nummer wordt gebruikt bij het willekeurig kiezen
    public enum Minigame { Accounting = 0, Packing = 1, Cleaning = 2, Cat = 3 }
    public enum TestChoice { Random = -1, Accounting = 0, Packing = 1, Cleaning = 2, Cat = 3 }

    [Header("Panels")]
    public GameObject AccountingPanel;
    public GameObject PackingPanel;
    public GameObject CleaningPanel;
    public GameObject CatPanel;

    [Header("Opdrachtkaart")]
    public MinigameCard card;
    public MinigameInfo accountingInfo;
    public MinigameInfo packingInfo;
    public MinigameInfo cleaningInfo;
    public MinigameInfo catInfo;

    [Header("Testen (werkt alleen in de Unity editor)")]
    public TestChoice testMinigame = TestChoice.Random;
    public bool testWithoutSteps = false; // doe alsof de speler dit spel al kent

    [Header("Voortgang")]
    public int completedTasks = 0;
    public Minigame ChosenMinigame;

    private const string CompletedTasksKey = "CompletedMinigameTasks";

    // Per minigame onthouden we of de uitleg al eens getoond is
    private string ExplainedKey => $"minigame_explained_{ChosenMinigame}";

    private void Start()
    {
        completedTasks = PlayerPrefs.GetInt(CompletedTasksKey, 0);

        ChosenMinigame = (Minigame)Random.Range(0, 4);
#if UNITY_EDITOR
        if (testMinigame != TestChoice.Random) ChosenMinigame = (Minigame)testMinigame;
#endif

        bool showSteps = PlayerPrefs.GetInt(ExplainedKey, 0) == 0;
#if UNITY_EDITOR
        if (testWithoutSteps) showSteps = false;
#endif

        ShowCard(showSteps);
    }

    private void ShowCard(bool showSteps)
    {
        // De moeilijkheid komt uit de minigame zelf, zodat de kaart altijd klopt met het spel
        switch (ChosenMinigame)
        {
            case Minigame.Accounting:
                card.Show(accountingInfo, AccountingPanel.GetComponentInChildren<AccountingMinigame>(true).GetStartTime(),
                    PlayerPrefs.GetInt("AccountingStreak", 0), showSteps, () => StartMinigame(AccountingPanel));
                break;
            case Minigame.Packing:
                card.Show(packingInfo, PackingPanel.GetComponentInChildren<PackingMinigame>(true).GetOrderSize(),
                    PlayerPrefs.GetInt("PackingStreak", 0), showSteps, () => StartMinigame(PackingPanel));
                break;
            case Minigame.Cleaning:
                card.Show(cleaningInfo, CleaningPanel.GetComponentInChildren<CleaningMinigame>(true).GetStartTime(),
                    PlayerPrefs.GetInt("CleaningStreak", 0), showSteps, () => StartMinigame(CleaningPanel));
                break;
            case Minigame.Cat:
                card.Show(catInfo, CatPanel.GetComponentInChildren<Cat>(true).GetWakeUps(),
                    PlayerPrefs.GetInt("catStreak", 0), showSteps, () => StartMinigame(CatPanel));
                break;
        }
    }

    private void StartMinigame(GameObject panel)
    {
        PlayerPrefs.SetInt(ExplainedKey, 1);
        PlayerPrefs.Save();

        panel.SetActive(true);
    }

    public void TaskCompleted()
    {
        completedTasks++;

        PlayerPrefs.SetInt(CompletedTasksKey, completedTasks);
        PlayerPrefs.Save();

        if (completedTasks == 20)
        {
            PlayerPrefs.SetInt("shinyTalisman_available", 1);
            PlayerPrefs.Save();
            NotificationManager.Instance.ShowNotification("A new talisman is available in the store", 3f);
        }
    }
}
