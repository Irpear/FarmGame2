using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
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
    public TMP_InputField profitInput;
    public Button signButton;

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

    private int calculatedProfit;
    private float timeRemaining;
    private bool done = false;

    //private Canvas canvas;
    //private RectTransform canvasRect;
    //private Vector2 originalPosition;
    //private bool isKeyboardOpen = false;

    private RectTransform panelRect;
    private Vector2 panelOriginalPos;


    void Start()
    {
        SetupInputField();
        GenerateNumbers();
        signButton.onClick.AddListener(CheckAnswer);

        timeRemaining = GetStartTime();
        Debug.Log($"Accounting time limit: {timeRemaining}");

        //canvas = GetComponentInParent<Canvas>();
        //canvasRect = canvas.GetComponent<RectTransform>();
        //originalPosition = canvasRect.anchoredPosition;

        panelRect = minigamePanel.GetComponent<RectTransform>();
        panelOriginalPos = panelRect.anchoredPosition;

        profitInput.onSelect.AddListener(OnInputSelected);
        profitInput.onDeselect.AddListener(OnInputDeselected);

    }

    void Update()
    {
        // Timer countdown
        if (timeRemaining > 0)
        {
            timeRemaining -= Time.deltaTime;

            Timer.text = timeRemaining.ToString("F1");

            if (timeRemaining <= 0 && done == false)
            {
                TimeUp();
            }
        }
        //HandleKeyboard();
    }

    // Starttijd inclusief de aftrek voor de reeks, wordt ook op de opdrachtkaart getoond
    public float GetStartTime()
    {
        int streak = Mathf.Clamp(PlayerPrefs.GetInt("AccountingStreak", 0), 0, maxStreak);
        return Mathf.Max(timeLimit - (streak * timePenaltyPerStreak), minimumTimeLimit);
    }

    private void SetupInputField()
    {
        // Zet input field op numeriek keyboard voor mobiel
        profitInput.contentType = TMP_InputField.ContentType.IntegerNumber;
        profitInput.characterLimit = 6; // Max 6 cijfers
        profitInput.text = ""; // Start leeg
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
        done = true;
        ButtonUtils.SetInteractable(signButton, false);

        // Probeer input te parsen
        if (int.TryParse(profitInput.text, out int playerAnswer))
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
        StartCoroutine(CloseMinigame());
    }

    private void TimeUp()
    {
        timeRemaining = 0;

        Debug.Log("Time's up!");

        wrongStamp.SetActive(true);
        Correct = false;

        PlayerPrefs.SetInt("AccountingStreak", 0);

        StartCoroutine(CloseMinigame());
        ButtonUtils.SetInteractable(signButton, false);
    }

    private void OnCorrectAnswer()
    {
        // VOEG HIER JE CODE TOE VOOR CORRECT ANTWOORD
        Debug.Log("Correct!");

        correctStamp.SetActive(true);
        Correct = true;

        int streak = PlayerPrefs.GetInt("AccountingStreak", 0);
        streak++;
        PlayerPrefs.SetInt("AccountingStreak", streak);
        PlayerPrefs.Save();

        CoinManager.Instance.AddCoins(10);
    }

    private void OnWrongAnswer()
    {
        // VOEG HIER JE CODE TOE VOOR FOUT ANTWOORD
        Debug.Log("Wrong!");

        wrongStamp.SetActive(true);
        Correct = false;

        PlayerPrefs.SetInt("AccountingStreak", 0);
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
        //sign.SetActive(false);
        //wrongStamp.SetActive(false);
        //correctStamp.SetActive(false);
        //minigamePanel.SetActive(false);
        DayManager.Instance.taskLeft = false;
        SceneManager.LoadScene("ShopScene");

        if (Correct == true)
        {
            NotificationManager.Instance.ShowNotification("You were correct! The shopkeeper pays you 10 coins for your time", 3f);
            FindAnyObjectByType<MinigameController>()?.TaskCompleted();
        }
        else { NotificationManager.Instance.ShowNotification("Wrong answer! The shopkeeper can't count on you and will do it himself", 3f); }

        Trophies.RecordMinigameResult(Correct);

    }

//    private void HandleKeyboard()
//    {
//#if UNITY_ANDROID || UNITY_IOS
//        if (TouchScreenKeyboard.visible && !isKeyboardOpen)
//        {
//            // Keyboard net geopend
//            isKeyboardOpen = true;
//            float keyboardHeight = GetKeyboardHeight();
//            canvasRect.anchoredPosition = new Vector2(originalPosition.x, originalPosition.y + keyboardHeight);
//        }
//        else if (!TouchScreenKeyboard.visible && isKeyboardOpen)
//        {
//            // Keyboard net gesloten
//            isKeyboardOpen = false;
//            canvasRect.anchoredPosition = originalPosition;
//        }
//#endif
//    }

//    private float GetKeyboardHeight()
//    {
//#if UNITY_ANDROID || UNITY_IOS
//        // Schat keyboard hoogte (ongeveer 40% van scherm hoogte)
//        return Screen.height * 0.4f;
//#else
//        return 0f;
//#endif
//    }

    private void OnInputSelected(string _)
    {
#if UNITY_ANDROID || UNITY_IOS
        panelRect.anchoredPosition = panelOriginalPos + new Vector2(0, 800f);
#endif
    }

    private void OnInputDeselected(string _)
    {
#if UNITY_ANDROID || UNITY_IOS
        panelRect.anchoredPosition = panelOriginalPos;
#endif
    }

}