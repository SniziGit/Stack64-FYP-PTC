using UnityEngine;
using System.Collections;

public class NPC : MonoBehaviour
{
    [SerializeField] private GameObject characterSprite;
    [SerializeField] private float squashAmount = 0.2f;
    [SerializeField] private float squashDuration = 0.25f;

    private Vector3 baseScale;

    private void Awake()
    {
        if (characterSprite == null) characterSprite = gameObject;
        baseScale = characterSprite.transform.localScale;
    }

    public void PlaySquashStretch()
    {
        StopAllCoroutines();
        StartCoroutine(SquashStretchRoutine());
    }

    private IEnumerator SquashStretchRoutine()
    {
        // Squash
        characterSprite.transform.localScale = new Vector3(
            baseScale.x + squashAmount,
            baseScale.y - squashAmount,
            baseScale.z
        );

        yield return new WaitForSeconds(squashDuration);

        // Stretch back
        characterSprite.transform.localScale = baseScale;
    }
}
