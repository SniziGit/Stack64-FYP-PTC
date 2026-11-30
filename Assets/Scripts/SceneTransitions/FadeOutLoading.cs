using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FadeOutLoading : Singleton<FadeOutLoading>
{
    protected override bool PersistAcrossScenes => true;

    [Header("References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private GameObject fadeCanvas;

    // Cached Canvas for ordering / render mode fixes
    private Canvas fadeCanvasComponent;

    [Header("Fade Settings")]
    [SerializeField] private float fadeDuration = 0.25f;

    [Header("Scene Transition")]
    [SerializeField] private float blackScreenDelay = 2f;

    private bool isTransitioning;


    protected override void Awake()
    {
        base.Awake();

        // Destroyed as a duplicate instance
        if (Instance != this)
            return;

        // IMPORTANT:
        // This GameObject must contain the fade Canvas
        // (persistence across scenes is handled by Singleton<PersistAcrossScenes>)

        if (canvasGroup == null)
            canvasGroup = GetComponentInChildren<CanvasGroup>(true);

        if (fadeCanvas == null && canvasGroup != null)
            fadeCanvas = canvasGroup.gameObject;

        if (fadeCanvas != null)
            fadeCanvas.SetActive(true);

        // Ensure Canvas exists and renders above scene UI
        if (fadeCanvas != null)
        {
            // Try to find a Canvas on the fade object or nearby in the hierarchy
            fadeCanvasComponent = fadeCanvas.GetComponent<Canvas>()
                ?? fadeCanvas.GetComponentInParent<Canvas>(true)
                ?? fadeCanvas.GetComponentInChildren<Canvas>(true);

            if (fadeCanvasComponent != null)
            {
                // Force the fade canvas to render on top of everything.
                // ScreenSpaceOverlay is the most reliable across scene changes.
                fadeCanvasComponent.renderMode = RenderMode.ScreenSpaceOverlay;
                fadeCanvasComponent.overrideSorting = true;
                fadeCanvasComponent.sortingOrder = 9999;
            }
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
        }
    }


    public void SwitchScene(string sceneName)
    {
        if (isTransitioning)
            return;

        StartCoroutine(SceneTransition(sceneName));
    }


    private IEnumerator SceneTransition(string sceneName)
    {
        isTransitioning = true;

        // Make sure fade object exists and is active
        if (fadeCanvas != null)
            fadeCanvas.SetActive(true);

        // Fade to black
        yield return StartCoroutine(
            FadeCoroutine(0f, 1f)
        );

        // Stay black for configured seconds (real time)
        yield return new WaitForSecondsRealtime(
            blackScreenDelay
        );

        // Load new scene asynchronously
        AsyncOperation loadOperation =
            SceneManager.LoadSceneAsync(sceneName);

        while (!loadOperation.isDone)
        {
            yield return null;
        }

        // IMPORTANT:
        // Force the fade object ON and BLACK.
        if (fadeCanvas != null)
            fadeCanvas.SetActive(true);

        // Re-find canvasGroup after scene load (reference might be stale)
        canvasGroup = GetComponentInChildren<CanvasGroup>(true);

        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = true;
            canvasGroup.alpha = 1f;
        }

        // Ensure Canvas settings are still correct after scene load
        if (fadeCanvas != null && fadeCanvasComponent == null)
        {
            fadeCanvasComponent = fadeCanvas.GetComponent<Canvas>()
                ?? fadeCanvas.GetComponentInParent<Canvas>(true)
                ?? fadeCanvas.GetComponentInChildren<Canvas>(true);
        }

        if (fadeCanvasComponent != null)
        {
            fadeCanvasComponent.renderMode = RenderMode.ScreenSpaceOverlay;
            fadeCanvasComponent.overrideSorting = true;
            fadeCanvasComponent.sortingOrder = 9999;
        }

        // Give Unity a frame to fully apply the UI state and camera changes.
        // WaitForEndOfFrame is more reliable for UI than a single frame.
        Canvas.ForceUpdateCanvases();
        yield return new WaitForEndOfFrame();

        // Fade into new scene
        yield return StartCoroutine(
            FadeCoroutine(1f, 0f)
        );

        isTransitioning = false;
    }


    private IEnumerator FadeCoroutine(
        float fromAlpha,
        float toAlpha)
    {
        if (fadeCanvas != null)
            fadeCanvas.SetActive(true);

        if (canvasGroup == null)
            canvasGroup = GetComponentInChildren<CanvasGroup>(true);

        if (canvasGroup == null)
            yield break;

        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = fromAlpha;

        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            // Use unscaled time so fades work even when timeScale == 0
            elapsed += Time.unscaledDeltaTime;

            float progress =
                Mathf.Clamp01(elapsed / fadeDuration);

            canvasGroup.alpha =
                Mathf.Lerp(
                    fromAlpha,
                    toAlpha,
                    progress
                );

            yield return null;
        }

        canvasGroup.alpha = toAlpha;

        if (toAlpha <= 0f)
            canvasGroup.blocksRaycasts = false;
    }


    public void FadeIn()
    {
        StartCoroutine(
            FadeCoroutine(1f, 0f)
        );
    }

    public void FadeOut()
    {
        StartCoroutine(
            FadeCoroutine(0f, 1f)
        );
    }
}