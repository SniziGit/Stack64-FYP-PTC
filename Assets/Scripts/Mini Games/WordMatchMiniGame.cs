using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using TypewriterDialoguePackage.VisualEditor;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
public class WordMatchMiniGame : MiniGameBase
{
    [Header("Mini Game Specific References")]
    [SerializeField] private GameObject NPC;
    [SerializeField] private Canvas NPCCanvas;
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private GameObject wordDestinationHolder;
    [SerializeField] private Image wordHolder1;
    [SerializeField] private Image wordHolder2;
    [SerializeField] private Image wordHolder3;
    [SerializeField] private Image wordHolder4;
    [Space]
    [SerializeField] private GameObject PhraseHolder;
    [SerializeField] private TMP_Text Text1;
    [SerializeField] private TMP_Text Text2;
    [SerializeField] private TMP_Text Text3;
    [SerializeField] private TMP_Text Text4;
    [SerializeField] private Button confirmButton;



    [SerializeField] private Image tickImage;
    [SerializeField] private Image crossImage;
    [SerializeField] GameObject winVFX;
    [SerializeField] GameObject loseVFX;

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
        if (PhraseHolder != null)
            PhraseHolder.SetActive(false);
        if (wordDestinationHolder != null)
            wordDestinationHolder.SetActive(false);

        yield return new WaitForSeconds(5f);

        if (instructionText != null)
            instructionText.gameObject.SetActive(false);

        StartMinigame();

        if (PhraseHolder != null)
            PhraseHolder.SetActive(true);
        if (wordDestinationHolder != null)
            wordDestinationHolder.SetActive(true);
    }

    protected override void OnMinigameEnd()
    {

    }

    protected override void OnMinigameUpdate()
    {

    }
}
