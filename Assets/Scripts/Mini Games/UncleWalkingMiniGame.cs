using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TypewriterDialoguePackage.VisualEditor;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class UncleWalkingMiniGame : MiniGameBase
{
    [Header("Mini Game Specific References")]
    [SerializeField] private Image tapLeftIcon;
    [SerializeField] private Image tapRightIcon;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] GameObject endTrigger;

    private bool shouldKeepPlayerActive = false;
    private Player playerScript;
    private Vector3 cameraOffset;
    private float currentRotationY = 0f;

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject == player && gameObject.CompareTag("UncleGameManager"))
        {
            shouldKeepPlayerActive = true;
            StartMinigame();
        }
    }

    protected override void OnMinigameStart()
    {
        if (shouldKeepPlayerActive && player != null)
        {
            player.SetActive(true);
            playerScript = player.GetComponent<Player>();
            if (playerScript != null) playerScript.canMove = false;

            player.transform.position = new Vector3(-14.31f, -0.483f, -0.26f);
            currentRotationY = 0f;
            player.transform.rotation = Quaternion.Euler(0, 0, 0);
            tapLeftIcon.gameObject.SetActive(true);
            tapRightIcon.gameObject.SetActive(true);

            if (miniGameCamera != null)
            {
                cameraOffset = miniGameCamera.transform.position - player.transform.position;
            }
        }
    }

    protected override void OnMinigameEnd()
    {
        shouldKeepPlayerActive = false;
        if (playerScript != null) playerScript.canMove = true;
        tapLeftIcon.gameObject.SetActive(false);
        tapRightIcon.gameObject.SetActive(false);
    }

    protected override void OnMinigameUpdate()
    {
        if (miniGameCamera != null && player != null)
        {
            miniGameCamera.transform.position = player.transform.position + cameraOffset;
        }
    }

    protected override void Start()
    {
        if (tapLeftIcon != null)
        {
            Button button = tapLeftIcon.GetComponent<Button>();
            if (button == null) button = tapLeftIcon.gameObject.AddComponent<Button>();
            button.onClick.AddListener(OnTapLeftIconClicked);
        }
        if (tapRightIcon != null)
        {
            Button button = tapRightIcon.GetComponent<Button>();
            if (button == null) button = tapRightIcon.gameObject.AddComponent<Button>();
            button.onClick.AddListener(OnTapRightIconClicked);
        }
    }

    void Update()
    {
    }

    private void OnTapLeftIconClicked()
    {
        if (player != null)
        {
            MovePlayer(moveSpeed, 20f);
        }
    }

    private void OnTapRightIconClicked()
    {
        if (player != null)
        {
            MovePlayer(moveSpeed, -20f);
        }
    }

    private void MovePlayer(float distance, float rotationY)
    {
        currentRotationY += rotationY;
        player.transform.rotation = Quaternion.Euler(0, currentRotationY, 0);

        if (currentRotationY > 50f || currentRotationY < -50f)
        {
            UnityEngine.AI.NavMeshAgent agent = player.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null)
            {
                agent.enabled = false;
            }
            player.transform.rotation = Quaternion.Euler(90, currentRotationY, 0);
            player.GetComponent<MonoBehaviour>().StartCoroutine(FallAndReset());
        }
        else
        {
            UnityEngine.AI.NavMeshAgent agent = player.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null && agent.enabled)
            {
                Vector3 currentPos = player.transform.position;
                Vector3 targetPos = currentPos + Vector3.right * distance;
                agent.SetDestination(targetPos);
            }
            else
            {
                player.transform.position += Vector3.right * distance;
            }
        }

        if (miniGameCamera != null)
        {
            miniGameCamera.transform.position = player.transform.position + cameraOffset;
        }
    }

    private IEnumerator FallAndReset()
    {
        yield return new WaitForSeconds(1f);
        player.transform.position = new Vector3(-14.31f, -0.483f, -0.26f);
        currentRotationY = 0f;
        player.transform.rotation = Quaternion.Euler(0, 0, 0);
        UnityEngine.AI.NavMeshAgent agent = player.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null)
        {
            agent.enabled = true;
            agent.ResetPath();
        }
    }
}