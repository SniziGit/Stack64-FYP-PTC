using System.Collections;
using UnityEngine;

/// <summary>
/// Shared coroutine helpers used across minigames, cutscenes, and UI.
/// All methods return IEnumerator — call via StartCoroutine on any MonoBehaviour.
/// </summary>
public static class CoroutineUtils
{
    /// <summary>
    /// Waits until the animator is no longer in transition and its current
    /// state has finished playing (normalizedTime >= 1).
    /// </summary>
    public static IEnumerator WaitForAnimator(Animator animator)
    {
        if (animator == null)
            yield break;

        // Wait a frame to ensure the animator has updated and transitioned
        yield return null;

        // Wait while the animation is still playing
        yield return new WaitWhile(() =>
            animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1 &&
            !animator.IsInTransition(0)
        );
    }

    /// <summary>
    /// Instantiates a VFX prefab, activates it, plays its ParticleSystem
    /// (if any), then deactivates and destroys it after the lifetime.
    /// Returns the spawned instance.
    /// </summary>
    public static GameObject SpawnVFX(MonoBehaviour runner, GameObject prefab, Vector3 position, float lifetime = 1f)
    {
        if (prefab == null || runner == null)
            return null;

        GameObject instance = Object.Instantiate(prefab, position, Quaternion.identity);
        instance.SetActive(true);

        ParticleSystem ps = instance.GetComponent<ParticleSystem>();
        if (ps != null)
            ps.Play();

        runner.StartCoroutine(PlayAndDestroyVFX(instance, lifetime));
        return instance;
    }

    /// <summary>
    /// Waits for the VFX lifetime, deactivates it, then destroys it shortly after.
    /// </summary>
    public static IEnumerator PlayAndDestroyVFX(GameObject vfxInstance, float lifetime = 1f)
    {
        yield return new WaitForSeconds(lifetime);
        vfxInstance.SetActive(false);
        Object.Destroy(vfxInstance, 0.5f);
    }

    /// <summary>
    /// Fades a CanvasGroup's alpha from one value to another over a duration.
    /// </summary>
    public static IEnumerator FadeCanvasGroup(CanvasGroup canvasGroup, float from, float to, float duration)
    {
        if (canvasGroup == null || duration <= 0f)
            yield break;

        canvasGroup.alpha = from;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        canvasGroup.alpha = to;
    }
}
