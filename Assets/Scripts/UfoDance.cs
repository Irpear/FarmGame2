using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Echte graancirkel: de ufo's dansen in figuren (cirkel, hart en graanhalm), terwijl de kleuren rustig verlopen.
// Tik je op een ufo, dan giechelt hij en maakt hij een rondje.
public class UfoDance : NightShow
{
    [Header("Dans")]
    [Tooltip("Zo groot als de gewone ufo = 1")]
    public float ufoScale = 0.33f;
    [Tooltip("Zoveel seconden van de tijd van een figuur wordt gebruikt om er naartoe te vliegen")]
    public float moveTime = 0.9f;
    public float frameTime = 0.375f; // in de maat van het dansmuziekje

    [Header("Kleur")]
    [Tooltip("Zoveel kleurenrondjes per seconde. Houd dit langzaam, snel wisselen is onprettig voor de ogen.")]
    public float colorSpeed = 0.1f;
    public float brightness = 1.6f;

    private const int Count = 38;

    private readonly Image[] ufos = new Image[Count];
    private readonly Vector2[] start = new Vector2[Count];
    private readonly Vector2[] end = new Vector2[Count];
    private readonly float[] tapped = new float[Count];
    private Vector3[][] figures; // x, y en hoe schuin hij hangt, 1 = de breedte van het scherm
    private ScreenColor screenColor;
    private float firstHue;
    private bool started;

    protected override void Create()
    {
        for (int i = 0; i < Count; i++) ufos[i] = AddUfo($"Ufo {i + 1}", ufoScale);
        figures = new[] { Circle(), Heart(), Wheat() };
        screenColor = new ScreenColor(transform);
    }

    protected override void OnBegin(Color color, Camera camera)
    {
        started = false;
        firstHue = Random.value;
        screenColor.Begin(camera);

        // Iedereen vliegt naar een plek in de buurt, anders wordt het een kluwen
        for (int f = 1; f < figures.Length; f++)
        {
            float switchTime = HoldStart + f * duration / figures.Length + moveTime / 2f;
            MatchNearest(f, switchTime);
        }

        float outside = ScreenSize.magnitude / 2f + imageSize.x * ufoScale;
        for (int i = 0; i < Count; i++)
        {
            tapped[i] = -10f;
            start[i] = Random.insideUnitCircle.normalized * outside;
            end[i] = Random.insideUnitCircle.normalized * outside;
            ufos[i].raycastTarget = true;
        }
    }

    protected override void OnEnd() => screenColor.End();

    private void OnDestroy() => screenColor?.Destroy();

    protected override void OnFrame()
    {
        screenColor.SetColor(Color.HSVToRGB(Mathf.Repeat(firstHue + Clock * colorSpeed, 1f), 0.85f, 1f));
        screenColor.SetStrength(nightTransition.Progress, brightness);

        if (!started && Clock >= HoldStart)
        {
            started = true;
            SoundManager.Play(s => s.ufoDance);
        }

        float figureTime = duration / figures.Length;
        int current = Mathf.Clamp(Mathf.FloorToInt((Clock - HoldStart) / figureTime), 0, figures.Length - 1);
        float figureStart = HoldStart + current * figureTime;

        for (int i = 0; i < Count; i++)
        {
            float late = i * 0.008f; // net na elkaar, dat danst mooier
            Vector3 place = Pose(current, i, Clock);

            if (current > 0) place = Vector3.Lerp(Pose(current - 1, i, Clock), place, Between(figureStart + late, figureStart + moveTime + late));
            else place = Vector3.Lerp(start[i], place, Between(HoldStart - 1.4f + late, HoldStart + 0.1f + late));

            place = Vector3.Lerp(place, end[i], Between(HoldEnd + late, HoldEnd + 1.2f + late));

            float spin = Mathf.SmoothStep(0f, 360f, (Clock - tapped[i]) / 0.7f);
            Blink(ufos[i], frameTime, i % 2 * frameTime);
            Place(ufos[i], place, place.z + spin);
        }
    }

