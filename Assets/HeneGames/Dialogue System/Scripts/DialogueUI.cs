using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace HeneGames.DialogueSystem
{
    public class DialogueUI : MonoBehaviour
    {
        #region Singleton

        public static DialogueUI instance { get; private set; }

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }

            //Hide dialogue and interaction UI at awake
            dialogueWindow.SetActive(false);
            interactionUI.SetActive(false);
            if (inWorldInteractionPopup != null)
                inWorldInteractionPopup.SetActive(false);
        }

        #endregion

        private DialogueManager currentDialogueManager;
        private bool typing;
        private string currentMessage;
        private float startDialogueDelayTimer;
        private Transform currentPopupTarget;

        [Header("References")]
        [SerializeField] private Image portrait;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI messageText;
        [SerializeField] private GameObject dialogueWindow;
        [SerializeField] private GameObject interactionUI;
        [SerializeField] private GameObject inWorldInteractionPopup;
        [SerializeField] private Vector3 popupOffset = new Vector3(0f, 2f, 0f);

        [Header("Multiple Choice")]
        [SerializeField] private GameObject choicesPanel;
        [SerializeField] private Transform choicesContainer;
        [SerializeField] private Button choiceButtonPrefab;

        private bool choicesActive;
        private readonly List<Button> spawnedChoiceButtons = new List<Button>();

        [Header("Settings")]
        [SerializeField] private bool animateText = true;

        [Range(0.1f, 1f)]
        [SerializeField] private float textAnimationSpeed = 0.5f;

        [Header("Next sentence input")]
        public KeyCode actionInput = KeyCode.Space;

        private void Update()
        {
            //Delay timer
            if(startDialogueDelayTimer > 0f)
            {
                startDialogueDelayTimer -= Time.deltaTime;
            }

            if(inWorldInteractionPopup != null && inWorldInteractionPopup.activeSelf && currentPopupTarget != null)
            {
                inWorldInteractionPopup.transform.position = currentPopupTarget.position + popupOffset;
            }

            InputUpdate();
        }

        public virtual void InputUpdate()
        {
            //Next dialogue input
            if (Input.GetKeyDown(actionInput))
            {
                NextSentenceSoft();
            }
        }

        /// <summary>
        /// If a sentence is being written and this function is called, the sentence is completed instead of immediately moving to the next sentence.
        /// This function needs to be called twice if you want to switch to a new sentence.
        /// </summary>
        public void NextSentenceSoft()
        {

            if (choicesActive)
                return;

            if (startDialogueDelayTimer <= 0f)
            {
                if (!typing)
                {
                    NextSentenceHard();
                }
                else
                {
                    StopAllCoroutines();
                    typing = false;
                    messageText.text = currentMessage;
                }
            }
        }

        /// <summary>
        /// Even if a sentence is being written, with this function immediately moves to the next sentence.
        /// </summary>
        public void NextSentenceHard()
        {
            //Continue only if we have dialogue
            if (currentDialogueManager == null)
                return;

            //Tell the current dialogue manager to display the next sentence. This function also gives information if we are at the last sentence
            currentDialogueManager.NextSentence(out bool lastSentence);

            //If last sentence remove current dialogue manager
            if (lastSentence)
            {
                currentDialogueManager = null;
            }
        }

        public void StartDialogue(DialogueManager _dialogueManager)
        {
            //Delay timer
            startDialogueDelayTimer = 0.1f;

            //Store dialogue manager
            currentDialogueManager = _dialogueManager;

            //Start displaying dialogue
            currentDialogueManager.StartDialogue();
        }

        public void ShowSentence(DialogueCharacter _dialogueCharacter, string _message)
        {
            ClearChoices();
            StopAllCoroutines();

            dialogueWindow.SetActive(true);

            portrait.sprite = _dialogueCharacter.characterPhoto;
            nameText.text = _dialogueCharacter.characterName;
            currentMessage = _message;

            if (animateText)
            {
                StartCoroutine(WriteTextToTextmesh(_message, messageText));
            }
            else
            {
                messageText.text = _message;
            }
        }


        public void ShowChoices(List<DialogueChoice> choices, DialogueManager manager)
        {
            ClearChoices();

            if (choices == null || choices.Count == 0)
                return;

            choicesPanel.SetActive(true);
            choicesActive = true;

            foreach (DialogueChoice choice in choices)
            {
                Button button = Instantiate(choiceButtonPrefab, choicesContainer);
                spawnedChoiceButtons.Add(button);

                TMP_Text label = button.GetComponentInChildren<TMP_Text>();

                if (label != null)
                    label.text = choice.choiceText;

                DialogueChoice capturedChoice = choice;

                button.onClick.AddListener(() =>
                {
                    manager.SelectChoice(capturedChoice);
                });
            }
        }

        public void ClearChoices()
        {
            choicesActive = false;

            foreach (Button button in spawnedChoiceButtons)
            {
                if (button != null)
                    Destroy(button.gameObject);
            }

            spawnedChoiceButtons.Clear();

            if (choicesPanel != null)
                choicesPanel.SetActive(false);
        }

        public void EndDialogue(DialogueManager manager)
        {
            if (currentDialogueManager == manager)
                currentDialogueManager = null;

            ClearChoices();
        }


        public void ClearText()
        {
            dialogueWindow.SetActive(false);
        }

        public void ShowInteractionUI(bool _value)
        {
            if (interactionUI.activeSelf != _value) // only change if different
            {
                interactionUI.SetActive(_value);
            }
        }

        public void ShowInteractionUI(bool _value, Transform _target)
        {
            // Hide the old screen-space interaction UI
            if (interactionUI.activeSelf)
            {
                interactionUI.SetActive(false);
            }

            if (inWorldInteractionPopup == null)
                return;

            if (_value && _target != null)
            {
                currentPopupTarget = _target;

                // Position it immediately before showing it
                inWorldInteractionPopup.transform.position =
                    currentPopupTarget.position + popupOffset;

                inWorldInteractionPopup.SetActive(true);
            }
            else
            {
                inWorldInteractionPopup.SetActive(false);
                currentPopupTarget = null;
            }
        }

        public bool IsProcessingDialogue()
        {
            if(currentDialogueManager != null)
            {
                return true;
            }

            return false;
        }

        public bool IsTyping()
        {
            return typing;
        }

        public int CurrentDialogueSentenceLenght()
        {
            if (currentDialogueManager == null)
                return 0;

            return currentDialogueManager.CurrentSentenceLenght();
        }

        IEnumerator WriteTextToTextmesh(string _text, TextMeshProUGUI _textMeshObject)
        {
            typing = true;

            _textMeshObject.text = "";
            char[] _letters = _text.ToCharArray();

            float _speed = 1f - textAnimationSpeed;

            foreach(char _letter in _letters)
            {
                _textMeshObject.text += _letter;

                if(_textMeshObject.text.Length == _letters.Length)
                {
                    typing = false;
                }

                yield return new WaitForSeconds(0.1f * _speed);
            }
        }
    }
}