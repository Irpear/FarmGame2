using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SeedSelectionUI : MonoBehaviour
{
    public static SeedSelectionUI Instance;

    public PlantData[] allPlants; // Vul dit in inspector met al je PlantData assets

    public GameObject selectionPanel;  // Panel dat je aan/uit zet
    public Button closeButton;
    public Button carrotButton;
    public Button tomatoButton;
    public Button wheatButton;
    public Button cornButton;
    public Button grapeButton;
    public Button potatoButton;

    public TextMeshProUGUI carrotText;
    public TextMeshProUGUI tomatoText;
    public TextMeshProUGUI wheatText;
    public TextMeshProUGUI cornText;
    public TextMeshProUGUI grapeText;
    public TextMeshProUGUI potatoText;

    public PlantData carrotData;
    public PlantData tomatoData;
    public PlantData wheatData;
    public PlantData cornData;
    public PlantData grapeData;
    public PlantData potatoData;

    public static PlantData ActiveSelectedPlant = null;

    public static string ActiveSelectedTool = null;

    public Image wateringCanImage;
    public Sprite WateringCan;
    public Sprite WateringCanGlow;

    public Image ScytheImage;
    public Sprite ScytheDefault;
    public Sprite ScytheGlow;


    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        // Zorg dat panel uit staat bij start
        closeButton.gameObject.SetActive(false);
        selectionPanel.SetActive(false);

        // Koppel buttons
        closeButton.onClick.AddListener(HideSelectionMenu);
        carrotButton.onClick.AddListener(() => SelectSeed(carrotData));
        tomatoButton.onClick.AddListener(() => SelectSeed(tomatoData));
        wheatButton.onClick.AddListener(() => SelectSeed(wheatData));
        cornButton.onClick.AddListener(() => SelectSeed(cornData));
        grapeButton.onClick.AddListener(() => SelectSeed(grapeData));
        potatoButton.onClick.AddListener(() => SelectSeed(potatoData));


    }

    public void ShowSelectionMenu()
    {
        UpdateSeedCounts();
        closeButton.gameObject.SetActive(true);
        selectionPanel.SetActive(true);
    }


    public void HideSelectionMenu()
    {
        closeButton.gameObject.SetActive(false);
        selectionPanel.SetActive(false);
    }

    private void SelectSeed(PlantData plant)
    {
        DayManager.Instance?.ReturnHeldCompost();

        ActiveSelectedPlant = plant;   // Onthoud de gekozen plant
        ActiveSelectedTool = null;

        ReturnWateringCan();
        ReturnScythe();

        closeButton.gameObject.SetActive(false);
        selectionPanel.SetActive(false);
        
    }


    private void UpdateSeedCounts()
    {
        // Carrot
        int carrotCount = SeedManager.Instance.GetSeeds("carrot");
        carrotText.text = carrotCount > 0 ? $"Carrot ({carrotCount})" : "";
        ButtonUtils.SetInteractable(carrotButton, carrotCount > 0);

        // Tomato
        int tomatoCount = SeedManager.Instance.GetSeeds("tomato");
        tomatoText.text = tomatoCount > 0 ? $"Tomato ({tomatoCount})" : "";
        ButtonUtils.SetInteractable(tomatoButton, tomatoCount > 0);

        // Wheat
        int wheatCount = SeedManager.Instance.GetSeeds("wheat");
        wheatText.text = wheatCount > 0 ? $"Wheat ({wheatCount})" : "";
        ButtonUtils.SetInteractable(wheatButton, wheatCount > 0);

        // Corn
        int cornCount = SeedManager.Instance.GetSeeds("corn");
        cornText.text = cornCount > 0 ? $"Corn ({cornCount})" : "";
        ButtonUtils.SetInteractable(cornButton, cornCount > 0);

        // Grape
        int grapeCount = SeedManager.Instance.GetSeeds("grape");
        grapeText.text = grapeCount > 0 ? $"Grape ({grapeCount})" : "";
        ButtonUtils.SetInteractable(grapeButton, grapeCount > 0);

        // Potato
        int potatoCount = SeedManager.Instance.GetSeeds("potato");
        potatoText.text = potatoCount > 0 ? $"Potato ({potatoCount})" : "";
        ButtonUtils.SetInteractable(potatoButton, potatoCount > 0);
    }

    public bool IsMenuOpen()
    {
        return selectionPanel.activeSelf;
    }

    // "Empty hand": alles uit de hand, dus ook de gieter, zeis of compost
    public void ClearActiveSeed()
    {
        DayManager.Instance?.ReturnHeldCompost();

        ActiveSelectedPlant = null;
        ActiveSelectedTool = null;
        ReturnWateringCan();
        ReturnScythe();

        closeButton.gameObject.SetActive(false);
        selectionPanel.SetActive(false);
    }

    public PlantData GetPlantDataByType(string type)
    {
        foreach (var plant in allPlants)
        {
            if (plant != null && plant.seedType == type)
                return plant;
        }
        return null;
    }


    //TOOLMANAGER DOWN HERE

    public void SelectWateringCan()
    {
        DayManager.Instance?.ReturnHeldCompost();
        if (ActiveSelectedTool == "wateringCan")
        {
            ActiveSelectedTool = null;
            ReturnWateringCan();
        }
        else
        {
            ActiveSelectedTool = "wateringCan";
            TakeWateringCan();
            ReturnScythe();
        }
        ActiveSelectedPlant = null;
    }

    public void TakeWateringCan()
    {
        if (wateringCanImage != null)
        {
            wateringCanImage.sprite = WateringCanGlow;
        }
    }

    public void ReturnWateringCan()
    {
        if (wateringCanImage != null)
        {
            wateringCanImage.sprite = WateringCan;
        }
    }

    public void SelectScythe()
    {
        DayManager.Instance?.ReturnHeldCompost();
        if (ActiveSelectedTool == "scythe")
        {
            ActiveSelectedTool = null;
            ReturnScythe();
        }
        else
        {
            ActiveSelectedTool = "scythe";
            TakeScythe();
            ReturnWateringCan();
        }
        ActiveSelectedPlant = null;
    }

    public void TakeScythe()
    {
        if (ScytheImage != null)
        {
            ScytheImage.sprite = ScytheGlow;
        }
    }

    public void ReturnScythe()
    {
        if (ScytheImage != null)
        {
            ScytheImage.sprite = ScytheDefault;
        }
    }
}
