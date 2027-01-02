using UnityEngine;
using UnityEngine.UI;

// Echte graancirkel: het wordt donker en een reusachtige ufo schuift langzaam over het scherm,
// met kleintjes eromheen. De nacht trilt ervan.
public class Mothership : NightShow
{
    [Header("Moederschip")]
    [Tooltip("Breedte ten opzichte van het scherm, 1 = precies zo breed als het scherm")]
    public float width = 1.7f;
    [Tooltip("Hoogte in beeld, 0 = het midden")]
    public float height = 170f;
    public float frameTime = 0.55f;
    [Range(0f, 1f)] public float darkness = 0.6f;
    [Tooltip("Zoveel trilt de nacht als hij recht voor je hangt")]
    public float shake = 9f;

    [Header("Kleintjes eromheen")]
    public int escorts = 14;
    public Vector2 escortSize = new Vector2(0.3f, 0.5f);

    private Image dark;
    private Image ship;
    private Image[] small;
    private Vector2[] places; // ten opzichte van het moederschip, 1 = halve breedte en halve hoogte
    private float direction;
    private bool started;

    protected override void Create()
    {
        dark = AddImage("Dark", null, Vector2.one, false);
        ship = AddUfo("Mothership", 1f);
        ship.raycastPadding = Vector4.zero;

        small = new Image[escorts];
        places = new Vector2[escorts];
        for (int i = 0; i < escorts; i++)
        {
            small[i] = AddUfo($"Ufo {i + 1}", Random.Range(escortSize.x, escortSize.y));

            // In een ring eromheen, om en om wat dichterbij en verder weg
            float angle = (i + Random.Range(-0.25f, 0.25f)) / escorts * 2f * Mathf.PI;
            places[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (i % 2 == 0 ? 1.15f : 1.45f);
        }
    }

    protected override void OnBegin(Color color, Camera camera)
    {
        direction = Random.value < 0.5f ? -1f : 1f;
        started = false;
        ship.raycastTarget = true;
        foreach (Image ufo in small) ufo.raycastTarget = true;
    }

    protected override void OnFrame()
    {
        dark.rectTransform.sizeDelta = ScreenSize * 1.1f;
        dark.color = new Color(0f, 0f, 0f, darkness * nightTransition.Progress);
        Place(dark, Vector2.zero);

        float from = HoldStart - 0.5f, to = HoldEnd + 0.2f;
        if (Clock < from) return;

        if (!started)
        {
            started = true;
            SoundManager.Play(s => s.mothership);
        }

        float t = Mathf.InverseLerp(from, to, Clock);
        Vector2 half = new Vector2(ScreenSize.x * width, ScreenSize.x * width * imageSize.y / imageSize.x) / 2f;

        // Ook de kleintjes moeten aan het begin en het eind uit beeld zijn
        float path = t * 2f - 1f;
        float outside = ScreenSize.x / 2f + half.x * 1.45f + imageSize.x * escortSize.y;
        path = 0.55f * path + 0.45f * path * path * path; // in het midden het langzaamst
        Vector2 position = new Vector2(direction * path * outside, height + Mathf.Sin(Clock * 0.9f) * 25f);

        ship.rectTransform.localScale = Vector3.one * (half.x * 2f / imageSize.x);
        Blink(ship, frameTime);
        Place(ship, position, Mathf.Sin(Clock * 0.7f) * 2f);

        for (int i = 0; i < small.Length; i++)
        {
            Vector2 sway = new Vector2(Mathf.Sin(Clock * 1.3f + i * 1.9f), Mathf.Sin(Clock * 1.9f + i * 2.7f)) * 32f;
            Blink(small[i], 0.3f, i * 0.37f);
            Place(small[i], position + Vector2.Scale(places[i], half) + sway, Mathf.Sin(Clock * 2f + i) * 7f);
        }

        float near = Mathf.Sin(t * Mathf.PI);
        nightTransition.Shake = shake * near * near * (0.5f + 0.5f * Mathf.Sin(Clock * 47f) * Mathf.Sin(Clock * 31f));
    }

    protected override void OnEnd()
    {
        nightTransition.Shake = 0f;
    }

    protected override void OnTapped(Image image)
    {
        image.raycastTarget = false;
        if (image == ship) SoundManager.Play(s => s.mothershipAlien);
        else SoundManager.Play(s => s.alien);
    }
}
