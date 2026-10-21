using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    private NavMeshAgent agent;
    private Camera mainCamera;
    private PlayerInputActions inputActions;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;
        mainCamera = Camera.main;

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
        Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 100f))
        {
            agent.destination = hit.point;
        }
    }
}