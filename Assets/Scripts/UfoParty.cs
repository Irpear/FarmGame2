using UnityEngine;
using UnityEngine.UI;

// Het ufofeest na een graancirkel: het hele scherm in één felle kleur, en overal ufo's.
// Op elke ufo kun je één keer per vlucht tikken, dan hoor je de alien.
public class UfoParty : NightShow
{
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
    public bool colored = true;
    [Tooltip("Zoveel lichter wordt de donkere nacht, zodat de kleur knalt")]
    public float brightness = 1.6f;

    [Header("Geluid")]
    [Tooltip("Om de zoveel seconden hoor je er weer een langskomen")]
    public float soundInterval = 0.5f;

    private class Flyer
    {
        public Image image;
        public float scale, start, time, curve, phase;
        public Vector2 from, to;
        public bool flying;
    }

    private Flyer[] flyers;
    private ScreenColor screenColor;
    private float nextSound;

    protected override void Create()
    {
        flyers = new Flyer[count];
        for (int i = 0; i < count; i++)
        {
            // Van klein naar groot, dan vliegen de grote vooraan. Er zijn meer kleine dan grote.
            float t = count > 1 ? i / (count - 1f) : 1f;
            float scale = Mathf.Lerp(size.x, size.y, t * t);
            flyers[i] = new Flyer { scale = scale, image = AddUfo($"Ufo {i + 1}", scale) };
        }

        if (colored) screenColor = new ScreenColor(transform);
    }

    protected override void OnBegin(Color color, Camera camera)
    {
        nextSound = 0.5f;

        // Ze beginnen niet allemaal tegelijk: de zwerm groeit terwijl je omhoog gaat
        foreach (Flyer flyer in flyers) Plan(flyer, Random.Range(0.1f, nightTransition.panDuration + 0.5f));

        if (screenColor == null) return;
        screenColor.Begin(camera);
        screenColor.SetColor(color);
    }

    protected override void OnEnd()
    {
        screenColor?.End();
    }

    private void OnDestroy()
    {
        screenColor?.Destroy();
    }

    private void Plan(Flyer flyer, float start)
    {
        // Een willekeurige richting, door een willekeurig punt van het scherm, van net buiten beeld tot net buiten beeld
        Vector2 half = ScreenSize / 2f;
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
        flyer.flying = start + flyer.time < EndTime; // aan het eind komen er geen nieuwe meer bij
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

    protected override void OnFrame()
    {
        foreach (Flyer flyer in flyers)
        {
            if (!flyer.flying) continue;

            float t = (Clock - flyer.start) / flyer.time;
            if (t >= 1f) Plan(flyer, Clock + Random.Range(0f, 0.25f));
            else if (t >= 0f) Show(flyer, t);
        }

        if (Clock >= nextSound && Clock < EndTime - 2f)
        {
            SoundManager.Play(s => s.ufoParty, Random.Range(0.6f, 1f));
            nextSound = Clock + soundInterval * Random.Range(0.7f, 1.3f);
        }

        screenColor?.SetStrength(nightTransition.Progress, brightness);
    }

    private void Show(Flyer flyer, float t)
    {
        Vector2 direction = (flyer.to - flyer.from).normalized;
        Vector2 side = new Vector2(-direction.y, direction.x);

        Vector2 position = Vector2.LerpUnclamped(flyer.from, flyer.to, t)
            + side * (flyer.curve * 4f * t * (1f - t) + Mathf.Sin((Clock + flyer.phase) * 9f) * 15f);

        Blink(flyer.image, frameTime, flyer.phase);
        Place(flyer.image, position, -direction.x * 14f + Mathf.Sin((Clock + flyer.phase) * 5f) * 8f);
    }

    protected override void OnTapped(Image image)
    {
        image.raycastTarget = false; // één keer per vlucht
        SoundManager.Play(s => s.alien);
    }
}
