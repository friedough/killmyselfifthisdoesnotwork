using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Rainbow : MonoBehaviour
{
    public RawImage rawImage;
    public Color32[] colors;

    void Start()
    {
        // Get the Raw Image component
        rawImage = GetComponent<RawImage>();

        colors = new Color32[7]
        {
            new Color32(255, 0, 0, 255),       // Red
            new Color32(255, 165, 0, 255),     // Orange
            new Color32(255, 255, 0, 255),     // Yellow
            new Color32(0, 255, 0, 255),       // Green
            new Color32(0, 0, 255, 255),       // Blue
            new Color32(75, 0, 130, 255),      // Indigo
            new Color32(238, 130, 238, 255)    // Violet
        };

        StartCoroutine(Cycle());
    }

    public IEnumerator Cycle()
    {
        int i = 0;

        while (true)
        {
            for (float interpolant = 0f; interpolant < 1f; interpolant += 0.005f)
            {
                rawImage.color = Color.Lerp(
                    colors[i % 7],
                    colors[(i + 1) % 7],
                    interpolant
                );

                yield return null;
            }

            i++;
        }
    }
}