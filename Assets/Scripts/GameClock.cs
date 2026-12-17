using UnityEngine;

/// <summary>En gemensam spelklocka. Ett varv (360 grader) motsvarar ett dygn.</summary>
[DisallowMultipleComponent]
public class GameClock : MonoBehaviour
{
    [Header("Clock")]
    [Tooltip("Hur många verkliga sekunder ett helt speldygn tar.")]
    [Min(1f)]
    [SerializeField] private float dayLengthSeconds = 600f;
    [Range(0f, 24f)]
    [SerializeField] private float startHour = 8f;
    [SerializeField] private bool paused;

    [Header("Testing")]
    [Tooltip("En enkel klockvisning för test. Kan senare ersättas med ett eget UI.")]
    [SerializeField] private bool showDebugClock;

    [SerializeField, HideInInspector] private double totalHours;

    public static GameClock Instance { get; private set; }
    public double TotalHours => totalHours;
    public int Day => (int)(totalHours / 24d) + 1;
    public float Hour => (float)(totalHours % 24d);
    public float TimeOfDay => (float)((totalHours % 24d) / 24d);
    public float Angle => TimeOfDay * 360f;
    public bool Paused { get => paused; set => paused = value; }

    private void Awake()
    {
        // Bara en klocka får finnas, även när nästa scen också har en GameClock.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        ResetClock();
    }

    private void Update()
    {
        if (Instance == this) AdvanceTime(Time.deltaTime);
    }

    /// <summary>Omvandlar verkliga sekunder till speltimmar.</summary>
    public void AdvanceTime(float realSeconds)
    {
        if (paused) return;
        totalHours += Mathf.Max(0f, realSeconds) * 24d / Mathf.Max(1f, dayLengthSeconds);
    }

    [ContextMenu("Återställ till starttid")]
    public void ResetClock()
    {
        totalHours = Mathf.Clamp(startHour, 0f, 24f);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnGUI()
    {
        if (!showDebugClock || Instance != this) return;

        int minutes = Mathf.Min(1439, Mathf.FloorToInt(Hour * 60f));
        GUI.Box(new Rect(16, 16, 280, 32),
            $"Dag {Day}   {minutes / 60:00}:{minutes % 60:00}   {Angle:0}°"
            + (paused ? "   Pausad" : ""));
    }
}
