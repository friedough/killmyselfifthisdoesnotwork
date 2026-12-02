using UnityEngine;
using UnityEngine.UI;

public class ScrollingCheckerboard : MonoBehaviour
{
    [Header("Checkerboard Settings")]
    public float tileSize = 40f;
    public float opacity = 0.25f;

    [Header("Scrolling Settings")]
    public float scrollSpeedX = 0.15f;
    public float scrollSpeedY = 0.15f;

    private RawImage rawImage;
    private Texture2D checkerTexture;

    private Rect uvRect;

    void Start()
    {
        rawImage = GetComponent<RawImage>();

        checkerTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false);

        checkerTexture.wrapMode = TextureWrapMode.Repeat;
        checkerTexture.filterMode = FilterMode.Point;

        Color transparent = new Color(1, 1, 1, 0);
        Color visible = new Color(1, 1, 1, opacity);

        for (int x = 0; x < 64; x++)
        {
            for (int y = 0; y < 64; y++)
            {
                bool checker =
                    ((x / 32) + (y / 32)) % 2 == 0;

                checkerTexture.SetPixel(
                    x, y,
                    checker ? visible : transparent
                );
            }
        }

        checkerTexture.Apply();

        rawImage.texture = checkerTexture;
        rawImage.color = Color.white;
        rawImage.raycastTarget = false;

        RectTransform rect = GetComponent<RectTransform>();

        uvRect = new Rect(
            0,
            0,
            rect.rect.width / (tileSize * 2),
            rect.rect.height / (tileSize * 2)
        );

        rawImage.uvRect = uvRect;
    }

    void Update()
    {
        uvRect.x += scrollSpeedX * Time.deltaTime;
        uvRect.y += scrollSpeedY * Time.deltaTime;

        rawImage.uvRect = uvRect;
    }

    void OnDestroy()
    {
        if (checkerTexture != null)
        {
            Destroy(checkerTexture);
        }
    }
}