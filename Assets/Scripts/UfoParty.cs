using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Het ufofeest na een graancirkel (CropCircles): het hele scherm in één felle kleur, en overal ufo's.
// Op elke ufo kun je één keer per vlucht tikken, dan hoor je de alien.
// Staat op een eigen laag boven alles en beweegt met de camera mee.
public class UfoParty : MonoBehaviour, IPointerDownHandler
{
    [Header("Feest")]
    [Tooltip("Zo lang blijft de nachtlucht in beeld (gewone nacht: Hold Duration bij Night Transition)")]
    public float duration = 6f;

    [Header("Ufo's")]
    [Tooltip("Zoveel ufo's zijn er tegelijk bezig")]
    public int count = 60;
    [Tooltip("Kleinste en grootste, 1 = zo groot als de gewone ufo")]
    public Vector2 size = new Vector2(0.3f, 1.4f);
    [Tooltip("Snelste en langzaamste vlucht van hoek tot hoek door het beeld (seconden)")]
    public Vector2 flightTime = new Vector2(1f, 2.2f);
    [Tooltip("Zoveel kan een vlucht afbuigen")]
    public float maxCurve = 350f;
    [Tooltip("Lampjes wisselen (seconden). Niet korter dan 0.2: veel snel geknipper tegelijk is gevaarlijk voor mensen met epilepsie.")]
    public float frameTime = 0.3f;

    [Header("Kleur")]
    [Tooltip("Zoveel lichter wordt de donkere nacht, zodat de kleur knalt")]
    public float brightness = 1.6f;

    [Header("Geluid")]
    [Tooltip("Om de zoveel seconden hoor je er weer een langskomen")]
    public float soundInterval = 0.5f;

    [Header("Onderdelen")]
    public Sprite[] frames;
    public Vector2 imageSize = new Vector2(300f, 190f);
    public NightTransition nightTransition;

    private class Flyer
    {
        public Image image;
        public float scale, start, time, curve, phase;
        public Vector2 from, to;
        public bool flying;
    }

    private Flyer[] flyers;
    private Volume volume;
    private ColorAdjustments light;
    private ChannelMixer mixer;
    private UniversalAdditionalCameraData cameraData;
    private Transform cam;
    private RectTransform rect;

    private bool playing;
    private float clock;
    private float endTime;
    private float nextSound;

    public void StartParty(Color color, Camera camera)
    {
        if (flyers == null) Create();

        cam = camera.transform;
        cameraData = camera.GetUniversalAdditionalCameraData();
        cameraData.renderPostProcessing = true; // alleen tijdens het feest, dat scheelt rekenwerk
        SetColor(color);
        volume.weight = 0f;
        volume.gameObject.SetActive(true);

        clock = 0f;
        endTime = nightTransition.panDuration * 2f + duration;
        nextSound = 0.5f;

        // Ze beginnen niet allemaal tegelijk: de zwerm groeit terwijl je omhoog gaat
        foreach (Flyer flyer in flyers) Plan(flyer, Random.Range(0.1f, nightTransition.panDuration + 0.5f));

        playing = true;
        Follow();
    }

    public void StopParty()
    {
        if (!playing) return;

        playing = false;
        foreach (Flyer flyer in flyers) flyer.image.enabled = false;
        volume.gameObject.SetActive(false);
        cameraData.renderPostProcessing = false;
    }

    // Alles wordt pas gemaakt bij het eerste feest
    private void Create()
    {
        rect = (RectTransform)transform;

        flyers = new Flyer[count];
        for (int i = 0; i < count; i++)
        {
            GameObject ufo = new GameObject($"Ufo {i + 1}", typeof(Image)) { layer = gameObject.layer };
            ufo.transform.SetParent(transform, false);

            // Van klein naar groot, dan vliegen de grote vooraan. Er zijn meer kleine dan grote.
            float t = count > 1 ? i / (count - 1f) : 1f;
            Flyer flyer = new Flyer { image = ufo.GetComponent<Image>(), scale = Mathf.Lerp(size.x, size.y, t * t) };
            flyer.image.enabled = false;
            flyer.image.raycastPadding = Vector4.one * -60f; // ruim raak, ze zijn snel
            flyer.image.rectTransform.sizeDelta = imageSize;
            flyer.image.rectTransform.localScale = Vector3.one * flyer.scale;
            flyers[i] = flyer;
        }

        GameObject holder = new GameObject("UfoPartyColor");
        holder.transform.SetParent(transform, false);
        volume = holder.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        light = volume.profile.Add<ColorAdjustments>(false);
        light.postExposure.overrideState = true;
        mixer = volume.profile.Add<ChannelMixer>(true);
    }

