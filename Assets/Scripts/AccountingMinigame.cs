using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AccountingMinigame : MonoBehaviour
{
    [Header("Income Fields")]
    public TextMeshProUGUI income1;
    public TextMeshProUGUI income2;
    public TextMeshProUGUI income3;
    public TextMeshProUGUI income4;
    public TextMeshProUGUI totalIncome;

    [Header("Expense Fields")]
    public TextMeshProUGUI expense1;
    public TextMeshProUGUI expense2;
    public TextMeshProUGUI expense3;
    public TextMeshProUGUI expense4;
    public TextMeshProUGUI totalExpense;

    [Header("Input & Button")]
    public TextMeshProUGUI profitText;
    public GameObject profitPlaceholder; // de puntjes, zichtbaar zolang er niets is ingevuld
    public int maxDigits = 6;
    public Button signButton;

    [Header("Cijfertoetsen")]
    public RectTransform page;   // het blad met alle getallen
    public RectTransform keypad; // de toetsen onderin beeld

    [Header("Number Ranges")]
    public int incomeMin = 50;
    public int incomeMax = 500;
    public int expenseMin = 25;
    public int expenseMax = 400; // wordt verlaagd als het income laag is, expenses komen nooit boven het income

    [Header("Timer")]
    public float timeLimit = 15f;

    [Header("The rest")]
    public GameObject minigamePanel;
    public GameObject sign;
    public GameObject wrongStamp;
    public GameObject correctStamp;
    public bool Correct;
    public TextMeshProUGUI Timer;

    [Header("Streak Settings")]
    public int maxStreak = 14;
    public float timePenaltyPerStreak = 1f;
    public float minimumTimeLimit = 1f;

    [Header("Uitslag")]
    [Tooltip("Zo lang na het tekenen komen de stempel en de winkelier (het tekengeluid duurt 1 seconde, ze overlappen dus een stukje)")]
    public float resultDelay = 0.6f;

    private int calculatedProfit;
    private float timeRemaining;
    private bool done = false;

    private string answer = "";

    void Start()
    {
        FitPageAboveKeypad();
        ShowAnswer();
        GenerateNumbers();
        signButton.onClick.AddListener(CheckAnswer);

        timeRemaining = GetStartTime();
        Debug.Log($"Accounting time limit: {timeRemaining}");
    }

    void Update()
    {
        if (done) return; // getekend of tijd op: de klok staat stil

        // Timer countdown
        if (timeRemaining > 0)
        {
            timeRemaining -= Time.deltaTime;

            Timer.text = timeRemaining.ToString("F1");

            if (timeRemaining <= 0)
            {
                TimeUp();
            }
        }
    }

    // Starttijd inclusief de aftrek voor de reeks, wordt ook op de opdrachtkaart getoond
    public float GetStartTime()
    {
        int streak = Mathf.Clamp(PlayerPrefs.GetInt("AccountingStreak", 0), 0, maxStreak);
        return Mathf.Max(timeLimit - (streak * timePenaltyPerStreak), minimumTimeLimit);
    }

    // Op korte of brede schermen wordt het blad kleiner, zodat het tekenvak nooit achter de toetsen valt
    private void FitPageAboveKeypad()
    {
        float room = ((RectTransform)page.parent).rect.height - keypad.rect.height;
        float scale = Mathf.Min(1f, room / page.rect.height);
        page.localScale = new Vector3(scale, scale, 1f);
    }

    // Wordt aangeroepen door de cijfertoetsen (KeypadKey)
    public void TypeDigit(int digit)
    {
        if (done) return;

        if (answer == "0") answer = ""; // geen getallen als 05
        if (answer.Length >= maxDigits) return;

        SoundManager.Play(s => s.typeDigit);
        answer += digit;
        ShowAnswer();
    }

    public void EraseDigit()
    {
        if (done || answer.Length == 0) return;

        SoundManager.Play(s => s.typeDigit);
        answer = answer.Substring(0, answer.Length - 1);
        ShowAnswer();
    }

    private void ShowAnswer()
    {
        profitText.text = answer;
        profitPlaceholder.SetActive(answer.Length == 0);
        ButtonUtils.SetInteractable(signButton, answer.Length > 0); // pas tekenen als er iets is ingevuld
    }

    // Klaar met invullen: tekenen en typen doen niets meer
    private void LockInput()
    {
        done = true;
        ButtonUtils.SetInteractable(signButton, false);
        foreach (Selectable key in keypad.GetComponentsInChildren<Selectable>())
            ButtonUtils.SetInteractable(key, false);
    }

    private void GenerateNumbers()
    {
        // Genereer incomes
        int inc1 = Random.Range(incomeMin, incomeMax + 1);
        int inc2 = Random.Range(incomeMin, incomeMax + 1);
        int inc3 = Random.Range(incomeMin, incomeMax + 1);
        int inc4 = Random.Range(incomeMin, incomeMax + 1);

        income1.text = inc1.ToString();
        income2.text = inc2.ToString();
        income3.text = inc3.ToString();
        income4.text = inc4.ToString();

        int totalInc = inc1 + inc2 + inc3 + inc4;
        totalIncome.text = totalInc.ToString();

        // Genereer expenses
        // Elke expense max een kwart van het totale income, dan kunnen ze samen nooit hoger zijn dan het income
        int maxExpense = Mathf.Min(expenseMax, totalInc / 4);
        maxExpense = Mathf.Max(maxExpense, expenseMin); // alleen nodig als expenseMin te hoog is ingesteld

        int exp1 = Random.Range(expenseMin, maxExpense + 1);
        int exp2 = Random.Range(expenseMin, maxExpense + 1);
        int exp3 = Random.Range(expenseMin, maxExpense + 1);
        int exp4 = Random.Range(expenseMin, maxExpense + 1);

        expense1.text = exp1.ToString();
        expense2.text = exp2.ToString();
        expense3.text = exp3.ToString();
        expense4.text = exp4.ToString();

        int totalExp = exp1 + exp2 + exp3 + exp4;
        totalExpense.text = totalExp.ToString();

        // Bereken correcte profit
        calculatedProfit = totalInc - totalExp;

        Debug.Log($"Correct profit: {calculatedProfit}");
    }

    private void CheckAnswer()
    {

        sign.SetActive(true);
        SoundManager.Play(s => s.signature);
        LockInput();

        // Probeer input te parsen
        if (int.TryParse(answer, out int playerAnswer))
        {
            if (playerAnswer == calculatedProfit)
            {
                OnCorrectAnswer();
            }
            else
            {
                OnWrongAnswer();
            }
        }
        else
        {
            OnWrongAnswer(); // Geen geldig getal ingevoerd
        }
        StartCoroutine(ShowResult());
    }

    // De uitslag is dan al opgeslagen, dit is alleen wat de speler ziet en hoort
    private IEnumerator ShowResult()
    {
        yield return new WaitForSeconds(resultDelay);

        MusicPlayer.StopMinigame();
        if (Correct)
        {
            correctStamp.SetActive(true);
            SoundManager.Play(s => s.shopkeeperHappy);
        }
        else
        {
            wrongStamp.SetActive(true);
            SoundManager.Play(s => s.shopkeeperAngry);
        }

        yield return CloseMinigame();
    }

    private void TimeUp()
    {
        timeRemaining = 0;

        Debug.Log("Time's up!");

        MusicPlayer.StopMinigame();
        wrongStamp.SetActive(true);
        SoundManager.Play(s => s.shopkeeperAngry);
        Correct = false;

        PlayerPrefs.SetInt("AccountingStreak", 0);
        MinigameController.Instance.GameFinished(false, "Wrong answer! The shopkeeper can't count on you and will do it himself");

        LockInput();
        StartCoroutine(CloseMinigame());
    }

    private void OnCorrectAnswer()
    {
        // VOEG HIER JE CODE TOE VOOR CORRECT ANTWOORD
        Debug.Log("Correct!");

        Correct = true;

        int streak = PlayerPrefs.GetInt("AccountingStreak", 0);
        streak++;
        PlayerPrefs.SetInt("AccountingStreak", streak);
        PlayerPrefs.Save();

        MinigameController.Instance.GameFinished(true);
    }

    private void OnWrongAnswer()
    {
        // VOEG HIER JE CODE TOE VOOR FOUT ANTWOORD
        Debug.Log("Wrong!");

        Correct = false;

        PlayerPrefs.SetInt("AccountingStreak", 0);
        MinigameController.Instance.GameFinished(false, "Wrong answer! The shopkeeper can't count on you and will do it himself");
    }

    public float GetTimeRemaining()
    {
        return timeRemaining;
    }

    public int GetCorrectProfit()
    {
        return calculatedProfit;
    }

    private IEnumerator CloseMinigame()
    {
        yield return new WaitForSeconds(2.5f);
        MinigameController.Instance.ReturnToShop();
    }
}
