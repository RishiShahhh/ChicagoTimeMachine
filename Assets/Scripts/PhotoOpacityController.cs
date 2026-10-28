
using UnityEngine;
using UnityEngine.UI;

// Timeline slider across three stacked photos of the same location:
// left = today, middle = 1990s, right = 1960s (historical).
// The "today" photo sits behind the other two and is always fully visible,
// so fading out the layers in front of it reveals it.
public class PhotoOpacityController : MonoBehaviour
{
    public Slider opacitySlider;
    public Renderer historicalPhotoRenderer;
    public Renderer photo1990sRenderer;

    // Caption shown for whichever era is closest to the slider position.
    // Edit these in the Inspector (PhotoController) to add photo sources.
    public Text infoLabel;
    [TextArea] public string todayCaption = "Today: UIC Quad";
    [TextArea] public string photo1990sCaption = "1990s: The Redesigned Quad\n<size=20>Walkways removed, new pavilions · Source: UIC Archives</size>";
    [TextArea] public string historicalCaption = "1960s: The Great Court\n<size=20>Elevated walkways and amphitheater · Source: UIC Archives</size>";

    private Material historicalMaterial;
    private Material photo1990sMaterial;

    void Start()
    {
        historicalMaterial = historicalPhotoRenderer.material;
        photo1990sMaterial = photo1990sRenderer.material;

        opacitySlider.onValueChanged.AddListener(SetTimeline);
        SetTimeline(opacitySlider.value);
    }

    void SetTimeline(float sliderValue)
    {
        // t = 0 is the oldest photo, t = 1 is today; flipped so the slider goes back in time left to right.
        float t = 1f - sliderValue;
        SetAlpha(historicalMaterial, Mathf.Clamp01(1f - 2f * t));
        SetAlpha(photo1990sMaterial, Mathf.Clamp01(2f - 2f * t));

        if (infoLabel != null)
        {
            if (sliderValue < 0.25f) infoLabel.text = todayCaption;
            else if (sliderValue < 0.75f) infoLabel.text = photo1990sCaption;
            else infoLabel.text = historicalCaption;
        }
    }

    void SetAlpha(Material material, float alpha)
    {
        Color color = material.GetColor("_BaseColor");
        color.a = alpha;
        material.SetColor("_BaseColor", color);
    }
}