    // Alleen hoe licht iets is blijft over, en dat in één kleur. Wit wordt precies deze kleur, zwart blijft zwart.
    // (Saturation op -100 met een Color Filter kan niet: Unity haalt de kleur pas weg ná het filter.)
    private void SetColor(Color color)
    {
        color = color.linear; // hier wordt met lineaire kleuren gerekend, anders wordt het flets
        const float red = 30f, green = 45f, blue = 25f; // procent, zoveel telt elke kleur mee voor de lichtheid

        mixer.redOutRedIn.value = red * color.r;
        mixer.redOutGreenIn.value = green * color.r;
        mixer.redOutBlueIn.value = blue * color.r;

        mixer.greenOutRedIn.value = red * color.g;
        mixer.greenOutGreenIn.value = green * color.g;
        mixer.greenOutBlueIn.value = blue * color.g;

        mixer.blueOutRedIn.value = red * color.b;
        mixer.blueOutGreenIn.value = green * color.b;
        mixer.blueOutBlueIn.value = blue * color.b;
    }

    private void OnDestroy()
    {
        if (volume != null) Destroy(volume.profile);
    }

    private void Plan(Flyer flyer, float start)
    {
        // Een willekeurige richting, door een willekeurig punt van het scherm, van net buiten beeld tot net buiten beeld
        Vector2 half = nightTransition.nightView.rect.size / 2f;
        Vector2 edge = half + Vector2.one * (imageSize.x * flyer.scale * 0.5f + 30f);
        Vector2 middle = new Vector2(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y));
        float angle = Random.Range(0f, 2f * Mathf.PI);
        Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        flyer.from = middle - direction * DistanceToEdge(middle, -direction, edge);
        flyer.to = middle + direction * DistanceToEdge(middle, direction, edge);

        // Een kort stukje langs een hoek duurt ook korter
        float distance = Vector2.Distance(flyer.from, flyer.to) / (2f * half.magnitude);
        flyer.start = start;
        flyer.time = Random.Range(flightTime.x, flightTime.y) * Mathf.Max(0.3f, distance);
        flyer.curve = Random.Range(-maxCurve, maxCurve) * distance;
        flyer.phase = Random.value * 10f;
        flyer.flying = start + flyer.time < endTime; // aan het eind komen er geen nieuwe meer bij
        flyer.image.enabled = false;
        flyer.image.raycastTarget = true;
    }

    // Hoe ver is het vanaf dit punt in deze richting tot de rand?
    private static float DistanceToEdge(Vector2 point, Vector2 direction, Vector2 edge)
    {
        float x = (edge.x - point.x * Mathf.Sign(direction.x)) / Mathf.Max(0.001f, Mathf.Abs(direction.x));
        float y = (edge.y - point.y * Mathf.Sign(direction.y)) / Mathf.Max(0.001f, Mathf.Abs(direction.y));
        return Mathf.Min(x, y);
    }

    private void Update()
    {
        if (!playing) return;

        clock += Mathf.Min(Time.deltaTime, 0.05f);

        foreach (Flyer flyer in flyers)
        {
            if (!flyer.flying) continue;

            float t = (clock - flyer.start) / flyer.time;
            if (t >= 1f) Plan(flyer, clock + Random.Range(0f, 0.25f));
            else if (t >= 0f) Show(flyer, t);
        }

        if (clock >= nextSound && clock < endTime - 2f)
        {
            SoundManager.Play(s => s.ufoParty, Random.Range(0.6f, 1f));
            nextSound = clock + soundInterval * Random.Range(0.7f, 1.3f);
        }
    }

    // Na de camera, die beweegt in NightTransition
    private void LateUpdate()
    {
        if (playing) Follow();
    }

    private void Follow()
    {
        Vector3 position = transform.position;
        transform.position = new Vector3(cam.position.x, cam.position.y, position.z);
        rect.sizeDelta = nightTransition.nightView.rect.size;

        // De kleur komt op terwijl je omhoog gaat en verdwijnt op de terugweg
        float height = nightTransition.Progress;
        volume.weight = Mathf.SmoothStep(0f, 1f, height * 1.8f);
        light.postExposure.value = brightness * Mathf.SmoothStep(0f, 1f, height);
    }

    private void Show(Flyer flyer, float t)
    {
        Vector2 direction = (flyer.to - flyer.from).normalized;
        Vector2 side = new Vector2(-direction.y, direction.x);

        Vector2 position = Vector2.LerpUnclamped(flyer.from, flyer.to, t)
            + side * (flyer.curve * 4f * t * (1f - t) + Mathf.Sin((clock + flyer.phase) * 9f) * 15f);

        RectTransform ufo = flyer.image.rectTransform;
        ufo.localPosition = position;
        ufo.localRotation = Quaternion.Euler(0f, 0f, -direction.x * 14f + Mathf.Sin((clock + flyer.phase) * 5f) * 8f);
        flyer.image.sprite = frames[(int)((clock + flyer.phase) / frameTime) % frames.Length];
        flyer.image.enabled = true;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        foreach (Flyer flyer in flyers)
        {
            if (flyer.image.gameObject != eventData.pointerCurrentRaycast.gameObject) continue;

            flyer.image.raycastTarget = false; // één keer per vlucht
            SoundManager.Play(s => s.alien);
            return;
        }
    }
}
