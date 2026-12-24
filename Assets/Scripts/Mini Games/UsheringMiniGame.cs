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
public class UsheringMiniGame : MiniGameBase
{
    [Header("Mini Game Specific UI References")]
    [SerializeField] private TMP_Text instructionsText;

    [Header("Mini Game Specific GameObject References/Settings")]
    [SerializeField] private GameObject[] npcs;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    private IEnumerator StartMinigameSequence()
    {
        yield return new WaitForSeconds(4f);

        if (instructionsText != null)
            instructionsText.gameObject.SetActive(false);

        StartMinigame();
    }

    protected override void OnMinigameStart()
    {

    }

    protected override void OnMinigameUpdate()
    {

    }

    protected override void OnMinigameEnd()
    {
        
    }
}
