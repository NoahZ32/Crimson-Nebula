using UnityEngine;

public class PlayerHealthBar : MonoBehaviour
{
    public PlayerStats playerStats;    // Reference to PlayerStats
    public Vector2 barSize = new Vector2(200, 20); // Width and height of the bar
    public Vector2 offset = new Vector2(10, 10);   // Offset from top-left
    public Color fullHealthColor = Color.green;   // Color at full health
    public Color zeroHealthColor = Color.red;     // Color at zero health
    public Color backgroundColor = Color.black;   // Bar background color

    void OnGUI()
    {
        if (playerStats == null) return;

        // Draw background
        Rect bgRect = new Rect(offset.x, offset.y, barSize.x, barSize.y);
        GUI.color = backgroundColor;
        GUI.DrawTexture(bgRect, Texture2D.whiteTexture);

        // Calculate health fraction
        float healthFraction = Mathf.Clamp01(playerStats.currentHealth / playerStats.maxHealth.currentValue);

        // Interpolate color from green to red based on health
        Color healthColor = Color.Lerp(zeroHealthColor, fullHealthColor, healthFraction);
        GUI.color = healthColor;

        // Draw health bar
        Rect healthRect = new Rect(offset.x, offset.y, barSize.x * healthFraction, barSize.y);
        GUI.DrawTexture(healthRect, Texture2D.whiteTexture);

        // Reset GUI color
        GUI.color = Color.white;
    }
}
