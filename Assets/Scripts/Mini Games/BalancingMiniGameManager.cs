using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TypewriterDialoguePackage.VisualEditor;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
public class BalancingMiniGameManager : MiniGameBase
{
    [Header("Camera Indices")]
    [Tooltip("Index of minigame camera in CinemachineCameraManager")]
    [SerializeField] private int minigameCameraIndex = 1;
    [SerializeField] private GameObject playerSprite;

    [Header("Mini Game Specific References")]
    [SerializeField] private Image holdLeftIcon;
    [SerializeField] private Image holdRightIcon;
    [SerializeField] GameObject failVFX;
    [SerializeField] GameObject winVFX;
    //[SerializeField] private Level1Director level1Director;


    private bool shouldKeepPlayerActive = false;
    private Player playerScript;
    private SpriteAnimator playerSpriteAnimator;
    private UnityEngine.AI.NavMeshAgent playerAgent;
    private GameObject minigameCameraObj;
    private Vector3 cameraOffset;
    private float currentRotationY = 0f;
    private Collider triggerCollider;
    private int lastDirection = 0; // 0 = none, 1 = left, -1 = right


    protected override void Start()
    {
        shouldKeepPlayerActive = true;
        StartMinigame();
    }

    protected override void Update()
    {

    }

    protected override void OnMinigameStart()
    {
        if (shouldKeepPlayerActive && player != null)
        {
            player.SetActive(true);
            playerScript = player.GetComponent<Player>();
            if (playerScript != null)
            {
                playerScript.canMove = false;
                playerScript.externalControl = true;
            }

            holdLeftIcon.gameObject.SetActive(true);
            holdRightIcon.gameObject.SetActive(true);
        }
    }

    protected override void OnMinigameEnd()
    {
        holdLeftIcon.gameObject.SetActive(false);
        holdRightIcon.gameObject.SetActive(false);
    }

    protected override void OnMinigameUpdate()
    {
        
    }

    private void OnHoldLeftIconHeld()
    {
        
    }

    private void OnHoldRightIconHeld()
    {
        
    }

    private void TriggerFailState()
    {
        
    }
}

