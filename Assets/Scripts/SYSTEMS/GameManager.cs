using UnityEngine;
using UnityEngine.Events;
using Storyline;

/// <summary>
/// GameManager is a singleton class that manages the overall game state, including the timer and storyline system initialization. Level-specific settings (NPCs, timer duration, storyline settings) are managed by LevelManager.
/// <para>GameManager is a public get and a private set, values from it is read-only; accessible from other scripts and can only be modified by the GameManager itself.</para>
/// </summary> 
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private void Awake()
    {
        // 1. Check if an instance already exists
        if (Instance != null && Instance != this)
        {
            // Destroy duplicate if one is already present
            Destroy(gameObject);
            return;
        }

        // 2. Set this as the single instance
        Instance = this;

        // 3. Optional: Persist across scene changes
        DontDestroyOnLoad(gameObject);
    }

    [Header("Events")]
    [Tooltip("Triggered when timer reaches different time thresholds")]
    [SerializeField] private UnityEvent<float> onTimePercentageChanged;
    [SerializeField] private UnityEvent onTimerComplete;

    public UnityEvent<float> OnTimePercentageChanged => onTimePercentageChanged;
    public UnityEvent OnTimerComplete => onTimerComplete;

    private float totalTime;
    private float elapsedTime;
    private bool isTimerRunning;

    private void Start()
    {
        // Get total minutes from LevelManager
        float totalMinutes = LevelManager.Instance != null ? LevelManager.Instance.TotalMinutes : 10f;
        totalTime = totalMinutes * 60f; // Convert to seconds
        elapsedTime = 0f;
        isTimerRunning = true;

        UpdateTimerUI();

        // Initialize storyline system
        InitializeStorylineSystem();
    }

    private void Update()
    {
        if (!isTimerRunning)
            return;

        elapsedTime += Time.deltaTime;

        if (elapsedTime >= totalTime)
        {
            elapsedTime = totalTime;
            isTimerRunning = false;
            HandleTimerComplete();
        }

        UpdateTimerUI();
    }

    private void UpdateTimerUI()
    {
        float remainingTime = Mathf.Max(0f, totalTime - elapsedTime);

        // Calculate percentage
        float percentage = totalTime > 0f
            ? Mathf.Clamp01(remainingTime / totalTime)
            : 0f;

        // Invoke event for listeners (LevelManager and others)
        onTimePercentageChanged?.Invoke(percentage);
    }

    private void HandleTimerComplete()
    {
        Debug.Log("Timer complete!");

        // Invoke event for listeners (LevelManager and others)
        onTimerComplete?.Invoke();
    }

    private void InitializeStorylineSystem()
    {
        // Ensure GameStateTracker exists
        if (GameStateTracker.Instance == null)
        {
            GameObject trackerObj = new GameObject("GameStateTracker");
            trackerObj.AddComponent<GameStateTracker>();
            Debug.Log("GameStateTracker created");
        }

        // Ensure StorylineManager exists
        if (StorylineManager.Instance == null)
        {
            GameObject managerObj = new GameObject("StorylineManager");
            managerObj.AddComponent<StorylineManager>();
            Debug.Log("StorylineManager created");
        }

        // Register NPC controllers from LevelManager
        if (LevelManager.Instance != null && LevelManager.Instance.NPCControllers != null && StorylineManager.Instance != null)
        {
            foreach (var npc in LevelManager.Instance.NPCControllers)
            {
                if (npc != null)
                {
                    StorylineManager.Instance.RegisterNPC(npc);
                    Debug.Log($"Registered NPC: {npc.name}");
                }
            }
        }

        // Auto-start storylines if enabled
        if (LevelManager.Instance != null && LevelManager.Instance.AutoStartStorylines)
        {
            StartCoroutine(StartStorylinesWithDelay());
        }
    }

    private System.Collections.IEnumerator StartStorylinesWithDelay()
    {
        float delay = LevelManager.Instance != null ? LevelManager.Instance.StorylineStartDelay : 1f;
        yield return new WaitForSeconds(delay);

        Debug.Log("Delay completed, checking StorylineManager.Instance...");
        if (StorylineManager.Instance != null)
        {
            Debug.Log("StorylineManager.Instance found, calling StartAllStorylines()");
            StorylineManager.Instance.StartAllStorylines();
            Debug.Log("All NPC storylines started");
        }
        else
        {
            Debug.LogError("StorylineManager.Instance is NULL!");
        }
    }

    public void AddTime(float minutes)
    {
        elapsedTime -= minutes * 60f;
        if (elapsedTime < 0f)
            elapsedTime = 0f;
        UpdateTimerUI();
    }

    public void SetTime(float minutes)
    {
        totalTime = minutes * 60f;
        if (elapsedTime > totalTime)
            elapsedTime = totalTime;
        UpdateTimerUI();
    }

    public void PauseTimer()
    {
        isTimerRunning = false;
    }

    public void ResumeTimer()
    {
        isTimerRunning = true;
    }

    public float GetRemainingMinutes()
    {
        return (totalTime - elapsedTime) / 60f;
    }

    public float GetTimePercentage()
    {
        return (totalTime - elapsedTime) / totalTime;
    }
}
