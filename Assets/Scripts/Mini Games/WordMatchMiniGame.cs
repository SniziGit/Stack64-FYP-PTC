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
    [SerializeField] private Image wordHolderGiant;
    [Space]
    [SerializeField] private GameObject PhraseHolder;
    [SerializeField] private TMP_Text Text1;
    [SerializeField] private TMP_Text Text2;
    [SerializeField] private TMP_Text Text3;
    [SerializeField] private TMP_Text Text4;
    [SerializeField] private TMP_Text Text5;
    [SerializeField] private Button confirmButton;

    [Header("Sentence Data")]
    [SerializeField] private string[] fullSentences = new string[]
    {
        "Please sit down so the bus driver can focus",
        "The door could not open because there was a bus in front",
        "The bus driver was trying to tell you that there was a bus in front"
    };

    [SerializeField] private string[] sentence1Words = new string[] { "Please", "sit down", "so the bus driver", "can focus" };
    [SerializeField] private string[] sentence2Words = new string[] { "The door", "could not open", "because there was", "a bus in front" };
    [SerializeField] private string[] sentence3Words = new string[] { "The bus driver", "was trying to tell you that", "there was a", "bus in front" };

    private int currentSentenceIndex = 0;
    private string[][] sentenceWords;

    private TMP_Text[] textFields;
    private Image[] wordHolders;
    private string[] currentWordOrder;
    private string[] placedWords;
    private TMP_Text[] placedTexts;
    private Vector3[] originalTextPositions;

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
        currentSentenceIndex = 0;
        textFields = new TMP_Text[] { Text1, Text2, Text3, Text4 };
        wordHolders = new Image[] { wordHolder1, wordHolder2, wordHolder3, wordHolder4 };
        placedWords = new string[4];
        placedTexts = new TMP_Text[4];
        originalTextPositions = new Vector3[4];

        // Initialize sentenceWords from serialized arrays
        sentenceWords = new string[][] { sentence1Words, sentence2Words, sentence3Words };

        // Store original positions
        for (int i = 0; i < textFields.Length; i++)
        {
            if (textFields[i] != null)
            {
                originalTextPositions[i] = textFields[i].transform.localPosition;
            }
        }

        SetupSentence(currentSentenceIndex);

        if (confirmButton != null)
            confirmButton.gameObject.SetActive(false);

        // Setup confirm button listener
        if (confirmButton != null)
        {
            confirmButton.onClick.RemoveAllListeners();
            confirmButton.onClick.AddListener(OnConfirmClicked);
        }

        // Setup click listeners for text fields
        for (int i = 0; i < textFields.Length; i++)
        {
            int index = i;
            if (textFields[i] != null)
            {
                EventTrigger trigger = textFields[i].gameObject.GetComponent<EventTrigger>() ?? textFields[i].gameObject.AddComponent<EventTrigger>();
                EventTrigger.Entry pointerClick = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
                pointerClick.callback.AddListener((data) => { OnWordClicked(index); });
                trigger.triggers.Clear();
                trigger.triggers.Add(pointerClick);
            }
        }

        // Setup click listeners for word holders (to clear)
        for (int i = 0; i < wordHolders.Length; i++)
        {
            int index = i;
            if (wordHolders[i] != null)
            {
                EventTrigger trigger = wordHolders[i].gameObject.GetComponent<EventTrigger>() ?? wordHolders[i].gameObject.AddComponent<EventTrigger>();
                EventTrigger.Entry pointerClick = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
                pointerClick.callback.AddListener((data) => { OnWordHolderClicked(index); });
                trigger.triggers.Clear();
                trigger.triggers.Add(pointerClick);
            }
        }

        OnTimeUp += HandleTimeUp;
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
        if (NPCCanvas != null)
            NPCCanvas.gameObject.SetActive(false);
        if (PhraseHolder != null)
            PhraseHolder.SetActive(false);
        if (wordDestinationHolder != null)
            wordDestinationHolder.SetActive(false);
        if (instructionText != null)
            instructionText.gameObject.SetActive(false);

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

    }

    private void SetupSentence(int sentenceIndex)
    {
        currentWordOrder = (string[])sentenceWords[sentenceIndex].Clone();
        ShuffleArray(currentWordOrder);

        // Reset all text fields to original parent and positions
        for (int i = 0; i < textFields.Length; i++)
        {
            if (textFields[i] != null)
            {
                textFields[i].transform.SetParent(PhraseHolder.transform);
                textFields[i].gameObject.SetActive(true);
            }
        }

        // Assign shuffled words to text fields
        for (int i = 0; i < textFields.Length; i++)
        {
            if (textFields[i] != null)
            {
                textFields[i].text = currentWordOrder[i];
            }
        }

        ClearWordHolders();
    }

    private void ShuffleArray(string[] array)
    {
        for (int i = array.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            string temp = array[i];
            array[i] = array[j];
            array[j] = temp;
        }
    }

    private void OnWordClicked(int index)
    {
        // Check if this text is already placed in a word holder
        for (int i = 0; i < placedTexts.Length; i++)
        {
            if (placedTexts[i] == textFields[index])
            {
                // Clear it from the word holder
                placedTexts[i].transform.SetParent(PhraseHolder.transform);
                placedTexts[i].gameObject.SetActive(true);

                // Find original position for this text field
                for (int j = 0; j < textFields.Length; j++)
                {
                    if (textFields[j] == placedTexts[i])
                    {
                        placedTexts[i].transform.localPosition = originalTextPositions[j];
                        break;
                    }
                }

                placedWords[i] = null;
                placedTexts[i] = null;

                if (confirmButton != null)
                    confirmButton.gameObject.SetActive(false);
                return;
            }
        }

        // Find first empty word holder
        for (int i = 0; i < placedWords.Length; i++)
        {
            if (placedWords[i] == null && placedTexts[i] == null)
            {
                placedWords[i] = textFields[index].text;
                placedTexts[i] = textFields[index];

                // Move text to word holder position
                textFields[index].transform.SetParent(wordHolders[i].transform);
                textFields[index].transform.localPosition = Vector3.zero;

                CheckAllWordsPlaced();
                return;
            }
        }
    }

    private void OnWordHolderClicked(int index)
    {
        if (placedWords[index] != null && placedTexts[index] != null)
        {
            // Return text to original position
            placedTexts[index].transform.SetParent(PhraseHolder.transform);
            placedTexts[index].gameObject.SetActive(true);

            placedWords[index] = null;
            placedTexts[index] = null;

            if (confirmButton != null)
                confirmButton.gameObject.SetActive(false);
        }
    }

    private void CheckAllWordsPlaced()
    {
        bool allPlaced = true;
        for (int i = 0; i < placedWords.Length; i++)
        {
            if (placedWords[i] == null)
            {
                allPlaced = false;
                break;
            }
        }

        if (allPlaced && confirmButton != null)
            confirmButton.gameObject.SetActive(true);
    }

    private void ClearWordHolders()
    {
        for (int i = 0; i < placedWords.Length; i++)
        {
            if (placedTexts[i] != null)
            {
                placedTexts[i].transform.SetParent(PhraseHolder.transform);
                placedTexts[i].gameObject.SetActive(true);

                // Find original position for this text field
                for (int j = 0; j < textFields.Length; j++)
                {
                    if (textFields[j] == placedTexts[i])
                    {
                        placedTexts[i].transform.localPosition = originalTextPositions[j];
                        break;
                    }
                }
            }
            placedWords[i] = null;
            placedTexts[i] = null;
        }

        if (confirmButton != null)
            confirmButton.gameObject.SetActive(false);
    }

    private void OnConfirmClicked()
    {
        string formedSentence = string.Join(" ", placedWords);
        string correctSentence = fullSentences[currentSentenceIndex];

        if (formedSentence == correctSentence)
        {
            StartCoroutine(ShowFeedback(true));
        }
        else
        {
            StartCoroutine(ShowFeedback(false));
        }
    }

    private IEnumerator ShowFeedback(bool isCorrect)
    {
        Image feedbackImage = isCorrect ? tickImage : crossImage;

        // Show feedback on all word holders
        List<Image> feedbackInstances = new List<Image>();
        for (int i = 0; i < wordHolders.Length; i++)
        {
            if (feedbackImage != null && wordHolders[i] != null)
            {
                Image instance = Instantiate(feedbackImage, wordHolders[i].transform.position, Quaternion.identity);
                instance.transform.SetParent(wordHolders[i].transform);
                instance.transform.localPosition = Vector3.zero;
                feedbackInstances.Add(instance);
            }
        }

        yield return new WaitForSeconds(1f);

        // Destroy feedback images
        foreach (Image instance in feedbackInstances)
        {
            if (instance != null)
                Destroy(instance.gameObject);
        }

        if (isCorrect)
        {
            currentSentenceIndex++;
            // Re-initialize sentenceWords in case arrays were changed
            sentenceWords = new string[][] { sentence1Words, sentence2Words, sentence3Words };

            if (currentSentenceIndex >= fullSentences.Length)
            {
                gameWon = true;
                EndMinigame();
            }
            else
            {
                SetupSentence(currentSentenceIndex);
            }
        }
        else
        {
            ClearWordHolders();
        }
    }
}
