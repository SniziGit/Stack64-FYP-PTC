using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Storyline;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// GameManager is a singleton class that manages the overall game state, including the timer and storyline system initialization. Level-specific settings (NPCs, timer duration, storyline settings) are managed by LevelManager.
/// <para>GameManager is a public get and a private set, values from it is read-only; accessible from other scripts and can only be modified by the GameManager itself.</para>
/// </summary> 
public class GameManager : Singleton<GameManager>
{
    protected override bool PersistAcrossScenes => true;

    [Header("Events")]
    [Tooltip("Triggered when timer reaches different time thresholds")]
    [SerializeField] private UnityEvent<float> onTimePercentageChanged;
    [SerializeField] private UnityEvent onTimerComplete;

    [Header("UI Buttons")]
    [SerializeField] public Button pauseButton;
    [SerializeField] public GameObject pausePanel;
    [SerializeField] public Button settingsButton;
    [SerializeField] public Image pausedTitleImage;
    [SerializeField] public GameObject buttonHolder;
    [SerializeField] public Button resumeButton;
    [SerializeField] public Button restartButton;
    [SerializeField] public Button saveButton;
    [SerializeField] public Button quitButton;
    [SerializeField] public Image settingsTitleImage;
    [SerializeField] public TMPro.TextMeshProUGUI musicVolumeText;
    [SerializeField] public TMPro.TextMeshProUGUI soundEffectsText;
    [SerializeField] public TMPro.TextMeshProUGUI textSizeText;
    [SerializeField] public Button backButton;


    public UnityEvent<float> OnTimePercentageChanged => onTimePercentageChanged;
    public UnityEvent OnTimerComplete => onTimerComplete;

    private float totalTime;
    private float elapsedTime;
    private bool isTimerRunning;

    private void Start()
    {
        // Get total minutes from LevelManager
        var levelManager = LevelManager.Find();
        float totalMinutes = levelManager != null ? levelManager.TotalMinutes : 10f;
        totalTime = totalMinutes * 60f; // Convert to seconds
        elapsedTime = 0f;
        isTimerRunning = true;

        UpdateTimerUI();

        if (pauseButton != null)
            pauseButton.onClick.AddListener(PauseTimer);
        if (resumeButton != null)
            resumeButton.onClick.AddListener(ResumeTimer);
        if (settingsButton != null)
            settingsButton.onClick.AddListener(ShowSettings);
        if (backButton != null)
            backButton.onClick.AddListener(HideSettings);
        if (restartButton != null)
            restartButton.onClick.AddListener(RestartCurrentScene);
        if (quitButton != null)
            quitButton.onClick.AddListener(QuitToMainMenu);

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

        // Find StorylineManager in scene (should be pre-placed)
        var storylineManager = StorylineManager.Find();
        if (storylineManager == null)
        {
            Debug.LogWarning("GameManager: StorylineManager not found in scene!");
        }

        // Register NPC controllers from LevelManager
        var levelManager = LevelManager.Find();
        if (levelManager != null && levelManager.NPCControllers != null && storylineManager != null)
        {
            foreach (var npc in levelManager.NPCControllers)
            {
                if (npc != null)
                {
                    storylineManager.RegisterNPC(npc);
                    Debug.Log($"Registered NPC: {npc.name}");
                }
            }
        }

        // Auto-start storylines if enabled
        if (levelManager != null && levelManager.AutoStartStorylines)
        {
            StartCoroutine(StartStorylinesWithDelay());
        }
    }

    private System.Collections.IEnumerator StartStorylinesWithDelay()
    {
        var levelManager = LevelManager.Find();
        float delay = levelManager != null ? levelManager.StorylineStartDelay : 1f;
        yield return new WaitForSeconds(delay);

        Debug.Log("Delay completed, checking StorylineManager...");
        var storylineManager = StorylineManager.Find();
        if (storylineManager != null)
        {
            Debug.Log("StorylineManager found, calling StartAllStorylines()");
            storylineManager.StartAllStorylines();
            Debug.Log("All NPC storylines started");
        }
        else
        {
            Debug.LogError("StorylineManager is NULL!");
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
        if (pausePanel != null)
            pausePanel.SetActive(true);
    }

    public void ResumeTimer()
    {
        isTimerRunning = true;
        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    /// <summary>
    /// Switches the pause panel from the pause menu to the settings menu.
    /// </summary>
    public void ShowSettings()
    {
        SetActiveSafe(settingsTitleImage, true);
        SetActiveSafe(musicVolumeText, true);
        SetActiveSafe(soundEffectsText, true);
        SetActiveSafe(textSizeText, true);
        SetActiveSafe(backButton, true);
        SetActiveSafe(settingsButton, false);
        SetActiveSafe(pausedTitleImage, false);
        SetActiveSafe(buttonHolder, false);
    }

    /// <summary>
    /// Switches the pause panel from the settings menu back to the pause menu.
    /// </summary>
    public void HideSettings()
    {
        SetActiveSafe(backButton, false);
        SetActiveSafe(textSizeText, false);
        SetActiveSafe(soundEffectsText, false);
        SetActiveSafe(musicVolumeText, false);
        SetActiveSafe(settingsTitleImage, false);
        SetActiveSafe(pausedTitleImage, true);
        SetActiveSafe(buttonHolder, true);
        SetActiveSafe(settingsButton, true);
    }

    private static void SetActiveSafe(Component component, bool active)
    {
        if (component != null)
            component.gameObject.SetActive(active);
    }

    private static void SetActiveSafe(GameObject obj, bool active)
    {
        if (obj != null)
            obj.SetActive(active);
    }

    /// <summary>
    /// Reloads whichever scene is currently active.
    /// </summary>
    public void RestartCurrentScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>
    /// Returns to the main menu scene.
    /// </summary>
    public void QuitToMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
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
