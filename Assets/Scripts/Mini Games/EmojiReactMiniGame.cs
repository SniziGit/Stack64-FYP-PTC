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
    [SerializeField] private TMPro.TextMeshProUGUI NPCThought;

    [SerializeField] private Image waitEmoji;
    [SerializeField] private Image busEmoji;
    [SerializeField] private Image inFrontEmoji;

    [SerializeField] private Image tickImage;
    [SerializeField] private Image crossImage;

    [SerializeField] GameObject winVFX;

    private int currentDialogueIndex = 0;
    private bool busEmojiClicked = false;
    private Image busTickImageInstance = null;

    // Tracking for third dialogue stage
    private bool stage3WaitClicked = false;
    private bool stage3BusClicked = false;
    private Image stage3WaitTickInstance = null;
    private Image stage3BusTickInstance = null;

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

        if (NPCCanvas != null)
            NPCCanvas.gameObject.SetActive(true);
        if (NPCThought != null)
        {
            NPCThought.gameObject.SetActive(true);
            NPCThought.text = "Please <b>wait</b>, thank you.";
        }
    }

    protected override void OnMinigameEnd()
    {

    }

    protected override void OnMinigameUpdate()
    {

    }

    private void OnWaitEmojiClicked()
    {
        if (currentDialogueIndex == 0 && NPCThought != null)
        {
            currentDialogueIndex = 1;
            NPCThought.text = "Got <b>Bus</b> <b>in front</b> please wait.";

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
                if (NPCThought != null)
                {
                    NPCThought.text = "Please <b>Wait</b>, Got <b>Bus</b> <b>In Front</b>";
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
                if (NPCThought != null)
                {
                    NPCThought.text = "<b>In Front</b> Got <b>Bus</b>, Please <b>wait</b> ah";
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

    private IEnumerator ShowFeedbackImage(Image feedbackImage, Vector3 position)
    {
        Image instantiatedImage = Instantiate(feedbackImage, position, Quaternion.identity);
        instantiatedImage.transform.SetParent(waitEmoji.transform.parent); // Parent to same canvas
        instantiatedImage.transform.position = position;

        yield return new WaitForSeconds(0.5f);

        Destroy(instantiatedImage.gameObject);
    }
}
