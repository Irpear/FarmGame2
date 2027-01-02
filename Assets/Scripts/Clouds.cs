using System.Collections.Generic;
using UnityEngine;

// Laat wolken langs de lucht van de boerderij drijven. Elke dag wordt opnieuw geloot:
// geen wolken, een paar wolken of een bewolkte dag.
//
// SkyMask (onder Background) zorgt dat de wolken alleen in de blauwe lucht te zien zijn,
// en dus achter het gras langsgaan. Boven de boerderij loopt hij nog een stukje door, zodat een wolk die over
// de bovenrand steekt ook heel blijft als de camera naar de nacht beweegt.
public class Clouds : MonoBehaviour
{
    public Sprite[] cloudSprites;

    [Header("Hoe vaak komt welke dag voor? (de rest is een paar wolken)")]
    [Range(0f, 1f)] public float clearDayChance = 0.25f;
    [Range(0f, 1f)] public float cloudyDayChance = 0.3f;

    [Header("Seconden tussen twee wolken (min, max)")]
    public Vector2 fewCloudsGap = new Vector2(25f, 50f);
    public Vector2 cloudyGap = new Vector2(15f, 30f);

    [Header("De wolken zelf (min, max)")]
    public Vector2 size = new Vector2(0.32f, 0.48f);
    public Vector2 speed = new Vector2(0.25f, 0.45f);
    [Tooltip("Afstand van het midden van de wolk tot de bovenkant van het scherm (het scherm is ongeveer 31 hoog).\n" +
             "0 = half in beeld, onder de 0 = alleen de onderkant is nog te zien.")]
    public Vector2 distanceFromTop = new Vector2(-0.5f, 3.5f);

    [Header("Easter egg: kattenwolk")]
    public Sprite catSprite;
    [Range(0f, 1f), Tooltip("0.005 = 1 op de 200 wolken. Zet hem even op 1 om te testen.")]
    public float catChance = 0.005f;
    public float catSize = 0.34f;
    [Range(0f, 1f), Tooltip("Vaste hoogte in de blauwe lucht: 0 = bij de heuvel, 0.5 = precies in het midden, 1 = bovenaan")]
    public float catHeight = 0.5f;
    [Tooltip("Snelheid als de speler hem roept door vaak op het handje te tikken (HandTaps)")]
    public float calledCatSpeed = 0.7f;
    [Range(0f, 1f), Tooltip("Hoe ver de top van de heuvel onder de bovenkant van de achtergrond ligt (deel van de hele tekening)")]
    public float hillTop = 0.178f;

    public NightTransition nightTransition;

    private enum Sky { Clear, Few, Cloudy }

    private class Cloud
    {
        public Transform transform;
        public SpriteRenderer image;
        public float speed;
        public float halfWidth;
        public bool isCat;
    }

    // Static: na een bezoekje aan de winkel is het nog steeds hetzelfde weer
    private static int skyDay = -1;
    private static Sky sky;
    private static float direction = 1f;

    private readonly List<Cloud> clouds = new List<Cloud>();
    private readonly Dictionary<Sprite, Material> materials = new Dictionary<Sprite, Material>();
    private float untilNext;
    private int lastSprite = -1;
    private int shownDay;
    private Vector2 screenCenter;
    private float halfScreen;
    private float screenTop;

    private void Start()
    {
        Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        screenCenter = cam.transform.position;
        halfScreen = cam.orthographicSize * cam.aspect;
        screenTop = screenCenter.y + cam.orthographicSize;

        ShowDay();
    }

    private void Update()
    {
        // Nieuwe dag: pas wisselen als de nachtlucht in beeld is, dan zie je de wolken niet verspringen
        if (shownDay != DayManager.Instance.currentDay && !nightTransition.IsMovingUp)
            ShowDay();

        for (int i = clouds.Count - 1; i >= 0; i--)
        {
            Cloud cloud = clouds[i];
            cloud.transform.position += Vector3.right * (direction * cloud.speed * Time.deltaTime);

            if ((cloud.transform.position.x - screenCenter.x) * direction > halfScreen + cloud.halfWidth)
            {
                Destroy(cloud.transform.gameObject);
                clouds.RemoveAt(i);
            }
        }

        if (sky == Sky.Clear) return;

        untilNext -= Time.deltaTime;
        if (untilNext <= 0f)
        {
            AddCloud(0f);
            untilNext = NextGap();
        }
    }

    // Laat meteen een kattenwolk het beeld in drijven, ook op een dag zonder wolken
    public void CallCat()
    {
        if (catSprite != null && !clouds.Exists(c => c.isCat)) PlaceCat(calledCatSpeed, 0f);
    }