    // Waar hoort deze ufo nu in dit figuur? Elk figuur beweegt op zijn eigen manier.
    private Vector3 Pose(int figure, int i, float time)
    {
        Vector3 point = figures[figure][i];
        float beat = Mathf.Abs(Mathf.Sin((time - HoldStart) * Mathf.PI / 0.75f)); // stuitert mee op de maat
        float turn = 0f, scale = 1f;

        if (figure == 0) turn = (i < 24 ? 1f : -1f) * time * 40f; // de twee ringen draaien tegen elkaar in
        else if (figure == 1) scale = 0.95f + 0.09f * beat;        // het hart klopt
        else turn = Mathf.Sin((time - HoldStart) * Mathf.PI / 1.5f) * 6f; // de halm wuift in de wind

        scale *= Mathf.Min(ScreenSize.x, ScreenSize.y * 0.6f); // past ook op een breed scherm
        Vector2 position = Quaternion.Euler(0f, 0f, turn) * (new Vector2(point.x, point.y) * scale);
        position.y += figure == 1 ? 0f : beat * 14f;
        return new Vector3(position.x, position.y, point.z);
    }

    // Ruilt plekken in dit figuur om, net zo lang tot de ufo's samen zo min mogelijk hoeven te vliegen
    private void MatchNearest(int figure, float time)
    {
        Vector2[] from = new Vector2[Count];
        Vector2[] to = new Vector2[Count];
        for (int i = 0; i < Count; i++)
        {
            from[i] = Pose(figure - 1, i, time);
            to[i] = Pose(figure, i, time);
        }

        bool changed = true;
        for (int round = 0; changed && round < 50; round++)
        {
            changed = false;
            for (int a = 0; a < Count; a++)
            {
                for (int b = a + 1; b < Count; b++)
                {
                    float now = (from[a] - to[a]).sqrMagnitude + (from[b] - to[b]).sqrMagnitude;
                    float swapped = (from[a] - to[b]).sqrMagnitude + (from[b] - to[a]).sqrMagnitude;
                    if (swapped >= now - 1f) continue;

                    (to[a], to[b]) = (to[b], to[a]);
                    (figures[figure][a], figures[figure][b]) = (figures[figure][b], figures[figure][a]);
                    changed = true;
                }
            }
        }
    }

    private static Vector3[] Circle()
    {
        Vector3[] points = new Vector3[Count];
        for (int i = 0; i < Count; i++)
        {
            bool outer = i < 24;
            float angle = (outer ? i / 24f : (i - 24) / (Count - 24f)) * 2f * Mathf.PI;
            points[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (outer ? 0.41f : 0.23f);
        }
        return points;
    }

    private static Vector3[] Heart()
    {
        // Eerst heel fijn, en daar dan punten uit kiezen die even ver uit elkaar liggen
        const int fine = 720;
        Vector2[] line = new Vector2[fine + 1];
        float[] length = new float[fine + 1];
        for (int i = 0; i <= fine; i++)
        {
            float t = i / (float)fine * 2f * Mathf.PI;
            line[i] = new Vector2(
                16f * Mathf.Pow(Mathf.Sin(t), 3f),
                13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t) + 2.5f) * 0.0265f;
            if (i > 0) length[i] = length[i - 1] + Vector2.Distance(line[i - 1], line[i]);
        }

        Vector3[] points = new Vector3[Count];
        for (int i = 0, f = 0; i < Count; i++)
        {
            while (length[f] < length[fine] * i / Count) f++;
            points[i] = line[f];
        }
        return points;
    }

    private static Vector3[] Wheat()
    {
        List<Vector3> points = new List<Vector3>();

        // Van boven naar beneden: de punt, de aar met korrels links en rechts, de steel en twee blaadjes
        points.Add(new Vector3(0f, 0.70f, 0f));
        for (int i = 0; i < 9; i++)
        {
            float y = 0.63f - i * 0.072f;
            points.Add(new Vector3(-0.068f, y, -32f));
            points.Add(new Vector3(0.068f, y, 32f));
        }
        for (int i = 0; i < 11; i++) points.Add(new Vector3(0f, -0.04f - i * 0.062f, 0f));
        for (int i = 1; i <= 4; i++)
        {
            points.Add(new Vector3(-0.072f * i, -0.42f + 0.05f * i, -30f));
            points.Add(new Vector3(0.072f * i, -0.27f + 0.05f * i, 30f));
        }
        return points.ToArray();
    }

    protected override void OnTapped(Image image)
    {
        image.raycastTarget = false;
        tapped[System.Array.IndexOf(ufos, image)] = Clock;
        SoundManager.Play(s => s.alien);
    }
}
