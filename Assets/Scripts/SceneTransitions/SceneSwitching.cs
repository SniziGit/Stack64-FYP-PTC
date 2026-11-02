using UnityEngine;

public class SceneSwitching : MonoBehaviour
{
    public void SwitchScene(string sceneName)
    {
        if (FadeOutLoading.Instance == null)
        {
            Debug.LogError(
                "No FadeOutLoading transition manager exists in the scene."
            );

            return;
        }

        FadeOutLoading.Instance.SwitchScene(sceneName);
    }
}