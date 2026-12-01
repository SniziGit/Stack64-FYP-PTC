using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Blinking : MonoBehaviour
{
    [Header("Eyelid References")]
    [SerializeField] private GameObject eyelidContainer;
    [SerializeField] private RectTransform topEyelid;
    [SerializeField] private RectTransform bottomEyelid;

    [Header("Animation Settings")]
    [SerializeField] private float blinkDuration = 0.5f;
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private float holdDuration = 0.1f;
    [SerializeField] private float closedYPosition = 0f;
    [SerializeField] private float openedYPosition = 0f;

    private CanvasGroup eyelidCanvasGroup;

    private Vector2 topEyelidStartPos;
    private Vector2 bottomEyelidStartPos;

    private bool isBlinking;

    private void Awake()
    {
        if (eyelidContainer != null)
        {
            eyelidCanvasGroup = eyelidContainer.GetComponent<CanvasGroup>();
            if (eyelidCanvasGroup == null)
                eyelidCanvasGroup = eyelidContainer.AddComponent<CanvasGroup>();
        }
    }

    private void Start()
    {
        InitializeEyelids();
    }

    private void InitializeEyelids()
    {
        if (topEyelid != null)
        {
            topEyelidStartPos = topEyelid.anchoredPosition;
            Debug.Log($"[Blinking] topEyelidStartPos initialized to: {topEyelidStartPos}");
        }
        else
        {
            Debug.LogWarning("[Blinking] topEyelid is null in InitializeEyelids");
        }

        if (bottomEyelid != null)
        {
            bottomEyelidStartPos = bottomEyelid.anchoredPosition;
            Debug.Log($"[Blinking] bottomEyelidStartPos initialized to: {bottomEyelidStartPos}");
        }
        else
        {
            Debug.LogWarning("[Blinking] bottomEyelid is null in InitializeEyelids");
        }

        // Set initial alpha to 0
        if (eyelidCanvasGroup != null)
        {
            eyelidCanvasGroup.alpha = 0f;
            Debug.Log("[Blinking] Set initial alpha to 0");
        }
    }

    public void Blink()
    {
        if (isBlinking)
            return;
        if (eyelidContainer != null)
            eyelidContainer.SetActive(true);
        StartCoroutine(BlinkCoroutine());
    }

    public void BlinkAndHold()
    {
        if (isBlinking)
            return;
        if (eyelidContainer != null)
            eyelidContainer.SetActive(true);
        StartCoroutine(BlinkAndHoldCoroutine());
    }

    public void Open()
    {
        if (eyelidContainer != null)
            eyelidContainer.SetActive(true);
        StartCoroutine(OpenCoroutine());
    }

    private IEnumerator BlinkCoroutine()
    {
        isBlinking = true;

        // Close eyes (move to center with fade in)
        yield return StartCoroutine(EyelidAnimationCoroutine(true));

        // Hold closed position
        yield return new WaitForSecondsRealtime(holdDuration);

        // Open eyes (move back to start with fade out)
        yield return StartCoroutine(EyelidAnimationCoroutine(false));

        isBlinking = false;
    }

    private IEnumerator BlinkAndHoldCoroutine()
    {
        isBlinking = true;

        // Close eyes (move to center with fade in)
        yield return StartCoroutine(EyelidAnimationCoroutine(true));

        // Keep eyes closed - do not open
        isBlinking = false;
    }

    private IEnumerator OpenCoroutine()
    {
        // Ensure eyelids start at closed position
        if (topEyelid != null)
            topEyelid.anchoredPosition = new Vector2(topEyelidStartPos.x, closedYPosition);

        if (bottomEyelid != null)
            bottomEyelid.anchoredPosition = new Vector2(bottomEyelidStartPos.x, -closedYPosition);

        if (eyelidCanvasGroup != null)
            eyelidCanvasGroup.alpha = 1f;

        // Animate from closed to opened position
        float elapsed = 0f;
        while (elapsed < blinkDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / blinkDuration);
            float fadeProgress = Mathf.Clamp01(elapsed / fadeDuration);

            if (topEyelid != null)
            {
                topEyelid.anchoredPosition = Vector2.Lerp(
                    new Vector2(topEyelidStartPos.x, closedYPosition),
                    new Vector2(topEyelidStartPos.x, openedYPosition),
                    progress
                );
            }

            if (bottomEyelid != null)
            {
                bottomEyelid.anchoredPosition = Vector2.Lerp(
                    new Vector2(bottomEyelidStartPos.x, -closedYPosition),
                    new Vector2(bottomEyelidStartPos.x, -openedYPosition),
                    progress
                );
            }

            if (eyelidCanvasGroup != null)
                eyelidCanvasGroup.alpha = 1f - fadeProgress;

            yield return null;
        }

        // Ensure final state
        if (topEyelid != null)
            topEyelid.anchoredPosition = new Vector2(topEyelidStartPos.x, openedYPosition);

        if (bottomEyelid != null)
            bottomEyelid.anchoredPosition = new Vector2(bottomEyelidStartPos.x, -openedYPosition);

        if (eyelidCanvasGroup != null)
            eyelidCanvasGroup.alpha = 0f;
    }

    private IEnumerator EyelidAnimationCoroutine(bool closing)
    {
        float elapsed = 0f;

        while (elapsed < blinkDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / blinkDuration);
            float fadeProgress = Mathf.Clamp01(elapsed / fadeDuration);

            if (closing)
            {
                // Move toward closed Y position and fade in
                if (topEyelid != null)
                {
                    topEyelid.anchoredPosition = Vector2.Lerp(
                        topEyelidStartPos,
                        new Vector2(topEyelidStartPos.x, closedYPosition),
                        progress
                    );
                }

                if (bottomEyelid != null)
                {
                    bottomEyelid.anchoredPosition = Vector2.Lerp(
                        bottomEyelidStartPos,
                        new Vector2(bottomEyelidStartPos.x, -closedYPosition),
                        progress
                    );
                }

                if (eyelidCanvasGroup != null)
                    eyelidCanvasGroup.alpha = fadeProgress;
            }
            else
            {
                // Move back to start and fade out
                if (topEyelid != null)
                {
                    topEyelid.anchoredPosition = Vector2.Lerp(
                        new Vector2(topEyelidStartPos.x, closedYPosition),
                        topEyelidStartPos,
                        progress
                    );
                }

                if (bottomEyelid != null)
                {
                    bottomEyelid.anchoredPosition = Vector2.Lerp(
                        new Vector2(bottomEyelidStartPos.x, -closedYPosition),
                        bottomEyelidStartPos,
                        progress
                    );
                }

                if (eyelidCanvasGroup != null)
                    eyelidCanvasGroup.alpha = 1f - fadeProgress;
            }

            yield return null;
        }

        // Ensure final state
        if (closing)
        {
            if (topEyelid != null)
                topEyelid.anchoredPosition = new Vector2(topEyelidStartPos.x, closedYPosition);

            if (bottomEyelid != null)
                bottomEyelid.anchoredPosition = new Vector2(bottomEyelidStartPos.x, -closedYPosition);

            if (eyelidCanvasGroup != null)
                eyelidCanvasGroup.alpha = 1f;
        }
        else
        {
            if (topEyelid != null)
                topEyelid.anchoredPosition = topEyelidStartPos;

            if (bottomEyelid != null)
                bottomEyelid.anchoredPosition = bottomEyelidStartPos;

            if (eyelidCanvasGroup != null)
                eyelidCanvasGroup.alpha = 0f;
        }
    }
}
