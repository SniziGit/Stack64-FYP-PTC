using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;
using Storyline;
using System.Collections;
using LevelDirectors;

/// <summary>
/// LevelManager manages level-specific settings including timer duration, UI references, storyline configuration, and NPC registration.
/// <para>Level-specific fields are configured here and read by GameManager during runtime.</para>
/// </summary>
public class LevelManager : MonoBehaviour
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

    [Header("Storyline Settings")]
    [Tooltip("Automatically start NPC storylines on game start")]
    [SerializeField] private bool autoStartStorylines = true;
    [Tooltip("Delay before starting storylines (seconds)")]
    [SerializeField] private float storylineStartDelay = 1f;

    [Header("NPC Configuration")]
    [Tooltip("NPC controllers to register with StorylineManager")]
    [SerializeField] private NPCStorylineController[] npcControllers;

    [Header("Level Conclusion Settings cum GameObject list")]
    [Tooltip("Cutscene sequencer to handle ending cutscene")]
    [SerializeField] private CutsceneSequencer cutsceneSequencer;
    [Tooltip("UI text to show when level ends")]
    [SerializeField] private GameObject endLevelMessage;
    [Tooltip("SitInteraction benches to disable")]
    [SerializeField] private SitInteraction[] benches;

    private bool isLevelConcluded = false;

    public float TotalMinutes => totalMinutes;
    public bool AutoStartStorylines => autoStartStorylines;
    public float StorylineStartDelay => storylineStartDelay;
    public NPCStorylineController[] NPCControllers => npcControllers;
    public bool IsLevelConcluded => isLevelConcluded;

    /// <summary>
    /// Find the LevelManager in the current scene
    /// </summary>
    public static LevelManager Find()
    {
        return FindFirstObjectByType<LevelManager>();
    }

    private void Start()
    {
        // Reset per-level flags for this level
        GameStateTracker.Instance?.ClearFlags();
        BoolTracker.Find()?.ResetLocalFlags();

        // Subscribe to GameManager events
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnTimePercentageChanged.AddListener(UpdateTimerUI);
            GameManager.Instance.OnTimerComplete.AddListener(HandleTimerComplete);
        }
    }

    private void OnDestroy()
    {
        // Unsubscribe from GameManager events
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnTimePercentageChanged.RemoveListener(UpdateTimerUI);
            GameManager.Instance.OnTimerComplete.RemoveListener(HandleTimerComplete);
        }
    }

    private void UpdateTimerUI(float percentage)
    {
        // Calculate remaining time from percentage
        float totalTime = totalMinutes * 60f;
        float remainingTime = percentage * totalTime;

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
    }

    private void HandleTimerComplete()
    {
        Debug.Log("LevelManager: Timer complete");
        ConcludeLevel();
    }

    public void ConcludeLevel()
    {
        if (isLevelConcluded)
            return;

        isLevelConcluded = true;
        Debug.Log("Concluding level...");

        StartCoroutine(ConcludeLevelCoroutine());
    }

    private IEnumerator ConcludeLevelCoroutine()
    {
        // 1. Stop all active minigames
        LevelCleanup.StopAllMinigames();

        // 2. Disable player input
        Player player = FindAnyObjectByType<Player>();
        if (player != null)
        {
            player.DisableMovement();
        }

        // 3-4. Stop all NPCs from following (NPCFollow + NPC)
        LevelCleanup.StopAllFollowers();

        // 5. Stop all patrolling NPCs
        LevelCleanup.StopAllPatrols();

        // 6. Make all characters get off seats
        LevelCleanup.StandUpAll(benches);

        // 7. Stop active dialogues / NPC storylines
        LevelCleanup.DisableAllStorylines();

        // 8. Disable SeatTrigger interactions (disable bench scripts)
        LevelCleanup.DisableBenches(benches);

        // 9. Show UI message
        if (endLevelMessage != null)
        {
            endLevelMessage.SetActive(true);
        }

        // 10. Wait a moment for UI to display
        yield return new WaitForSeconds(1f);

        // 11. Use CutsceneSequencer to handle the ending cutscene (camera, bus, actor positions)
        if (cutsceneSequencer != null)
        {
            cutsceneSequencer.ExecuteSequenceByName("SetupCutscene");
            yield return new WaitForSeconds(0.5f);
            cutsceneSequencer.ExecuteSequenceByName("EndingCutscene");
        }
        else
        {
            Debug.LogWarning("LevelManager: No CutsceneSequencer assigned!");
        }

        // 12. Mark level as completed
        Debug.Log("Level concluded successfully");

        // 13. Hide UI message after some time
        if (endLevelMessage != null)
        {
            yield return new WaitForSeconds(3f);
            endLevelMessage.SetActive(false);
        }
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
}
