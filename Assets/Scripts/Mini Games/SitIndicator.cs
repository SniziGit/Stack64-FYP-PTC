using UnityEngine;
using System.Collections;

public class SitIndicator : MonoBehaviour
{
    private Light targetLight;

    [Header("Blink Settings")]
    [Tooltip("Time the light stays ON (seconds)")]
    public float onTime = 0.5f;
    [Tooltip("Time the light stays OFF (seconds)")]
    public float offTime = 0.5f;

    void Start()
    {
        // Automatically grab the Light component attached to this GameObject
        targetLight = GetComponent<Light>();

        if (targetLight != null)
        {
            StartCoroutine(BlinkRoutine());
        }
        else
        {
            Debug.LogError("No Light component found on this GameObject!", this);
        }
    }

    IEnumerator BlinkRoutine()
    {
        while (true)
        {
            // Turn light ON
            targetLight.enabled = true;
            yield return new WaitForSeconds(onTime);

            // Turn light OFF
            targetLight.enabled = false;
            yield return new WaitForSeconds(offTime);
        }
    }
}
