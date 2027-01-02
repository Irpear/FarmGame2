using UnityEngine;
using UnityEngine.UI;

// Echte graancirkel: een ufo straalt de auto van de boerderij omhoog en neemt hem mee de nacht in.
// De volgende dag staat de auto op zijn kop (zie StrangeCar). Tikken op de auto: toeteren.
public class Abduction : NightShow
{
    [Header("Ontvoering")]
    [Tooltip("Zo lang duurt het op de boerderij, daarna gaat de camera omhoog")]
    public float introDuration = 3.4f;
    public float ufoScale = 1.5f;
    public float frameTime = 0.25f;
    [Tooltip("Zo ver hangt de ufo boven de auto op de boerderij, en in de lucht")]
    public float hoverHeight = 430f;
    public float carryHeight = 270f;
    [Tooltip("Graden per seconde")]
    public float carSpin = 75f;

    public Image car;       // de echte auto op de boerderij
    public Sprite beamSprite;

    private Image beam;
    private Image flyingCar;
    private Image ufo;
    private Vector2 carPlace;
    private float firstAngle;
    private float direction;
    private int sounds;

    public override float IntroDuration => introDuration;

    protected override void Create()
    {
        beam = AddImage("Beam", beamSprite, Vector2.one, false);
        flyingCar = AddImage("Car", car.sprite, car.rectTransform.rect.size);
        flyingCar.raycastPadding = Vector4.zero;
        ufo = AddUfo("Ufo", ufoScale);
    }

    protected override void OnBegin(Color color, Camera camera)
    {
        // De auto op de boerderij verdwijnt, een kopie op dezelfde plek gaat de lucht in
        carPlace = transform.InverseTransformPoint(car.transform.position);
        firstAngle = car.transform.localEulerAngles.z;
        car.enabled = false;
        StrangeDay.Begin(StrangeDay.Car);

        direction = Random.value < 0.5f ? -1f : 1f;
        sounds = 0;
        ufo.raycastTarget = flyingCar.raycastTarget = true;
        Place(flyingCar, carPlace, firstAngle);
    }

    protected override void OnEnd()
    {
        car.enabled = true;
    }

    protected override void OnFrame()
    {
        Sounds();

        // De boerderij is uit beeld: de echte auto staat er weer, op zijn kop (StrangeCar)
        if (Clock > HoldStart + 0.5f) car.enabled = true;

        const float arrive = 1f, beamOn = 1.35f, lifted = 2.9f;
        float leave = HoldEnd - 1f, gone = HoldEnd;

        // Aanvliegen, boven de auto hangen, en dan met de camera mee de nacht in
        float top = ScreenSize.y / 2f - 60f; // op een tablet is er boven de auto minder ruimte
        Vector2 hover = new Vector2(carPlace.x, Mathf.Min(carPlace.y + hoverHeight, top));
        Vector2 outside = new Vector2(-ScreenSize.x / 2f - imageSize.x * ufoScale, hover.y + 500f);
        Vector2 position = Vector2.Lerp(outside, hover, Between(0.1f, arrive));

        // In de nacht een rondje door de lucht, met de auto onder zich
        float night = Clock - introDuration;
        Vector2 tour = new Vector2(direction * Mathf.Sin(night * 0.95f) * ScreenSize.x * 0.27f, 260f + Mathf.Sin(night * 1.5f) * 170f);
        position = Vector2.Lerp(position, tour, Between(introDuration, introDuration + 1.6f));

        // En weg, schuin omhoog en steeds kleiner
        float away = Mathf.Pow(Mathf.InverseLerp(leave, gone, Clock), 2f);
        position = Vector2.LerpUnclamped(position, new Vector2(direction * ScreenSize.x * 0.9f, ScreenSize.y * 0.75f), away);
        float size = Mathf.Lerp(1f, 0.25f, away);

        if (Clock >= gone)
        {
            ufo.enabled = flyingCar.enabled = beam.enabled = false;
            return;
        }

        float tilt = Mathf.Sin(Clock * 2.4f) * 5f;
        Blink(ufo, frameTime);
        ufo.rectTransform.localScale = Vector3.one * (ufoScale * size);
        Place(ufo, position + Vector2.up * (Mathf.Sin(Clock * 3f) * 10f), tilt);

        // De auto: eerst wiebelen, dan omhoog, en in de lucht rustig rondtollen
        float lift = Between(beamOn + 0.25f, lifted);
        float wobble = Clock > beamOn ? Mathf.Sin(Clock * 22f) * 4f * (1f - lift) : 0f;
        float carry = Mathf.Min(carryHeight, (hover.y - carPlace.y) * 0.7f); // altijd een stukje omhoog
        carry = Mathf.Lerp(carry, carryHeight, Between(introDuration, introDuration + 1f));
        Vector2 carried = position + Vector2.down * (carry * size);
        float angle = firstAngle + wobble - direction * carSpin * Mathf.Max(0f, Clock - beamOn - 0.6f) * lift;
        flyingCar.rectTransform.localScale = Vector3.one * (Mathf.Lerp(1f, 0.85f, lift) * size);
        Place(flyingCar, Vector2.Lerp(carPlace, carried, lift), angle);

        // De straal loopt van de ufo tot net onder de auto
        float strength = Between(arrive, beamOn);
        float length = (position.y - flyingCar.rectTransform.localPosition.y) + 190f * size;
        beam.rectTransform.sizeDelta = new Vector2(430f * size, length * strength);
        beam.color = new Color(1f, 1f, 1f, strength * (0.8f + 0.12f * Mathf.Sin(Clock * 5f)));
        Place(beam, position + Vector2.down * (length * strength / 2f));
        if (strength <= 0f) beam.enabled = false;
    }

    private void Sounds()
    {
        if (sounds == 0 && Clock >= 0.1f) { sounds++; SoundManager.Play(s => s.ufo); }
        if (sounds == 1 && Clock >= 1.15f) { sounds++; SoundManager.Play(s => s.ufoBeam); }
        if (sounds == 2 && Clock >= HoldEnd - 1.1f) { sounds++; SoundManager.Play(s => s.ufo); }
    }

    protected override void OnTapped(Image image)
    {
        image.raycastTarget = false; // allebei één keer
        if (image == flyingCar) SoundManager.Play(s => s.carHorn);
        else SoundManager.Play(s => s.alien);
    }
}
