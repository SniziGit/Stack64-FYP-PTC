using UnityEngine;
using TMPro;
using System.Collections;

namespace Storyline
{
    /// <summary>
    /// Simple NPC controller that shows dialogue when player enters range
    /// </summary>
    public class ReactiveNPCController : MonoBehaviour
    {
        [Header("Proximity Settings")]
        [SerializeField] private float detectionRange = 5f;
        [SerializeField] private LayerMask playerLayer;

        [Header("Dialogue Settings")]
        [SerializeField] private GameObject dialogueCanvas;
        [SerializeField] private TextMeshProUGUI dialogueText;
        [SerializeField] private float dialogueDisplayTime = 3f;
        [SerializeField] private float dialogueFadeSpeed = 1f;
        [SerializeField] private float dialogueHeightOffset = 2f;

        [Header("Dialogues")]
        [SerializeField] private string[] dialogues;

        // State
        private Transform playerTransform;
        private bool playerInRange = false;
        private bool canShowDialogue = true;
        private CanvasGroup dialogueCanvasGroup;
        private Coroutine proximityCheckCoroutine;

        private void Start()
        {
            // Find player
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerTransform = player.transform;
            }

            // Setup dialogue canvas
            if (dialogueCanvas != null)
            {
                dialogueCanvasGroup = dialogueCanvas.GetComponent<CanvasGroup>();
                if (dialogueCanvasGroup == null)
                {
                    dialogueCanvasGroup = dialogueCanvas.AddComponent<CanvasGroup>();
                }
                dialogueCanvas.SetActive(false);
            }

            // Start proximity checking
            proximityCheckCoroutine = StartCoroutine(CheckPlayerProximity());
        }

        private void Update()
        {
            UpdateDialoguePosition();
        }

        private IEnumerator CheckPlayerProximity()
        {
            while (true)
            {
                bool wasInRange = playerInRange;
                playerInRange = false;

                if (playerTransform != null)
                {
                    float distance = Vector3.Distance(transform.position, playerTransform.position);
                    playerInRange = distance <= detectionRange;
                }

                // Show dialogue when player enters range
                if (playerInRange && !wasInRange && canShowDialogue)
                {
                    if (dialogues != null && dialogues.Length > 0)
                    {
                        string dialogue = dialogues[Random.Range(0, dialogues.Length)];
                        StartCoroutine(ShowDialogue(dialogue));
                    }
                }

                yield return new WaitForSeconds(0.5f);
            }
        }

        private IEnumerator ShowDialogue(string text)
        {
            if (!canShowDialogue || dialogueCanvas == null || dialogueText == null)
                yield break;

            canShowDialogue = false;

            dialogueCanvas.SetActive(true);
            dialogueText.text = text;

            // Fade in
            yield return StartCoroutine(FadeCanvas(0f, 1f));

            // Display for duration
            yield return new WaitForSeconds(dialogueDisplayTime);

            // Fade out
            yield return StartCoroutine(FadeCanvas(1f, 0f));

            dialogueCanvas.SetActive(false);
            canShowDialogue = true;
        }

        private IEnumerator FadeCanvas(float from, float to)
        {
            if (dialogueCanvasGroup == null)
                yield break;

            float elapsedTime = 0f;
            while (elapsedTime < 1f / dialogueFadeSpeed)
            {
                elapsedTime += Time.deltaTime;
                dialogueCanvasGroup.alpha = Mathf.Lerp(from, to, elapsedTime * dialogueFadeSpeed);
                yield return null;
            }
            dialogueCanvasGroup.alpha = to;
        }

        private void UpdateDialoguePosition()
        {
            if (dialogueCanvas != null && dialogueCanvas.activeSelf)
            {
                Vector3 targetPosition = transform.position + Vector3.up * dialogueHeightOffset;
                dialogueCanvas.transform.position = targetPosition;
            }
        }

        public void ShowRandomDialogue()
        {
            if (dialogues != null && dialogues.Length > 0)
            {
                string dialogue = dialogues[Random.Range(0, dialogues.Length)];
                StartCoroutine(ShowDialogue(dialogue));
            }
        }

        private void OnDrawGizmosSelected()
        {
            // Draw detection range
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRange);
        }
    }
}
