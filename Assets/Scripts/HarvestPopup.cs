using UnityEngine;
using TMPro;

public class HarvestPopup : MonoBehaviour
{
    public TextMeshProUGUI text;
    public CanvasGroup group;
    public float riseDistance = 50f;
    public float duration = 1f;
    public float startDelay = 0.2f; // eerst het oogstgeluid, dan pas het muntje met zijn eigen geluid
    private float timer;
    private RandomSound sound;
    private bool started = false;

    public void Show(int amount, Vector3 startPos, RandomSound startSound = null)
    {
        transform.position = startPos;
        text.text = "" + amount;
        group.alpha = 0;
        sound = startSound;
        timer = -startDelay;
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer < 0f) return;

        if (!started)
        {
            started = true;
            SoundManager.Play(sound);
        }

        transform.position += Vector3.up * (riseDistance * Time.deltaTime);
        group.alpha = 1 - (timer / duration);

        if (timer >= duration)
            Destroy(gameObject);
    }
}
