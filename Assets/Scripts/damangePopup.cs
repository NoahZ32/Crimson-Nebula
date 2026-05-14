using UnityEngine;

public class DamagePopup : MonoBehaviour
{
    public float floatSpeed = 1.5f;
    public float lifetime = 3f;

    private TextMesh textMesh;
    private float timer;

    /// <summary>Spawns a red damage number (used for player taking damage).</summary>
    public static void Create(Vector3 position, int damage)
    {
        Create(position, damage, Color.red);
    }

    /// <summary>Spawns a damage number in the specified colour.</summary>
    public static void Create(Vector3 position, int damage, Color color)
    {
        GameObject obj = new GameObject("DamagePopup");
        obj.transform.position = position + Random.insideUnitSphere * 0.5f;

        DamagePopup popup = obj.AddComponent<DamagePopup>();
        popup.Setup(damage.ToString(), color, 0.10f);
    }

    /// <summary>Spawns an arbitrary text popup (e.g. "FREE") in the specified colour.</summary>
    public static void CreateText(Vector3 position, string text, Color color, float charSize = 0.14f)
    {
        GameObject obj = new GameObject("DamagePopup");
        obj.transform.position = position + Vector3.up * 0.3f;

        DamagePopup popup = obj.AddComponent<DamagePopup>();
        popup.Setup(text, color, charSize);
    }

    void Setup(string text, Color color, float charSize)
    {
        textMesh = gameObject.AddComponent<TextMesh>();
        textMesh.text = text;
        textMesh.color = color;
        textMesh.fontSize = 48;
        textMesh.characterSize = charSize;
        textMesh.alignment = TextAlignment.Center;
        textMesh.anchor = TextAnchor.MiddleCenter;
    }

    void Update()
    {
        transform.position += Vector3.up * floatSpeed * Time.deltaTime;
        timer += Time.deltaTime;

        // Billboard — screen-parallel using the player's camera.
        // _sharedCam is static: the first popup that finds the camera caches it
        // for every subsequent popup, so FindObjectOfType runs at most once per session.
        if (_sharedCam == null)
        {
            GroundPlayerController ctrl = FindFirstObjectByType<GroundPlayerController>();
            if (ctrl != null) _sharedCam = ctrl.GetComponentInChildren<Camera>();
            if (_sharedCam == null) _sharedCam = FindFirstObjectByType<Camera>();
        }
        if (_sharedCam != null)
            transform.rotation = Quaternion.LookRotation(_sharedCam.transform.forward, _sharedCam.transform.up);

        if (timer >= lifetime)
            Destroy(gameObject);
    }

    // Static so the camera search runs at most once for the entire session,
    // regardless of how many popups are alive simultaneously.
    private static Camera _sharedCam;

    /// <summary>
    /// Call this when the scene unloads or the player camera is destroyed
    /// so the next popup re-resolves rather than holding a dead reference.
    /// </summary>
    public static void ClearCameraCache() => _sharedCam = null;
}
