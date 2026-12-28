using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using TypewriterDialoguePackage.VisualEditor;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
public class EmojiReactMiniGame : MiniGameBase
{
    [Header("Mini Game Specific References")]
    [SerializeField] private GameObject NPC;
    [SerializeField] private Canvas NPCCanvas;
    [SerializeField] private TMPro.TextMeshProUGUI busDriverThoughts;

    [SerializeField] private Image waitEmoji;
    [SerializeField] private Image busEmoji;
    [SerializeField] private Image inFrontEmoji;
    [SerializeField] private Image redImage;
    [SerializeField] private Image greenImage;
    [SerializeField] private Image blueImage;


    [SerializeField] private Image tickImage;
    [SerializeField] private Image crossImage;

    [SerializeField] GameObject winVFX;
    [SerializeField] GameObject loseVFX;


    [Header("Text Colors")]
    [SerializeField] private Color waitColor = Color.red;
    [SerializeField] private Color busColor = Color.green;
    [SerializeField] private Color inFrontColor = Color.blue;

    private int currentDialogueIndex = 0;
    private bool busEmojiClicked = false;
    private Image busTickImageInstance = null;

    // Tracking for third dialogue stage
    private bool stage3WaitClicked = false;
    private bool stage3BusClicked = false;
    private Image stage3WaitTickInstance = null;
    private Image stage3BusTickInstance = null;

    // Tracking for fourth dialogue stage
    private bool stage4InFrontClicked = false;
    private bool stage4BusClicked = false;
    private Image stage4InFrontTickInstance = null;
    private Image stage4BusTickInstance = null;

    private string currentThoughtsText;
    private CanvasGroup npcCanvasGroup;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        base.Start();

        // Setup emoji click listeners
        if (waitEmoji != null)
        {
            EventTrigger trigger = waitEmoji.gameObject.GetComponent<EventTrigger>() ?? waitEmoji.gameObject.AddComponent<EventTrigger>();
            EventTrigger.Entry pointerClick = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            pointerClick.callback.AddListener((data) => { OnWaitEmojiClicked(); });
            trigger.triggers.Add(pointerClick);
        }

        if (busEmoji != null)
        {
            EventTrigger trigger = busEmoji.gameObject.GetComponent<EventTrigger>() ?? busEmoji.gameObject.AddComponent<EventTrigger>();
            EventTrigger.Entry pointerClick = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            pointerClick.callback.AddListener((data) => { OnBusEmojiClicked(); });
            trigger.triggers.Add(pointerClick);
        }

        if (inFrontEmoji != null)
        {
            EventTrigger trigger = inFrontEmoji.gameObject.GetComponent<EventTrigger>() ?? inFrontEmoji.gameObject.AddComponent<EventTrigger>();
            EventTrigger.Entry pointerClick = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            pointerClick.callback.AddListener((data) => { OnInFrontEmojiClicked(); });
            trigger.triggers.Add(pointerClick);
        }

