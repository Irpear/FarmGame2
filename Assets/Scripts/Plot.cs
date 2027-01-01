using System.Threading;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static Unity.Burst.Intrinsics.X86.Avx;

public class Plot : MonoBehaviour
{
    public int growthStage = 0;
    public int maxGrowthStage => plantedPlant.growthSprites.Length;

    public bool isWatered = false;

    public bool dead = false;

    public bool composted = false;

    public Sprite emptySprite;

    public PlantData plantedPlant = null;

    public SpriteRenderer groundRenderer;
    public SpriteRenderer plantRenderer;

    public Sprite dryGroundSprite;
    public Sprite wetGroundSprite;

    public Sprite deadPlant;

    public HarvestPopup popupPrefab;
    public HarvestPopup wheatPopupPrefab;
    public HarvestPopup cornPopupPrefab;

    public SpriteRenderer compostEffect;

    public SpriteRenderer shinyEffect;
    public bool isShiny = false;
    public float shinyChancePercent;

    public int chosenVariant = 0;

    // ---- GRAPE SYSTEEM ----
    public bool isGrape = false;
    public int grapeMaxHarvests = 0;   // bepaald bij planten
    public int grapeHarvestsDone = 0;  // teller

    private GameObject forceCompostScreen;
    private GameObject nightOverlay;
    private Image nightOverlayImage;

    void Awake()
    {
        nightOverlay = GameObject.Find("NightOverlay");
        if (nightOverlay != null)
        {
            nightOverlayImage = nightOverlay.GetComponent<Image>();
        }
        forceCompostScreen = GameObject.Find("ForceCompostScreen");
        //UpdateSprite();
    }

    void Start()
    {
        if (DayManager.Instance != null)
        {
            shinyChancePercent = DayManager.Instance.shinyChanceBasePercent;
        }
    }

        void OnMouseUp()
    {
        if (SeedSelectionUI.Instance.IsMenuOpen()) return;
        if (CompletionPopup.IsOpen) return;
        if (SceneTransition.IsBusy) return; // onderweg naar een ander scherm
        if (forceCompostScreen != null && forceCompostScreen.activeSelf) return;
        if (nightOverlay != null && nightOverlay.activeInHierarchy && nightOverlayImage != null && nightOverlayImage.raycastTarget)
            return;


        if (SeedSelectionUI.ActiveSelectedPlant != null && dead == true)
        {
            Composter comp = FindAnyObjectByType<Composter>();
            if (comp != null && comp.isFull)
            {
                if (comp.isTrashcan) NotificationManager.Instance.ShowNotification("Can't pick up more dead plants, the trashcan is already full!");
                else NotificationManager.Instance.ShowNotification("Can't pick up more dead plants, the composter is already full!");
                return; // Stop hier, pak plant NIET op
            }

            SeedSelectionUI.ActiveSelectedPlant = null; 
            SeedSelectionUI.ActiveSelectedTool = "deadPlant";
            HarvestPlant();
            return;
        }

        if (SeedSelectionUI.ActiveSelectedPlant != null && growthStage == 0)
        {
            PlantSeed(SeedSelectionUI.ActiveSelectedPlant);
            return;
        }

        if (SeedSelectionUI.ActiveSelectedTool != null && SeedSelectionUI.ActiveSelectedTool != "scythe") // oogst dus ook niet met een deadplant of andere tools in je hand
        {
            if (SeedSelectionUI.ActiveSelectedTool == "wateringCan")
            {
                // Rijpe plant? Eerst oogsten, water geven kan daarna met een tweede klik
                if (plantedPlant != null && !dead && growthStage >= maxGrowthStage)
                {
                    HarvestPlant();
                }
                else
                {
                    if (!isWatered) SoundManager.Play(s => s.water); // hier en niet in WaterPlant, want die doet ook de regen
                    WaterPlant();
                }
            }

            if (SeedSelectionUI.ActiveSelectedTool == "compost")
            {
                if (growthStage == 0)
                {
                    composted = true;
                    compostEffect.enabled = composted;
                    SeedSelectionUI.ActiveSelectedTool = null;
                }
                else
                {
                    NotificationManager.Instance.ShowNotification("Place compost on an empty plot.");
                }
                
            }
        }

        else if (plantedPlant != null && SeedSelectionUI.ActiveSelectedPlant == null &&
        (dead || growthStage >= maxGrowthStage))
        {
            if (dead)
            {
                Composter comp = FindAnyObjectByType<Composter>();
                if (comp != null && comp.isFull)
                {
                    if (comp.isTrashcan) NotificationManager.Instance.ShowNotification("Can't pick up more dead plants, the trashcan is already full!");
                    else NotificationManager.Instance.ShowNotification("Can't pick up more dead plants, the composter is already full!");
                    return;
                }
                isGrape = false;
            }
            // Oogsten
            HarvestPlant();
        }
    }

