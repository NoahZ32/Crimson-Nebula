using UnityEngine;
using TMPro;

/// <summary>
/// Tracks elapsed time from when the player spawns on a planet surface.
/// Place on any persistent GameObject in PlanetOneSurface.
/// WorldSpawner calls StartTimer() after the player is spawned.
/// </summary>
public class GameTimer : MonoBehaviour
{
    public static GameTimer Instance { get; private set; }

    [Header("Optional HUD")]
    [Tooltip("Assign a TMP_Text element to display the running timer on screen.")]
    public TMP_Text timerDisplay;

    private float _startTime;
    private bool  _running;

    // -------------------------------------------------------------------------
    // Properties
    // -------------------------------------------------------------------------

    public float ElapsedSeconds  => _running ? Time.time - _startTime : 0f;
    public float ElapsedMinutes  => ElapsedSeconds / 60f;

    public string FormattedTime
    {
        get
        {
            int total = Mathf.FloorToInt(ElapsedSeconds);
            return $"{total / 60:00}:{total % 60:00}";
        }
    }

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    void Update()
    {
        if (_running && timerDisplay != null)
            timerDisplay.text = FormattedTime;
    }

    // -------------------------------------------------------------------------
    // Public API
    // -------------------------------------------------------------------------

    /// <summary>Begins (or restarts) the timer from zero.</summary>
    public void StartTimer()
    {
        _startTime = Time.time;
        _running   = true;
        Debug.Log("[GameTimer] Timer started.");
    }

    /// <summary>Freezes the timer without resetting it.</summary>
    public void StopTimer()  => _running = false;

    /// <summary>Resets elapsed time to zero without stopping.</summary>
    public void ResetTimer() => _startTime = Time.time;
}
