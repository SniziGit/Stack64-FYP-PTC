using UnityEngine;
using UnityEngine.AI;

namespace HeneGames.DialogueSystem
{
    /// <summary>
    /// Click-to-move controller for dialogue system characters.
    /// Uses NavMeshAgent for navigation and includes bounce animation.
    /// Note: This is a third-party script from HeneGames with its own animation system.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class ClickMovement : MonoBehaviour
    {
        private NavMeshAgent nav;
        [SerializeField] private GameObject characterSprite;
        [SerializeField] private LayerMask pointMask;

        [Header("Bounce Settings")]
        [SerializeField] private float bounceHeight = 0.15f;   // max vertical offset
        [SerializeField] private float bounceDuration = 0.5f;  // time per bounce
        [SerializeField] private float squashAmount = 0.15f;   // squash intensity
        [SerializeField] private float teeterAmount = 5f;      // rotation sway
        [SerializeField] private float resetLerpSpeed = 6f;    // ease back speed

        private Vector3 baseScale;
        private Quaternion baseRotation;
        private Vector3 baseLocalPos;

        private float bounceTimer;

        private void Start()
        {
            nav = GetComponent<NavMeshAgent>();
            baseScale = characterSprite.transform.localScale;
            baseRotation = characterSprite.transform.localRotation;
            baseLocalPos = characterSprite.transform.localPosition;
        }

        private void Update()
        {
            ClickMovementInput();
            AnimateSprite();
        }

        private void ClickMovementInput()
        {
            if (Input.GetMouseButtonDown(0))
            {
                Ray _ray = Camera.main.ScreenPointToRay(Input.mousePosition);

                if (Physics.Raycast(_ray, out RaycastHit _hit, 100f, pointMask))
                {
                    if (nav.enabled)
                    {
                        nav.SetDestination(_hit.point);
                    }
                }
            }
        }

        private void AnimateSprite()
        {
            if (nav.enabled && nav.velocity.magnitude > 0.1f)
            {
                // Advance bounce timer
                bounceTimer += Time.deltaTime;

                // Normalize bounce cycle [0..1]
                float t = (bounceTimer % bounceDuration) / bounceDuration;

                // Ball bounce curve: fast fall, squash, slow rise
                float bounceCurve = Mathf.Sin(t * Mathf.PI); // 0→1→0 with gravity feel

                // Vertical bounce
                characterSprite.transform.localPosition = baseLocalPos + new Vector3(0, bounceCurve * bounceHeight, 0);

                // Squash/stretch at ground contact
                float squash = (1 - bounceCurve) * squashAmount;
                characterSprite.transform.localScale = new Vector3(
                    baseScale.x + squash,
                    baseScale.y - squash,
                    baseScale.z
                );

                // Teeter sway
                characterSprite.transform.localRotation = baseRotation * Quaternion.Euler(0, 0, Mathf.Sin(t * Mathf.PI * 2f) * teeterAmount);
            }
            else
            {
                // Smoothly reset when idle
                characterSprite.transform.localScale = Vector3.Lerp(characterSprite.transform.localScale, baseScale, Time.deltaTime * resetLerpSpeed);
                characterSprite.transform.localRotation = Quaternion.Lerp(characterSprite.transform.localRotation, baseRotation, Time.deltaTime * resetLerpSpeed);
                characterSprite.transform.localPosition = Vector3.Lerp(characterSprite.transform.localPosition, baseLocalPos, Time.deltaTime * resetLerpSpeed);

                // Reset bounce cycle
                bounceTimer = 0f;
            }
        }

        public void StopMovement(bool _value)
        {
            nav.isStopped = _value;
        }
    }
}
