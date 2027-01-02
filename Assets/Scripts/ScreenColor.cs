using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Maakt het hele scherm één kleur. Alleen hoe licht iets is blijft over: wit wordt precies deze kleur, zwart blijft zwart.
public class ScreenColor
{
    private readonly Volume volume;
    private readonly ColorAdjustments light;
    private readonly ChannelMixer mixer;
    private UniversalAdditionalCameraData cameraData;

    public ScreenColor(Transform parent)
    {
        GameObject holder = new GameObject("ScreenColor");
        holder.transform.SetParent(parent, false);
        holder.SetActive(false);

        volume = holder.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        light = volume.profile.Add<ColorAdjustments>(false);
        light.postExposure.overrideState = true;
        mixer = volume.profile.Add<ChannelMixer>(true);
    }

    public void Begin(Camera camera)
    {
        cameraData = camera.GetUniversalAdditionalCameraData();
        cameraData.renderPostProcessing = true; // alleen zolang het nodig is, dat scheelt rekenwerk
        volume.weight = 0f;
        volume.gameObject.SetActive(true);
    }

    public void End()
    {
        volume.gameObject.SetActive(false);
        cameraData.renderPostProcessing = false;
    }

    public void Destroy()
    {
        if (volume != null) Object.Destroy(volume.profile);
    }

    // height: 0 = boerderij in beeld, 1 = nachtlucht in beeld.
    // De kleur komt op terwijl je omhoog gaat en verdwijnt op de terugweg. De donkere nacht wordt ook lichter.
    public void SetStrength(float height, float brightness)
    {
        volume.weight = Mathf.SmoothStep(0f, 1f, height * 1.8f);
        light.postExposure.value = brightness * Mathf.SmoothStep(0f, 1f, height);
    }

    // Saturation op -100 met een Color Filter kan niet: Unity haalt de kleur pas weg ná het filter
    public void SetColor(Color color)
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
}
