using UnityEngine;

// Zorgt dat de achtergrond op elk scherm het hele beeld vult.
public class FitCameraBackground : MonoBehaviour
{
    [Tooltip("Uit: vergroten tot alles gevuld is (boven- en onderkant kunnen wegvallen).\n" +
             "Aan: alleen breder maken als het scherm te breed is, zodat vloer, kleed en muur op hun plek blijven.")]
    public bool onlyStretchWidth = false;

    void Start()
    {
        FitToCamera();
    }

    void FitToCamera()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        // In de winkel en de schuur heeft de camera geen MainCamera-tag
        Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        if (sr == null || cam == null) return;

        // Bereken camera grootte
        float cameraHeight = cam.orthographicSize * 2f;
        float cameraWidth = cameraHeight * cam.aspect;

        // Bereken sprite grootte
        float spriteWidth = sr.sprite.bounds.size.x;
        float spriteHeight = sr.sprite.bounds.size.y;

        if (onlyStretchWidth)
        {
            // Staat de achtergrond niet precies in het midden, dan moet hij aan beide kanten iets breder zijn
            float offset = Mathf.Abs(transform.position.x - cam.transform.position.x);
            float neededScale = (cameraWidth + 2f * offset) / spriteWidth;

            Vector3 current = transform.localScale;
            transform.localScale = new Vector3(Mathf.Max(current.x, neededScale), current.y, current.z);
            return;
        }

        // Schaal sprite om camera te vullen
        float scaleX = cameraWidth / spriteWidth;
        float scaleY = cameraHeight / spriteHeight;

        // Gebruik de grootste schaal zodat alles gevuld is
        float scale = Mathf.Max(scaleX, scaleY);
        transform.localScale = new Vector3(scale, scale, 1);
    }
}
