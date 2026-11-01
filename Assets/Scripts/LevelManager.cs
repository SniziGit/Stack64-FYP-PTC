using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;
using Storyline;
using System.Collections;

/// <summary>
/// LevelManager is a singleton class that manages level-specific settings including timer duration, UI references, storyline configuration, and NPC registration.
/// <para>Level-specific fields are configured here and read by GameManager during runtime.</para>
/// </summary>
public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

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
    [Tooltip("Level director to handle ending cutscene")]
    [SerializeField] private LevelDirectors levelDirector;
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

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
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

    private void ConcludeLevel()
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
        StopAllActiveMinigames();

        // 2. Disable player input
        Player player = FindAnyObjectByType<Player>();
        if (player != null)
        {
            player.DisableMovement();
        }

        // 3. Stop NPCs from following player
        NPCFollow[] allFollowers = FindObjectsByType<NPCFollow>(FindObjectsSortMode.None);
        foreach (var follower in allFollowers)
        {
            follower.StopFollowing();
        }

        // 4. Stop all NPCs from following (NPC.cs)
        NPC[] allNPCs = FindObjectsByType<NPC>(FindObjectsSortMode.None);
        foreach (var npc in allNPCs)
        {
            npc.StopFollowingPlayer();
        }

        // 5. Stop all patrolling NPCs
        StopAllPatrollingNPCs();

        // 6. Make all characters get off seats
        if (benches != null && benches.Length > 0)
        {
            foreach (var bench in benches)
            {
                if (bench != null)
                {
                    // Stand up all seated characters
                    for (int i = 0; i < bench.TotalSeats; i++)
                    {
                        bench.StandUp(i);
                    }
                }
            }
        }

        // 7. Stop active dialogues
        if (StorylineManager.Instance != null)
        {
            // Disable all NPC storyline controllers
            var controllers = StorylineManager.Instance.GetAllNPCControllers();
            foreach (var controller in controllers)
            {
                if (controller != null)
                {
                    controller.enabled = false;
                }
            }
        }

        // 8. Disable SeatTrigger interactions (disable bench scripts)
        if (benches != null && benches.Length > 0)
        {
            foreach (var bench in benches)
            {
                if (bench != null)
                {
                    bench.enabled = false;
                }
            }
        }

        // 9. Show UI message
        if (endLevelMessage != null)
        {
            endLevelMessage.SetActive(true);
        }

        // 10. Wait a moment for UI to display
        yield return new WaitForSeconds(1f);

        // 11. Use LevelDirector to handle the ending cutscene (camera, bus, actor positions)
        if (levelDirector != null)
        {
            levelDirector.SetupCutscene();
            yield return new WaitForSeconds(0.5f);
            levelDirector.PlayEndingCutscene();
        }
        else
        {
            Debug.LogWarning("LevelManager: No LevelDirector assigned!");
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

    private void StopAllActiveMinigames()
    {
        // Find all active minigames and force them to end
        MiniGameBase[] allMinigames = FindObjectsByType<MiniGameBase>(FindObjectsSortMode.None);
        foreach (var minigame in allMinigames)
        {
            if (minigame != null)
            {
                // Force end the minigame (this will restore game state)
                minigame.SendMessage("EndMinigame", SendMessageOptions.DontRequireReceiver);
                Debug.Log($"Stopped minigame: {minigame.name}");
            }
        }
    }

    private void StopAllPatrollingNPCs()
    {
        // Find all WaypointPatrol components and stop them
        WaypointPatrol[] allPatrols = FindObjectsByType<WaypointPatrol>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var patrol in allPatrols)
        {
            if (patrol != null)
            {
                // Check if the patrol is actually patrolling before stopping
                if (patrol.IsPatrolling)
                {
                    patrol.StopPatrol();
                    Debug.Log($"Stopped patrol for: {patrol.name}");
                }
            }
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
