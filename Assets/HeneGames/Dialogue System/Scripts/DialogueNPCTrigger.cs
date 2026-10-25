using UnityEngine;
using cherrydev;

namespace HeneGames.DialogueSystem
{
    public class DialogueNPCTrigger : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DialogBehaviour dialogBehaviour;
        [SerializeField] private DialogNodeGraph dialogGraph;
        [SerializeField] private GameObject interactionPopup;
        [SerializeField] private Player player;

        [SerializeField]
        private Vector3 interactionPopupOffset = new Vector3(0f, 2f, 0f);

        [Header("Settings")]
        [SerializeField] private KeyCode interactionKey = KeyCode.Space;

        private bool playerInRange;
        private bool isDialogueActive;
        private bool waitForKeyRelease;


        private void Start()
        {
            if (dialogBehaviour != null)
            {
                dialogBehaviour.OnDialogStarted.AddListener(OnDialogStart);
                dialogBehaviour.OnDialogFinished.AddListener(OnDialogEnd);
            }
        }

        private void Update()
        {
            if (waitForKeyRelease)
            {
                 if (!Input.GetKey(interactionKey))
                {
                    waitForKeyRelease = false;
                }
                return;
            }

            if (playerInRange && !isDialogueActive && Input.GetKeyDown(interactionKey))
            {
                StartDialogue();
            }
        }

        private void LateUpdate()
        {
            if (interactionPopup == null || !playerInRange)
                return;

            // Follow the NPC's position with the configured offset
            interactionPopup.transform.position =
                transform.position + interactionPopupOffset;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                playerInRange = true;
                if (player == null)
                    player = other.GetComponent<Player>();
                if (interactionPopup != null)
                {
                    interactionPopup.transform.position =
                        transform.position + interactionPopupOffset;

                    interactionPopup.SetActive(true);
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                playerInRange = false;
                if (interactionPopup != null)
                    interactionPopup.SetActive(false);
            }
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                playerInRange = true;
                if (player == null)
                    player = collision.GetComponent<Player>();
                if (interactionPopup != null)
                {
                    interactionPopup.transform.position =
                        transform.position + interactionPopupOffset;

                    interactionPopup.SetActive(true);
                }
            }
        }

        private void OnTriggerExit2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                playerInRange = false;
                if (interactionPopup != null)
                    interactionPopup.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (dialogBehaviour != null)
            {
                dialogBehaviour.OnDialogStarted.RemoveListener(OnDialogStart);
                dialogBehaviour.OnDialogFinished.RemoveListener(OnDialogEnd);
            }
        }

        private void OnDialogStart()
        {
            if (player != null)
                player.canMove = false;
            if (interactionPopup != null)
                interactionPopup.SetActive(false);
        }

        private void OnDialogEnd()
        {
            isDialogueActive = false;
            if (player != null)
                player.canMove = true;
            if (dialogBehaviour != null)
                dialogBehaviour.gameObject.SetActive(false);
        }


        public void StartDialogue()
        {
            if (isDialogueActive)
            {
                return;
            }

            if (dialogBehaviour == null || dialogGraph == null)
                return;

            isDialogueActive = true;
            waitForKeyRelease = true;

            if (!dialogBehaviour.gameObject.activeInHierarchy)
            {
                dialogBehaviour.gameObject.SetActive(true);
            }

            dialogBehaviour.StartDialog(dialogGraph);
        }

        private System.Collections.IEnumerator StartDialogueNextFrame()
        {
            yield return null;

            if (dialogBehaviour == null || dialogGraph == null)
                yield break;

            if (!dialogBehaviour.gameObject.activeInHierarchy)
            {
                Debug.LogError(
                    "DialogBehaviour is still inactive in the hierarchy!"
                );
                yield break;
            }

            dialogBehaviour.StartDialog(dialogGraph);
        }

    }
}
