using UnityEngine;
using UnityEngine.UI;

// Echte graancirkel: tussen de ufo's vliegt de winkelier voorbij. Hij zwaait, en giechelt als een alien.
// De volgende dag verraadt hij zich nog in de winkel (zie Shopkeeper en SoundManager.PlayShopkeeper).
public class ShopkeeperShow : UfoParty
{
    [Header("Winkelier")]
    public Sprite idleSprite;
    public Sprite[] waveFrames;
    public float waveFrameTime = 0.3f;
    [Tooltip("1 = zo groot als de gewone ufo")]
    public float ufoScale = 2f;
    public float shopkeeperSize = 640f;
    [Tooltip("Zoveel steekt hij boven de ufo uit")]
    public float seatHeight = 265f;
    [Tooltip("Zo ver hangt de ufo van de onderkant van het scherm, dan blijft de tekst van de dag leesbaar")]
    public float height = 440f;

    private Image shopkeeper;
    private Image bigUfo;
    private float direction;
    private bool giggled;

    protected override void Create()
    {
        base.Create();
        shopkeeper = AddImage("Shopkeeper", idleSprite, Vector2.one * shopkeeperSize);
        shopkeeper.raycastPadding = Vector4.zero; // het plaatje heeft al veel lege rand
        bigUfo = AddUfo("ShopkeeperUfo", ufoScale);
    }

    protected override void OnBegin(Color color, Camera camera)
    {
        base.OnBegin(color, camera);
        StrangeDay.Begin(StrangeDay.Shopkeeper);

        direction = Random.value < 0.5f ? -1f : 1f;
        giggled = false;
        shopkeeper.raycastTarget = bigUfo.raycastTarget = true;
    }

    protected override void OnFrame()
    {
        base.OnFrame();

        // Aan de ene kant erin, een tijdje stilhangen en zwaaien, en aan de andere kant eruit
        float stopAt = HoldStart + 1.1f, leaveAt = HoldEnd - 1.2f;
        float outside = ScreenSize.x / 2f + imageSize.x * ufoScale * 0.6f + 60f;
        float side = Between(stopAt - 1.5f, stopAt) - 1f + Between(leaveAt, leaveAt + 1.1f);
        bool visible = Clock > stopAt - 1.5f && Clock < leaveAt + 1.1f;

        if (!visible)
        {
            shopkeeper.enabled = bigUfo.enabled = false;
            return;
        }

        Vector2 position = new Vector2(direction * side * outside, height - ScreenSize.y / 2f + Mathf.Sin(Clock * 2.2f) * 22f);
        float angle = Mathf.Sin(Clock * 1.7f) * 4f - direction * side * 8f;
        Vector2 seat = Quaternion.Euler(0f, 0f, angle) * new Vector2(0f, seatHeight);

        bool waving = Clock > stopAt - 0.2f && Clock < leaveAt;
        shopkeeper.sprite = waving ? waveFrames[(int)(Clock / waveFrameTime) % waveFrames.Length] : idleSprite;
        Blink(bigUfo, frameTime);
        Place(shopkeeper, position + seat, angle);
        Place(bigUfo, position, angle);

        if (waving && !giggled)
        {
            giggled = true;
            SoundManager.Play(s => s.alien);
        }
    }
}
