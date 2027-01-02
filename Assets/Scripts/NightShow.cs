using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Basis voor alles wat er na een graancirkel in de nacht kan gebeuren (zie CropCircles).
// NightTransition start de show aan het begin van de nacht en stopt hem als de boerderij weer stilstaat.
// Een show staat op een eigen laag boven alles, is zo groot als het scherm en beweegt met de camera mee.
// Alle plaatjes worden pas gemaakt als de show voor het eerst begint.
public abstract class NightShow : MonoBehaviour, IPointerDownHandler
{
    [Header("Show")]
    [Tooltip("Zo lang blijft de nachtlucht in beeld (gewone nacht: Hold Duration bij Night Transition)")]
    public float duration = 6f;

    [Header("Onderdelen")]
    public Sprite[] frames; // de twee plaatjes van de ufo
    public Vector2 imageSize = new Vector2(300f, 190f);
    public NightTransition nightTransition;

    // Zo lang blijft de camera eerst nog op de boerderij
    public virtual float IntroDuration => 0f;

    // Seconden sinds het begin van de nacht, en wanneer wat gebeurt
    protected float Clock { get; private set; }
    protected float HoldStart => IntroDuration + nightTransition.panDuration; // nachtlucht staat stil
    protected float HoldEnd => HoldStart + duration;                          // camera gaat weer omlaag
    protected float EndTime => HoldEnd + nightTransition.panDuration;         // boerderij staat stil

    protected Vector2 ScreenSize => nightTransition.nightView.rect.size;

    private bool playing;
    private bool created;
    private Transform cam;

    public void Begin(Color color, Camera camera)
    {
        cam = camera.transform;
        Clock = 0f;
        playing = true;

        if (!created) Create();
        created = true;

        FollowCamera();
        OnBegin(color, camera);
    }

    public void End()
    {
        if (!playing) return;

        playing = false;
        OnEnd();
        foreach (Image image in GetComponentsInChildren<Image>()) image.enabled = false;
    }

    protected abstract void Create();
    protected abstract void OnBegin(Color color, Camera camera);
    protected abstract void OnFrame();
    protected virtual void OnEnd() { }
    protected abstract void OnTapped(Image image);

    private void Update()
    {
        if (!playing) return;

        Clock += Mathf.Min(Time.deltaTime, 0.05f); // een haperend beeldje geeft zo geen sprong
        OnFrame();
    }

    // Na de camera, die beweegt in NightTransition
    private void LateUpdate()
    {
        if (playing) FollowCamera();
    }

    private void FollowCamera()
    {
        transform.position = new Vector3(cam.position.x, cam.position.y, transform.position.z);
        ((RectTransform)transform).sizeDelta = ScreenSize;
    }

    // PointerDown en niet Click: voor een klik moet hij bij het loslaten nog onder je vinger zijn
    public void OnPointerDown(PointerEventData eventData)
    {
        GameObject hit = eventData.pointerCurrentRaycast.gameObject;
        if (playing && hit != null && hit.TryGetComponent(out Image image)) OnTapped(image);
    }

    protected Image AddImage(string imageName, Sprite sprite, Vector2 size, bool tappable = true)
    {
        Image image = new GameObject(imageName, typeof(Image)) { layer = gameObject.layer }.GetComponent<Image>();
        image.transform.SetParent(transform, false);
        image.sprite = sprite;
        image.rectTransform.sizeDelta = size;
        image.raycastTarget = tappable;
        image.raycastPadding = Vector4.one * -60f; // ruim raak, ze zijn snel
        image.enabled = false;
        return image;
    }

    protected Image AddUfo(string imageName, float scale)
    {
        Image image = AddImage(imageName, frames[0], imageSize);
        image.rectTransform.localScale = Vector3.one * scale;
        return image;
    }

    // Knipperende lampjes. Niet sneller dan 0.2 seconde als er veel ufo's zijn:
    // veel snel geknipper tegelijk is gevaarlijk voor mensen met epilepsie.
    protected void Blink(Image ufo, float seconds, float offset = 0f)
    {
        ufo.sprite = frames[(int)((Clock + offset) / seconds) % frames.Length];
    }

    protected static void Place(Image image, Vector2 position, float angle = 0f)
    {
        image.rectTransform.localPosition = position;
        image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        image.enabled = true;
    }

    // 0 tot 1 tussen twee momenten, rustig op gang en rustig tot stilstand
    protected float Between(float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, Clock));
}
