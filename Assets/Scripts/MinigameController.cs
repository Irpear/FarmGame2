using UnityEngine;
using UnityEngine.SceneManagement;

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

    [Header("Beloning (alle minigames samen op rij gewonnen)")]
    [Tooltip("Coins voor een gewonnen minigame")]
    public int baseReward = 10;
    [Tooltip("Extra coins per keer op rij gewonnen, vanaf de tweede: 2 op rij = 10 + 2, 3 op rij = 10 + 3, enz.")]
    public int bonusPerWin = 1;

    public static MinigameController Instance;

    [Header("Testen (werkt alleen in de Unity editor)")]
    public TestChoice testMinigame = TestChoice.Random;
    public bool testWithoutSteps = false; // doe alsof de speler dit spel al kent

    [Header("Voortgang")]
    public int completedTasks = 0;
    public Minigame ChosenMinigame;

    private const string CompletedTasksKey = "CompletedMinigameTasks";

    // Per minigame onthouden we of de uitleg al eens getoond is
    private string ExplainedKey => $"minigame_explained_{ChosenMinigame}";

    private void Awake()
    {
        Instance = this;
    }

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

        card.Started += () => MusicPlayer.PlayMinigame(ChosenMinigame);
        ShowCard(showSteps);
    }

    private void ShowCard(bool showSteps)
    {
        card.SetReward(GetReward());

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

        // Vanaf hier is de opdracht van vandaag gebruikt, en dat wordt meteen opgeslagen.
        // De app afsluiten tijdens of na het spel geeft dus geen nieuwe kans.
        DayManager.Instance.taskLeft = false;
        SaveManager.SaveGame();

        panel.SetActive(true);
    }

    // De hoeveelste winst op rij dit wordt als de speler nu wint
    private static int NextWin => Trophies.MinigameWinStreak + 1;

    // Hoeveel coins de speler krijgt als deze minigame gewonnen wordt
    public int GetReward()
    {
        return NextWin >= 2 ? baseReward + NextWin * bonusPerWin : baseReward;
    }

    // Moet vóór Trophies.RecordMinigameResult, want die telt de reeks op
    private string GetRewardMessage()
    {
        return NextWin >= 2
            ? $"{NextWin} wins in a row! The shopkeeper pays you {GetReward()} coins"
            : $"You did well! The shopkeeper pays you {GetReward()} coins for your time";
    }

    private bool won;
    private string resultMessage;

    // Aanroepen zodra de uitslag bekend is: geeft de coins, telt de reeks en slaat meteen op
    public void GameFinished(bool hasWon, string lostMessage = "")
    {
        won = hasWon;

        // De kat legt meteen de muziek stil. Bij inpakken en schoonvegen speelt die door tot de speler terug is in
        // de winkel, en bij boekhouden stopt hij bij de stempel (AccountingMinigame).
        if (ChosenMinigame == Minigame.Cat) MusicPlayer.StopMinigame();

        resultMessage = won ? GetRewardMessage() : lostMessage;

        if (won) CoinManager.Instance.AddCoins(GetReward());
        Trophies.RecordMinigameResult(won);
        SaveManager.SaveGame();
    }

    // Aanroepen als de speler de uitslag heeft gezien: terug naar de winkel met de melding
    public void ReturnToShop()
    {
        SceneManager.LoadScene("ShopScene");
        NotificationManager.Instance.ShowNotification(resultMessage, 3f);

        if (won)
        {
            SoundManager.Play(s => s.coins);
            TaskCompleted();
        }
        Trophies.CheckMinigameStreak();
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
