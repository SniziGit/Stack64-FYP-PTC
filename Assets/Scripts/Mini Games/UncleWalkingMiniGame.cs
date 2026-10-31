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

    private bool shouldKeepPlayerActive = false;
    private Player playerScript;
    private Vector3 cameraOffset;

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
        player.transform.rotation = Quaternion.Euler(0, rotationY, 0);
        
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

        if (miniGameCamera != null)
        {
            miniGameCamera.transform.position = player.transform.position + cameraOffset;
        }
    }
}