        StartMinigame();
    }

    // Update is called once per frame
    void Update()
    {
        base.Update();
    }

    protected override void OnMinigameStart()
    {
        currentDialogueIndex = 0;
        busEmojiClicked = false;
        stage3WaitClicked = false;
        stage3BusClicked = false;
        stage4InFrontClicked = false;
        stage4BusClicked = false;

        if (NPCCanvas != null)
        {
            NPCCanvas.gameObject.SetActive(true);
            npcCanvasGroup = NPCCanvas.GetComponent<CanvasGroup>() ?? NPCCanvas.gameObject.AddComponent<CanvasGroup>();
            if (npcCanvasGroup != null)
                npcCanvasGroup.alpha = 1f;
        }
        if (busDriverThoughts != null)
            busDriverThoughts.gameObject.SetActive(true);
        SetThoughts($"Please <color=#{ColorUtility.ToHtmlStringRGBA(waitColor)}><b>wait</b></color>.");

        OnTimeUp += HandleTimeUp;
    }

    protected override void OnMinigameEnd()
    {
        if (busDriverThoughts != null)
            busDriverThoughts.gameObject.SetActive(false);
        if (NPCCanvas != null)
            NPCCanvas.gameObject.SetActive(false);
        if (waitEmoji != null)
            waitEmoji.gameObject.SetActive(false);
        if (busEmoji != null)
            busEmoji.gameObject.SetActive(false);
        if (inFrontEmoji != null)
            inFrontEmoji.gameObject.SetActive(false);
        if (redImage != null)
            redImage.gameObject.SetActive(false);
        if (greenImage != null)
            greenImage.gameObject.SetActive(false);
        if (blueImage != null)
            blueImage.gameObject.SetActive(false);

        if (gameWon && winVFX != null && NPC != null)
        {
            Instantiate(winVFX, NPC.transform.position, Quaternion.identity);
        }
        if (!gameWon && loseVFX != null && NPC != null)
        {
            Instantiate(loseVFX, NPC.transform.position, Quaternion.identity);
        }

        OnTimeUp -= HandleTimeUp;
    }

    private void HandleTimeUp()
    {
        gameWon = false;
    }

    private void OnDestroy()
    {
        OnTimeUp -= HandleTimeUp;
    }

    protected override void OnMinigameUpdate()
    {
        if (NPCCanvas != null)
        {
            if (npcCanvasGroup != null)
                npcCanvasGroup.alpha = 1f;
            if (!NPCCanvas.gameObject.activeSelf)
                NPCCanvas.gameObject.SetActive(true);
        }
        if (busDriverThoughts != null)
        {
            if (!busDriverThoughts.gameObject.activeSelf)
                busDriverThoughts.gameObject.SetActive(true);
            if (currentThoughtsText != null && busDriverThoughts.text != currentThoughtsText)
                busDriverThoughts.text = currentThoughtsText;
        }
    }

    private void SetThoughts(string text)
    {
        currentThoughtsText = text;
        if (busDriverThoughts != null)
            busDriverThoughts.text = text;
    }

    private void OnWaitEmojiClicked()
    {
        if (currentDialogueIndex == 0 && busDriverThoughts != null)
        {
            currentDialogueIndex = 1;
            SetThoughts($"Got <color=#{ColorUtility.ToHtmlStringRGBA(busColor)}><b>Bus</b></color> <color=#{ColorUtility.ToHtmlStringRGBA(inFrontColor)}><b>in front</b></color>.");

            if (tickImage != null && waitEmoji != null)
            {
                StartCoroutine(ShowFeedbackImage(tickImage, waitEmoji.transform.position));
            }
        }
        else if (currentDialogueIndex == 1)
        {
            // Fail state: waitEmoji clicked during second dialogue (either first or second)
            if (crossImage != null && waitEmoji != null)
            {
                StartCoroutine(ShowFeedbackImage(crossImage, waitEmoji.transform.position));
            }

            // Destroy tick on busEmoji and reset if it exists
            if (busTickImageInstance != null)
            {
                Destroy(busTickImageInstance.gameObject);
                busTickImageInstance = null;
            }
            busEmojiClicked = false;
        }
        else if (currentDialogueIndex == 2)
        {
            if (!stage3WaitClicked && !stage3BusClicked)
            {
                // Correct: waitEmoji clicked first
                stage3WaitClicked = true;
                stage3WaitTickInstance = Instantiate(tickImage, waitEmoji.transform.position, Quaternion.identity);
                stage3WaitTickInstance.transform.SetParent(waitEmoji.transform.parent);
                stage3WaitTickInstance.transform.position = waitEmoji.transform.position;
            }
            else
            {
                // Wrong order: show cross
                if (crossImage != null && waitEmoji != null)
                {
                    StartCoroutine(ShowFeedbackImage(crossImage, waitEmoji.transform.position));
                }
                ResetStage3();
            }
        }
        else if (currentDialogueIndex == 3)
        {
            if (stage4InFrontClicked && stage4BusClicked)
            {
                // Correct: waitEmoji clicked third - complete the minigame
                if (tickImage != null && waitEmoji != null)
                {
                    StartCoroutine(ShowFeedbackImage(tickImage, waitEmoji.transform.position));
                }
                ResetStage4();

                gameWon = true;
                EndMinigame();
            }
            else
            {
                // Wrong order: show cross
                if (crossImage != null && waitEmoji != null)
                {
                    StartCoroutine(ShowFeedbackImage(crossImage, waitEmoji.transform.position));
                }
                ResetStage4();
            }
        }
    }

    private void OnBusEmojiClicked()
    {
        if (currentDialogueIndex == 0)
        {
            // Fail state: wrong emoji during first dialogue
            if (crossImage != null && busEmoji != null)
            {
                StartCoroutine(ShowFeedbackImage(crossImage, busEmoji.transform.position));
            }
        }
        else if (currentDialogueIndex == 1 && !busEmojiClicked)
        {
            busEmojiClicked = true;

            // Show tick image indefinitely
            if (tickImage != null && busEmoji != null)
            {
                busTickImageInstance = Instantiate(tickImage, busEmoji.transform.position, Quaternion.identity);
                busTickImageInstance.transform.SetParent(waitEmoji.transform.parent);
                busTickImageInstance.transform.position = busEmoji.transform.position;
            }
        }
        else if (currentDialogueIndex == 2)
        {
            if (stage3WaitClicked && !stage3BusClicked)
            {
                // Correct: busEmoji clicked second after waitEmoji
                stage3BusClicked = true;
                stage3BusTickInstance = Instantiate(tickImage, busEmoji.transform.position, Quaternion.identity);
                stage3BusTickInstance.transform.SetParent(waitEmoji.transform.parent);
                stage3BusTickInstance.transform.position = busEmoji.transform.position;
            }
            else
            {
                // Wrong order: show cross
                if (crossImage != null && busEmoji != null)
                {
                    StartCoroutine(ShowFeedbackImage(crossImage, busEmoji.transform.position));
                }
                ResetStage3();
            }
        }
        else if (currentDialogueIndex == 3)
        {
            if (stage4InFrontClicked && !stage4BusClicked)
            {
                // Correct: busEmoji clicked second after inFrontEmoji
                stage4BusClicked = true;
                stage4BusTickInstance = Instantiate(tickImage, busEmoji.transform.position, Quaternion.identity);
                stage4BusTickInstance.transform.SetParent(waitEmoji.transform.parent);
                stage4BusTickInstance.transform.position = busEmoji.transform.position;
            }
            else
            {
                // Wrong order: show cross
                if (crossImage != null && busEmoji != null)
                {
                    StartCoroutine(ShowFeedbackImage(crossImage, busEmoji.transform.position));
                }
                ResetStage4();
            }
        }
    }

    private void OnInFrontEmojiClicked()
    {
        if (currentDialogueIndex == 0)
        {
            // Fail state: wrong emoji during first dialogue
            if (crossImage != null && inFrontEmoji != null)
            {
                StartCoroutine(ShowFeedbackImage(crossImage, inFrontEmoji.transform.position));
            }
        }
        else if (currentDialogueIndex == 1)
        {
            if (!busEmojiClicked)
            {
                // Fail state: inFrontEmoji clicked first
                if (crossImage != null && inFrontEmoji != null)
                {
                    StartCoroutine(ShowFeedbackImage(crossImage, inFrontEmoji.transform.position));
                }
            }
            else
            {
                // Correct sequence: busEmoji clicked, now inFrontEmoji
                if (tickImage != null && inFrontEmoji != null)
                {
                    StartCoroutine(ShowFeedbackImage(tickImage, inFrontEmoji.transform.position));
                }

                // Destroy tick on busEmoji
                if (busTickImageInstance != null)
                {
                    Destroy(busTickImageInstance.gameObject);
                    busTickImageInstance = null;
                }

                busEmojiClicked = false;

                // Advance to next dialogue
                currentDialogueIndex = 2;
                if (busDriverThoughts != null)
                {
                    SetThoughts($"Please <color=#{ColorUtility.ToHtmlStringRGBA(waitColor)}><b>Wait</b></color>, Got <color=#{ColorUtility.ToHtmlStringRGBA(busColor)}><b>Bus</b></color> <color=#{ColorUtility.ToHtmlStringRGBA(inFrontColor)}><b>In Front</b></color>");
                }
            }
        }
        else if (currentDialogueIndex == 2)
        {
            if (stage3WaitClicked && stage3BusClicked)
            {
                // Correct: inFrontEmoji clicked third (correct sequence)
                if (tickImage != null && inFrontEmoji != null)
                {
                    StartCoroutine(ShowFeedbackImage(tickImage, inFrontEmoji.transform.position));
                }

                // Destroy all stage 3 ticks
                if (stage3WaitTickInstance != null)
                {
                    Destroy(stage3WaitTickInstance.gameObject);
                    stage3WaitTickInstance = null;
                }
                if (stage3BusTickInstance != null)
                {
                    Destroy(stage3BusTickInstance.gameObject);
                    stage3BusTickInstance = null;
                }

                // Advance to final dialogue
                currentDialogueIndex = 3;
                if (busDriverThoughts != null)
                {
                    SetThoughts($"<color=#{ColorUtility.ToHtmlStringRGBA(inFrontColor)}><b>In Front</b></color> Got <color=#{ColorUtility.ToHtmlStringRGBA(busColor)}><b>Bus</b></color>, Please <color=#{ColorUtility.ToHtmlStringRGBA(waitColor)}><b>wait</b></color> ah");
                }
            }
            else
            {
                // Wrong order: show cross
                if (crossImage != null && inFrontEmoji != null)
                {
                    StartCoroutine(ShowFeedbackImage(crossImage, inFrontEmoji.transform.position));
                }
                ResetStage3();
            }
        }
        else if (currentDialogueIndex == 3)
        {
            if (!stage4InFrontClicked && !stage4BusClicked)
            {
                // Correct: inFrontEmoji clicked first
                stage4InFrontClicked = true;
                stage4InFrontTickInstance = Instantiate(tickImage, inFrontEmoji.transform.position, Quaternion.identity);
                stage4InFrontTickInstance.transform.SetParent(waitEmoji.transform.parent);
                stage4InFrontTickInstance.transform.position = inFrontEmoji.transform.position;
            }
            else
            {
                // Wrong order: show cross
                if (crossImage != null && inFrontEmoji != null)
                {
                    StartCoroutine(ShowFeedbackImage(crossImage, inFrontEmoji.transform.position));
                }
                ResetStage4();
            }
        }
    }

    private void ResetStage3()
    {
        // Destroy all stage 3 ticks
        if (stage3WaitTickInstance != null)
        {
            Destroy(stage3WaitTickInstance.gameObject);
            stage3WaitTickInstance = null;
        }
        if (stage3BusTickInstance != null)
        {
            Destroy(stage3BusTickInstance.gameObject);
            stage3BusTickInstance = null;
        }
        stage3WaitClicked = false;
        stage3BusClicked = false;
    }

    private void ResetStage4()
    {
        // Destroy all stage 4 ticks
        if (stage4InFrontTickInstance != null)
        {
            Destroy(stage4InFrontTickInstance.gameObject);
            stage4InFrontTickInstance = null;
        }
        if (stage4BusTickInstance != null)
        {
            Destroy(stage4BusTickInstance.gameObject);
            stage4BusTickInstance = null;
        }
        stage4InFrontClicked = false;
        stage4BusClicked = false;
    }

    private IEnumerator ShowFeedbackImage(Image feedbackImage, Vector3 position)
    {
        Image instantiatedImage = Instantiate(feedbackImage, position, Quaternion.identity);
        instantiatedImage.transform.SetParent(waitEmoji.transform.parent); // Parent to same canvas
        instantiatedImage.transform.position = position;

        yield return new WaitForSeconds(0.5f);

        Destroy(instantiatedImage.gameObject);
    }
}
