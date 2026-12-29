using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using TypewriterDialoguePackage.VisualEditor;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro.EditorUtilities;
using UnityEngine.AI;
public class AssumptionMiniGame : MiniGameBase
{
    [Header("Mini Game Specific UI References")]
    [SerializeField] private TMP_Text instructionsText;
    [SerializeField] private Joystick joystick;

    [Header("Mini Game Specific GameObject References/Settings")]
    [SerializeField] private GameObject camera;
    [SerializeField] private GameObject[] npcs;
    [SerializeField] private float moveSpeed = 5f;

    private bool movementAllowed = false;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        base.Start();
        StartCoroutine(StartMinigameSequence());
    }

    // Update is called once per frame
    void Update()
    {
        base.Update();
    }

    protected override void OnMinigameStart()
    {

    }

    private IEnumerator StartMinigameSequence()
    {
        // Hide game elements initially
        if (camera != null)
            camera.SetActive(false);

        yield return new WaitForSeconds(5f);

        // Hide instructions text
        if (instructionsText != null)
            instructionsText.gameObject.SetActive(false);

        // Allow movement after instructions are hidden
        movementAllowed = true;

        // Start the minigame (this starts the timer)
        StartMinigame();

        // Show game elements
        if (camera != null)
            camera.SetActive(true);
    }

    protected override void OnMinigameEnd()
    {

    }

    protected override void OnMinigameUpdate()
    {
        if (movementAllowed && joystick != null && camera != null)
        {
            float horizontalInput = joystick.Direction.x;
            Vector3 newPosition = camera.transform.position;
            newPosition.x += horizontalInput * moveSpeed * Time.deltaTime;
            camera.transform.position = newPosition;
        }
    }

    
}
