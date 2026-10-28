using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    private NavMeshAgent agent;
    private PlayerInputActions inputActions;

    [SerializeField] private GameObject characterSprite;
    [SerializeField] private LayerMask pointMask;

    [Header("Movement Settings")]
    [SerializeField] private float bounceHeight = 0.15f;   // max vertical offset
    [SerializeField] private float bounceDuration = 0.5f;  // time per bounce
    [SerializeField] private float squashAmount = 0.15f;   // squash intensity
    [SerializeField] private float teeterAmount = 5f;      // rotation sway
    [SerializeField] private float resetLerpSpeed = 6f;    // ease back speed

    private Vector3 baseScale;
    private Quaternion baseRotation;
    private Vector3 baseLocalPos;
    private float bounceTimer;

    public bool canMove = true;

    public Player Instance { get; private set; }
    public void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;
        baseScale = characterSprite.transform.localScale;
        baseRotation = characterSprite.transform.localRotation;
        baseLocalPos = characterSprite.transform.localPosition;

        // Initialize input actions
        inputActions = new PlayerInputActions();
        inputActions.Player.Newaction.performed += OnClick; inputActions.Enable();
    }

    void OnDestroy()
    {
        // Clean up input actions
        if (inputActions != null)
        {
            inputActions.Player.Newaction.performed -= OnClick; inputActions.Disable();
            inputActions.Dispose();
        }
    }

    private void OnClick(InputAction.CallbackContext context)
    {
        if (!canMove)
            return;

        if (!gameObject.activeInHierarchy || !agent.enabled || !agent.isOnNavMesh)
            return;

        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 100f, pointMask))
        {
            agent.destination = hit.point;
        }
    }
    private void Update()
    {
        AnimateSprite();
    }

    private void AnimateSprite()
    {
        if (agent.enabled && agent.velocity.magnitude > 0.1f)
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
}