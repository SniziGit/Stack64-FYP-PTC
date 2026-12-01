using System.Collections;
using UnityEngine;

public class TextSplash : MonoBehaviour
{
    [Header("Animation Settings")]
    [SerializeField] private GameObject splashContainer;
    [SerializeField] private float startDelay = 0f;
    [SerializeField] private float easeInDuration = 0.5f;
    [SerializeField] private float holdDuration = 1f;
    [SerializeField] private float fadeOutDuration = 0.5f;
    [SerializeField] private float bounceStrength = 0.2f;
    [SerializeField] private float bounceDecay = 0.5f;

    private CanvasGroup canvasGroup;
    private Vector3 originalScale;
    private bool isAnimating;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    private void Start()
    {
        InitializeSplash();
    }

    private void InitializeSplash()
    {
        originalScale = transform.localScale;
        canvasGroup.alpha = 0f;
        transform.localScale = Vector3.zero;
    }

    public void PlaySplash()
    {
        if (isAnimating)
            return;
        splashContainer.SetActive(true);
        StartCoroutine(SplashCoroutine());
    }

    private IEnumerator SplashCoroutine()
    {
        isAnimating = true;

        // Wait before starting
        if (startDelay > 0f)
            yield return new WaitForSecondsRealtime(startDelay);

        // Ease in with bounce and fade in
        yield return StartCoroutine(EaseInBounceCoroutine());

        // Hold
        yield return new WaitForSecondsRealtime(holdDuration);

        // Fade out
        yield return StartCoroutine(FadeOutCoroutine());

        isAnimating = false;
        gameObject.SetActive(false);
    }

    private IEnumerator EaseInBounceCoroutine()
    {
        float elapsed = 0f;

        while (elapsed < easeInDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / easeInDuration);

            // Fade in
            canvasGroup.alpha = progress;

            // Scale with bounce effect
            float bounce = BounceOut(progress);
            transform.localScale = originalScale * bounce;

            yield return null;
        }

        // Ensure final state
        canvasGroup.alpha = 1f;
        transform.localScale = originalScale;
    }

    private IEnumerator FadeOutCoroutine()
    {
        float elapsed = 0f;

        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / fadeOutDuration);

            canvasGroup.alpha = 1f - progress;

            yield return null;
        }

        canvasGroup.alpha = 0f;
    }

    private float BounceOut(float t)
    {
        if (t < 1 / 2.75f)
        {
            return 7.5625f * t * t;
        }
        else if (t < 2 / 2.75f)
        {
            return 7.5625f * (t -= 1.5f / 2.75f) * t + 0.75f;
        }
        else if (t < 2.5 / 2.75f)
        {
            return 7.5625f * (t -= 2.25f / 2.75f) * t + 0.9375f;
        }
        else
        {
            return 7.5625f * (t -= 2.625f / 2.75f) * t + 0.984375f;
        }
    }
}
