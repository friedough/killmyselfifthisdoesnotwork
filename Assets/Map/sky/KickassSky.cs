
using UnityEngine;

public class ScrollingSky : MonoBehaviour
{
    [Header("Scrolling Settings")]
    public float scrollSpeedX = 0.02f;
    public float scrollSpeedY = 0.01f;

    private Material skyMaterial;
    private Vector2 offset;

    void Start()
    {
        Renderer rend = GetComponent<Renderer>();

        skyMaterial = rend.material;

        offset = Vector2.zero;
    }

    void Update()
    {
        offset.x += scrollSpeedX * Time.deltaTime;
        offset.y += scrollSpeedY * Time.deltaTime;

        skyMaterial.SetTextureOffset("_BaseMap", offset);
    }
}
