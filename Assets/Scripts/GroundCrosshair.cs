using UnityEngine;

/// <summary>
/// Draws a red dot crosshair at the centre of the screen using OnGUI.
/// Attach to the Main Camera (or any active GameObject).
/// </summary>
public class GroundCrosshair : MonoBehaviour
{
    [SerializeField] private float dotRadius = 4f;
    [SerializeField] private Color dotColor  = Color.red;

    private Texture2D dotTexture;

    void Awake()
    {
        int size   = 16;
        dotTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);

        Vector2 center = new Vector2(size / 2f - 0.5f, size / 2f - 0.5f);
        float   radius = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                dotTexture.SetPixel(x, y, dist <= radius ? dotColor : Color.clear);
            }
        }

        dotTexture.Apply();
    }

    void OnGUI()
    {
        float half = dotRadius;
        float x    = Screen.width  / 2f - half;
        float y    = Screen.height / 2f - half;

        GUI.DrawTexture(new Rect(x, y, half * 2f, half * 2f), dotTexture);
    }

    void OnDestroy()
    {
        if (dotTexture != null) Destroy(dotTexture);
    }
}