    private void ShowDay()
    {
        shownDay = DayManager.Instance.currentDay;

        if (skyDay != shownDay)
        {
            skyDay = shownDay;
            float roll = Random.value;
            sky = roll < clearDayChance ? Sky.Clear : roll < clearDayChance + cloudyDayChance ? Sky.Cloudy : Sky.Few;
            direction = Random.value < 0.5f ? -1f : 1f;
        }

        foreach (Cloud cloud in clouds) Destroy(cloud.transform.gameObject);
        clouds.Clear();
        if (sky == Sky.Clear) return;

        // Alsof de wolken al een tijdje langsdrijven, anders is de lucht elke ochtend eerst leeg
        float slowest = Mathf.Max(0.01f, Mathf.Min(speed.x, speed.y));
        float time = 2f * (halfScreen + 5f) / slowest + Random.Range(0f, NextGap());
        while (time > 0f)
        {
            AddCloud(time);
            time -= NextGap();
        }
        untilNext = -time;
    }

    private float NextGap()
    {
        Vector2 gap = sky == Sky.Cloudy ? cloudyGap : fewCloudsGap;
        return Mathf.Max(1f, Random.Range(gap.x, gap.y));
    }

    // secondsAgo: zo lang geleden kwam deze wolk het scherm binnen
    private void AddCloud(float secondsAgo)
    {
        if (cloudSprites.Length == 0) return;

        // Nooit twee katten tegelijk
        Cloud visibleCat = clouds.Find(c => c.isCat);
        if (visibleCat == null && catSprite != null && Random.value < catChance)
        {
            // De langzaamste van allemaal, zo haalt hij geen wolk in en blijft hij goed te herkennen
            PlaceCat(Mathf.Min(speed.x, speed.y), secondsAgo);
            return;
        }

        // Niet twee keer achter elkaar dezelfde
        int index = Random.Range(0, cloudSprites.Length);
        if (index == lastSprite) index = (index + 1) % cloudSprites.Length;
        lastSprite = index;

        float nearness = Random.value; // grote wolken lijken dichterbij: die gaan sneller en voor de andere langs
        float scale = Mathf.Lerp(size.x, size.y, nearness);
        Sprite sprite = cloudSprites[index];

        float height = screenTop - Random.Range(distanceFromTop.x, distanceFromTop.y);

        // Wit voor wit zie je niet: zolang de kat er is blijven de andere wolken erboven
        if (visibleCat != null)
            height = Mathf.Max(height, visibleCat.image.bounds.max.y + sprite.bounds.extents.y * scale);

        PlaceCloud(sprite, scale, Mathf.Lerp(speed.x, speed.y, nearness), height, -0.1f * nearness, secondsAgo, false);
    }

    private void PlaceCat(float catSpeed, float secondsAgo)
    {
        float halfHeight = catSprite.bounds.extents.y * catSize;
        Bounds farm = nightTransition.farmBackground.bounds;
        float hill = farm.max.y - hillTop * farm.size.y;
        float y = Mathf.Lerp(hill, Mathf.Min(screenTop, farm.max.y), catHeight);
        PlaceCloud(catSprite, catSize, catSpeed, Mathf.Min(y, screenTop - halfHeight), -0.2f, secondsAgo, true);
    }

    // Elke tekening een eigen materiaal. Met één gedeeld materiaal tekent Unity verschillende wolken
    // in één keer, en krijgen ze allemaal de vorm van de eerste (de kat miste dan zijn kop).
    private Material GetMaterial(Sprite sprite, Material original)
    {
        if (!materials.TryGetValue(sprite, out Material material))
        {
            material = new Material(original);
            materials[sprite] = material;
        }
        return material;
    }

    private void OnDestroy()
    {
        foreach (Material material in materials.Values) Destroy(material);
    }

    private void PlaceCloud(Sprite sprite, float scale, float cloudSpeed, float height, float depth, float secondsAgo, bool isCat)
    {
        Cloud cloud = new Cloud
        {
            speed = cloudSpeed,
            halfWidth = sprite.bounds.extents.x * scale,
            isCat = isCat
        };

        float travelled = cloud.speed * secondsAgo - halfScreen - cloud.halfWidth;
        if (travelled > halfScreen + cloud.halfWidth) return; // al voorbij

        SpriteRenderer image = new GameObject(isCat ? "CatCloud" : "Cloud").AddComponent<SpriteRenderer>();
        image.sprite = sprite;
        image.flipX = !isCat && Random.value < 0.5f;
        image.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        image.sharedMaterial = GetMaterial(sprite, image.sharedMaterial);

        cloud.image = image;
        cloud.transform = image.transform;
        cloud.transform.SetParent(transform, false);
        cloud.transform.localScale = new Vector3(scale, scale, 1f);
        cloud.transform.position = new Vector3(
            screenCenter.x + direction * travelled,
            height,
            transform.position.z + depth);
        clouds.Add(cloud);

        if (isCat)
        {
            image.gameObject.AddComponent<BoxCollider2D>().size = sprite.bounds.size;
            image.gameObject.AddComponent<CatCloud>();
        }
    }
}