    private void HarvestPlant()
    {

        // Dode druif wordt gewoon opgeruimd zoals elke dode plant
        if (isGrape && !dead)
        {
            HarvestGrape();
            return;
        }


        if (plantedPlant != null)
        {

            if (dead)
            {
                // Dead plant → in hand
                SeedSelectionUI.ActiveSelectedTool = "deadPlant";
                SoundManager.Play(s => s.pickUpDeadPlant);
                Composter comp = FindAnyObjectByType<Composter>();
                if (comp != null)
                {
                    comp.ForceCompostScreenOn();
                }
                FindAnyObjectByType<Composter>()?.ShowDeadPlantHighlight();
            }

            else
            {
                Trophies.AddHarvest();

                int coins = plantedPlant.harvestCoins;

                if (composted == true)
                {
                    if (plantedPlant.seedType == "potato")
                    {
                        coins = coins + coins;
                    }
                    else
                    {
                        coins = coins + (coins / 2);
                    }   
                }

                if (isShiny == true)
                {
                    coins = coins * 5;
                    ShopManager.UnlockSeed("tomato");
                }

                // Met de zeis: 2 tarwe of mais, bemest 2x zoveel en shiny 5x zoveel
                int resources = 2;
                if (composted) resources *= 2;
                if (isShiny) resources *= 5;

                if (SeedSelectionUI.ActiveSelectedTool == "scythe" && plantedPlant.seedType == "wheat")
                {
                    SoundManager.Play(s => s.scythe);

                    // --- POPUP AANMAKEN ---
                    if (wheatPopupPrefab != null)
                    {
                        // Zoek canvas
                        Canvas canvas = FindFirstObjectByType<Canvas>();

                        if (canvas != null)
                        {
                            var popup = Instantiate(wheatPopupPrefab, canvas.transform);

                            // Popup positie = boven de plot
                            Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position);

                            popup.Show(resources, screenPos, isShiny ? SoundManager.EarnSound(true) : null);
                        }
                    }

                    CoinManager.Instance.AddWheat(resources);

                    if (PlayerPrefs.GetInt("animal_shop_unlocked", 0) == 0)
                    {
                        PlayerPrefs.SetInt("animal_shop_unlocked", 1);
                        PlayerPrefs.SetInt("chicken1_available", 1);
                        PlayerPrefs.Save();
                        NotificationManager.Instance.ShowNotification("The shopkeeper has expanded his store");
                    }
                }

                else if (SeedSelectionUI.ActiveSelectedTool == "scythe" && plantedPlant.seedType == "corn")
                {
                    SoundManager.Play(s => s.scythe);

                    // --- POPUP AANMAKEN ---
                    if (cornPopupPrefab != null)
                    {
                        // Zoek canvas
                        Canvas canvas = FindFirstObjectByType<Canvas>();

                        if (canvas != null)
                        {
                            var popup = Instantiate(cornPopupPrefab, canvas.transform);

                            // Popup positie = boven de plot
                            Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position);

                            popup.Show(resources, screenPos, isShiny ? SoundManager.EarnSound(true) : null);
                        }
                    }

                    CoinManager.Instance.AddCorn(resources);
                }

                else
                {
                    SoundManager.PlayHarvest(plantedPlant.seedType);

                    // --- POPUP AANMAKEN ---
                    if (popupPrefab != null)
                    {
                        // Zoek canvas
                        Canvas canvas = FindFirstObjectByType<Canvas>();

                        if (canvas != null)
                        {
                            var popup = Instantiate(popupPrefab, canvas.transform);

                            // Popup positie = boven de plot
                            Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position);

                            popup.Show(coins, screenPos, SoundManager.EarnSound(isShiny));
                        }
                    }

                    // Voeg coins toe
                    CoinManager.Instance.AddCoins(coins);
                }
            }
        }

        //// Reset plot
        //plantedPlant = null;
        //growthStage = 0;
        //dead = false;
        isWatered = false;
        //composted = false;
        //compostEffect.enabled = composted;

        ResetPlant();

        UpdateSprite();
    }

    public void PlantSeed(PlantData plant)
    {
        if (plant == null)
        {
            Debug.LogError("No PlantData assigned!");
            return;
        }

        // Check of je genoeg seeds hebt
        if (SeedManager.Instance.UseSeeds(plant.seedType, 1))
        {
            SoundManager.Play(s => s.plantSeed);

            plantedPlant = plant;
            growthStage = 1;
            chosenVariant = Random.Range(0, 4);

            ShinyRoll();

            if (SeedManager.Instance.GetSeeds(plant.seedType) == 0)
            {
                SeedSelectionUI.ActiveSelectedPlant = null;

                NotificationManager.Instance.ShowNotification($"You have no {plant.seedType} seeds left!");
            }
            
            Debug.Log($"Planted {plant.seedType}. Seeds left: {SeedManager.Instance.GetSeeds(plant.seedType)}");

            if (plant.seedType == "grape")
            {
                isGrape = true;
                grapeHarvestsDone = 0;

                // 25% kans op 1–4 harvests
                grapeMaxHarvests = Random.Range(1, 5);

                Debug.Log($"Grape planted: {grapeMaxHarvests} harvests possible.");
            }
            else
            {
                isGrape = false;
            }

            UpdateSprite();

            Trophies.CheckFullField(DayManager.Instance.allPlots);
        }
        else
        {
            SeedSelectionUI.ActiveSelectedPlant = null;

            NotificationManager.Instance.ShowNotification($"You have no {plant.seedType} seeds left!");
        }
    }

    // Dag wissel
    public void AdvanceDay()
    {
        if (plantedPlant != null && growthStage > 0 && !dead)
        {
            // Als niet water → dood
            if (!isWatered && growthStage < maxGrowthStage)
            {
                if (growthStage == 1)
                {
                    ResetPlant();
                }
                else
                {
                    if (plantedPlant.seedType != "carrot")
                    {
                        dead = true;

                        if (PlayerPrefs.GetInt("rainTalisman_available", 0) == 0)
                        {
                            PlayerPrefs.SetInt("rainTalisman_available", 1);
                            PlayerPrefs.Save();
                            NotificationManager.Instance.ShowNotification("You forgot to water your plant! A new talisman is available in the store", 3f);
                        }

                    }
                }
                    
            }

            if (plantedPlant != null && growthStage == maxGrowthStage)
            {
                ResetPlant();
                DayManager.Instance.anyPlantsEaten = true;
            }

            // Als wel water → groeien
            else if (isWatered && growthStage < maxGrowthStage)
            {
                growthStage++;
            }

            else if (plantedPlant != null && plantedPlant.seedType == "carrot" && !isWatered && growthStage < maxGrowthStage)
            {
                growthStage++;
            }

        }

        isWatered = false;

        UpdateSprite();
    }

    public void UpdateSprite()
    {

        compostEffect.enabled = composted;
        shinyEffect.enabled = isShiny;

        // 1. Ground
        groundRenderer.sprite = isWatered ? wetGroundSprite : dryGroundSprite;

        // 2. Plant ja of nee
        if (growthStage == 0 || plantedPlant == null)
        {
            plantRenderer.sprite = null;
            return;
        }

        // 3. Plant is dood? Toon dood
        if (dead)
        {
            plantRenderer.sprite = deadPlant;
            return;
        }

        // 4. Normale groei
        plantRenderer.sprite = plantedPlant.growthSprites[growthStage - 1];

        if (growthStage == 1)
        {
            plantRenderer.sprite = plantedPlant.seedVariants[chosenVariant];
        }
    }


    public PlantData GetPlantedPlant()
    {
        return plantedPlant;
    }

    public void SetEmpty()
    {
        plantedPlant = null;
        growthStage = 0;
        UpdateSprite();
    }

    public void ForcePlantState(PlantData plant, int stage)
    {
        plantedPlant = plant;
        growthStage = stage;
        UpdateSprite();
    }

    public void WaterPlant()
    {
        
        isWatered = true;
        UpdateSprite();
    }

    public void ResetPlant()
    {
        plantedPlant = null;
        growthStage = 0;
        dead = false;
        composted = false;
        compostEffect.enabled = composted;
        isShiny = false;
        shinyEffect.enabled = isShiny;
        isGrape = false;
        grapeMaxHarvests = 0;
        grapeHarvestsDone = 0;
    }

    public void ShinyRoll()
    {
        if (plantedPlant.seedType == "tomato")
        {
            if (Random.value <= (shinyChancePercent / 50f)) { isShiny = true; }
        }
        else if (Random.value <= (shinyChancePercent / 100f))
        {
            isShiny = true;
        }
    }

    private void HarvestGrape()
    {
        grapeHarvestsDone++;
        SoundManager.PlayHarvest("grape");

        Trophies.AddHarvest();

        int coins = 0;

        // Avond-per-dag winst
        switch (grapeHarvestsDone)
        {
            case 1: coins = 3; break;
            case 2: coins = 3; break;
            case 3: coins = 4; break;
            case 4: coins = 5; break;
        }
        
        if (composted == true)
        {
            switch (grapeHarvestsDone)
            {
                case 1: coins = 4; break;
                case 2: coins = 5; break;
                case 3: coins = 6; break;
                case 4: coins = 8; break;
            }
        }

        if (isShiny == true)
        {
            coins = coins * 5;
            ShopManager.UnlockSeed("tomato");
        }

        // Popup
        if (popupPrefab != null)
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                var popup = Instantiate(popupPrefab, canvas.transform);
                Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position);
                popup.Show(coins, screenPos, SoundManager.EarnSound(isShiny));
            }
        }

        // Coins toevoegen
        CoinManager.Instance.AddCoins(coins);

        // Check einde
        if (grapeHarvestsDone >= grapeMaxHarvests)
        {
            // Druif is klaar → reset
            ResetPlant();
            UpdateSprite();
            return;
        }

        // Nog harvests te gaan → growthStage -1 zodat hij morgen weer harvestbaar is
        if (growthStage > 1)
        {
            growthStage--;
        }

        // Maar hij moet nog steeds een druif zijn
        dead = false;
        isWatered = false;

        UpdateSprite();
    }


}
