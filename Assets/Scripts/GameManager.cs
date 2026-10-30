using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;
using Storyline;

public class GameManager : MonoBehaviour
{
    [Header("Timer Settings")]
    [Tooltip("Total time in minutes")]
    [SerializeField] private float totalMinutes = 10f;

    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private Slider timerBar;

    [Header("Color Settings")]
    [SerializeField] private Color fullTimeColor = Color.green;
    [SerializeField] private Color warningColor = Color.yellow;
    [SerializeField] private Color criticalColor = Color.red;

    [Header("Events")]
    [Tooltip("Triggered when timer reaches different time thresholds")]
    [SerializeField] private UnityEvent<float> onTimePercentageChanged;

    [Header("Storyline Settings")]
    [Tooltip("Automatically start NPC storylines on game start")]
    [SerializeField] private bool autoStartStorylines = true;
    [Tooltip("Delay before starting storylines (seconds)")]
    [SerializeField] private float storylineStartDelay = 1f;

    [Header("NPC Configuration")]
    [Tooltip("NPC controllers to register with StorylineManager")]
    [SerializeField] private NPCStorylineController[] npcControllers;

    private float totalTime;
    private float elapsedTime;
    private bool isTimerRunning;

    private void Start()
    {
        totalTime = totalMinutes * 60f; // Convert to seconds
        elapsedTime = 0f;
        isTimerRunning = true;

        // Configure slider
        if (timerBar != null)
        {
            timerBar.minValue = 0f;
            timerBar.maxValue = 1f;
        }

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
            OnTimerComplete();
        }

        UpdateTimerUI();
    }

    private void UpdateTimerUI()
    {
        float remainingTime = Mathf.Max(0f, totalTime - elapsedTime);

        // Percentage from 1 (100%) to 0 (0%)
        float percentage = totalTime > 0f
            ? Mathf.Clamp01(remainingTime / totalTime)
            : 0f;

        // Update text
        if (timerText != null)
        {
            float remainingMinutes = remainingTime / 60f;
            timerText.text = $"{remainingMinutes:F1} min";
            timerText.color = GetColorForPercentage(percentage);
        }

        // Update slider
        if (timerBar != null)
        {
            timerBar.minValue = 0f;
            timerBar.maxValue = 1f;
            timerBar.wholeNumbers = false;
            timerBar.value = percentage;

            // Update fill color
            if (timerBar.fillRect != null)
            {
                Image fillImage = timerBar.fillRect.GetComponent<Image>();

                if (fillImage != null)
                    fillImage.color = GetColorForPercentage(percentage);
            }
        }

        onTimePercentageChanged?.Invoke(percentage);
    }

    private Color GetColorForPercentage(float percentage)
    {
        if (percentage <= 0.1f)
            return criticalColor;
        else if (percentage <= 0.4f)
            return warningColor;
        else
            return fullTimeColor;
    }

    private void OnTimerComplete()
    {
        Debug.Log("Timer complete!");
        // Add timer complete logic here (e.g., game over, scene change, etc.)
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

        // Register NPC controllers from GameManager
        if (npcControllers != null && StorylineManager.Instance != null)
        {
            foreach (var npc in npcControllers)
            {
                if (npc != null)
                {
                    StorylineManager.Instance.RegisterNPC(npc);
                    Debug.Log($"Registered NPC: {npc.name}");
                }
            }
        }

        // Auto-start storylines if enabled
        if (autoStartStorylines)
        {
            StartCoroutine(StartStorylinesWithDelay());
        }
    }

    private System.Collections.IEnumerator StartStorylinesWithDelay()
    {
        yield return new WaitForSeconds(storylineStartDelay);

        if (StorylineManager.Instance != null)
        {
            StorylineManager.Instance.StartAllStorylines();
            Debug.Log("All NPC storylines started");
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
