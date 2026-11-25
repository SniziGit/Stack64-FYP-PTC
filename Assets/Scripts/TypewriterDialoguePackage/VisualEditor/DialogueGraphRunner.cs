using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.Events;
using TMPro;
using UnityEngine.UI;
using TypewriterDialoguePackage.Components;
using TypewriterDialoguePackage.Utility;
using Unity.Cinemachine;

namespace TypewriterDialoguePackage.VisualEditor
{
    /// <summary>
    /// Runtime component that executes a dialogue graph.
    /// Handles node execution, state management, and UI integration.
    /// </summary>
    public class DialogueGraphRunner : MonoBehaviour
    {
        [Serializable]
        public class VariableOverride
        {
            public string variableName;
            public bool overrideGraphDefault;
            public string stringValue;
            public int integerValue;
            public float floatValue;
            public bool booleanValue;

            public object GetValue(SetVariableNode.VariableType variableType)
            {
                switch (variableType)
                {
                    case SetVariableNode.VariableType.Integer:
                        return integerValue;
                    case SetVariableNode.VariableType.Float:
                        return floatValue;
                    case SetVariableNode.VariableType.Boolean:
                        return booleanValue;
                    default:
                        return stringValue;
                }
            }
        }

        [Serializable]
        public class FunctionBinding
        {
            public string functionName;
            public UnityEvent function = new UnityEvent();
        }

        [Serializable]
        public class ButtonBinding
        {
            public string inputName;
            public Button button;
        }

        [Serializable]
        public class SpeakerTransformBinding
        {
            public string speakerName;
            public Transform speakerTransform;
        }

        [Serializable]
        public class SpeakerCameraBinding
        {
            public string speakerName;
            public CinemachineCamera speakerCamera;
        }

        [Header("Dialogue Graph")]
        [SerializeField] private DialogueGraph[] dialogueGraphs = new DialogueGraph[0];
        [SerializeField] private int activeGraphIndex = 0;
        [SerializeField] private bool playOnStart = true;

        [Header("UI References")]
        [SerializeField] private GameObject dialoguePanel;
        [SerializeField] private TextMeshProUGUI dialogueText;
        [SerializeField] private TextMeshProUGUI speakerNameText;
        [SerializeField] private Image speakerSpriteImage;
        [SerializeField] private GameObject choicePanel;
        [SerializeField] private GameObject choiceButtonPrefab;

        [Header("World Space UI")]
        [SerializeField] private GameObject worldSpaceTextPrefab;
        [SerializeField] private GameObject worldSpaceChoiceButtonPrefab;
        [SerializeField] private GameObject worldSpaceChoicePanelPrefab;

        [Header("Typing Sound")]
        [SerializeField] private AudioClip typingSound;

        [Header("Skip Settings")]
        [Tooltip("Key to advance to next dialogue step after text is fully displayed. Typewriter is skipped by clicking/tapping.")]
        [SerializeField] private KeyCode skipKey = KeyCode.Space;

        [Header("Component References")]
        [SerializeField] private TextEffectManager textEffectManager;
        [SerializeField] private PopupManager popupManager;

        [Header("Graph Bindings")]
        [SerializeField] private List<VariableOverride> variableOverrides = new List<VariableOverride>();
        [SerializeField] private List<FunctionBinding> functionBindings = new List<FunctionBinding>();
        [SerializeField] private List<ButtonBinding> buttonBindings = new List<ButtonBinding>();
        [SerializeField] private List<SpeakerTransformBinding> speakerTransformBindings = new List<SpeakerTransformBinding>();
        [SerializeField] private List<SpeakerCameraBinding> speakerCameraBindings = new List<SpeakerCameraBinding>();
        [SerializeField] private bool autoswapCamToSpeaker = true;
        [SerializeField] private bool resetCameraOnDialogueEnd = true;

        // Runtime state
        private DialogueContext context;
        private DialogueNode currentNode;
        private bool isRunning = false;
        private bool isWaitingForInput = false;
        private bool suppressCameraReset = false;
        private bool skipAllActive = false;

        // World space UI tracking
        private GameObject currentWorldSpaceText;
        private GameObject currentWorldSpaceChoicePanel;
        private List<GameObject> currentWorldSpaceChoices = new List<GameObject>();

        // Active typewriter effect for skipping
        private TypewriterEffect activeTypewriter;

        private static int activeDialogueCount;

        /// <summary>
        /// True while any DialogueGraphRunner is actively running a dialogue.
        /// </summary>
        public static bool AnyDialogueRunning => activeDialogueCount > 0;

        public bool IsRunning => isRunning;
        public bool IsWaitingForInput => isWaitingForInput;
        public DialogueGraph[] DialogueGraphs => dialogueGraphs;
        public int ActiveGraphIndex => activeGraphIndex;

        /// <summary>
        /// Event called when dialogue starts.
        /// </summary>
        public System.Action OnDialogueStart;

        /// <summary>
        /// Event called when dialogue ends.
        /// </summary>
        public System.Action OnDialogueEnd;

        /// <summary>
        /// Event called when a text node is executed.
        /// </summary>
        public System.Action<string, string, Sprite> OnTextDisplay; // speaker, text, sprite

        /// <summary>
        /// Event called when choices are presented.
        /// </summary>
        public System.Action<List<string>> OnChoicesPresented;

        private void OnValidate()
        {
            SynchronizeGraphBindings();
        }

        public bool SynchronizeGraphBindings()
        {
            if (dialogueGraphs == null || dialogueGraphs.Length == 0)
            {
                return false;
            }

            if (variableOverrides == null) variableOverrides = new List<VariableOverride>();
            if (functionBindings == null) functionBindings = new List<FunctionBinding>();
            if (buttonBindings == null) buttonBindings = new List<ButtonBinding>();
            if (speakerTransformBindings == null) speakerTransformBindings = new List<SpeakerTransformBinding>();
            if (speakerCameraBindings == null) speakerCameraBindings = new List<SpeakerCameraBinding>();

            // Collect all variable names from all graphs
            HashSet<string> variableNames = new HashSet<string>();
            HashSet<string> functionNames = new HashSet<string>();
            HashSet<string> buttonInputNames = new HashSet<string>();
            HashSet<string> speakerNames = new HashSet<string>();

            foreach (DialogueGraph graph in dialogueGraphs)
            {
                if (graph != null)
                {
                    foreach (DialogueVariableDefinition variable in graph.Variables)
                    {
                        if (variable != null && !string.IsNullOrWhiteSpace(variable.variableName))
                        {
                            variableNames.Add(variable.variableName);
                        }
                    }

                    foreach (string functionName in graph.FunctionNames)
                    {
                        if (!string.IsNullOrWhiteSpace(functionName))
                        {
                            functionNames.Add(functionName);
                        }
                    }

                    foreach (string buttonInputName in graph.ButtonInputNames)
                    {
                        if (!string.IsNullOrWhiteSpace(buttonInputName))
                        {
                            buttonInputNames.Add(buttonInputName);
                        }
                    }

                    foreach (string speakerName in graph.SpeakerNames)
                    {
                        if (!string.IsNullOrWhiteSpace(speakerName))
                        {
                            speakerNames.Add(speakerName);
                        }
                    }
                }
            }

            bool changed = SynchronizeBindings(
                variableOverrides,
                variableNames,
                binding => binding.variableName,
                variableName => new VariableOverride { variableName = variableName });
            changed |= SynchronizeBindings(
                functionBindings,
                functionNames,
                binding => binding.functionName,
                functionName => new FunctionBinding { functionName = functionName });
            changed |= SynchronizeBindings(
                buttonBindings,
                buttonInputNames,
                binding => binding.inputName,
                inputName => new ButtonBinding { inputName = inputName });
            changed |= SynchronizeBindings(
                speakerTransformBindings,
                speakerNames,
                binding => binding.speakerName,
                speakerName => new SpeakerTransformBinding { speakerName = speakerName });
            changed |= SynchronizeBindings(
                speakerCameraBindings,
                speakerNames,
                binding => binding.speakerName,
                speakerName => new SpeakerCameraBinding { speakerName = speakerName });

            foreach (FunctionBinding binding in functionBindings)
            {
                if (binding.function == null)
                {
                    binding.function = new UnityEvent();
                    changed = true;
                }
            }

            return changed;
        }

        private static bool SynchronizeBindings<T>(List<T> bindings, IEnumerable<string> declaredNames, Func<T, string> getName, Func<string, T> createBinding)
            where T : class
        {
            HashSet<string> validNames = new HashSet<string>();
            foreach (string name in declaredNames)
            {
                if (!string.IsNullOrWhiteSpace(name))
                {
                    validNames.Add(name);
                }
            }

            bool changed = false;
            HashSet<string> retainedNames = new HashSet<string>();
            for (int i = bindings.Count - 1; i >= 0; i--)
            {
                string name = bindings[i] == null ? null : getName(bindings[i]);
                if (string.IsNullOrWhiteSpace(name) || !validNames.Contains(name) || !retainedNames.Add(name))
                {
                    bindings.RemoveAt(i);
                    changed = true;
                }
            }

            foreach (string name in validNames)
            {
                if (!retainedNames.Contains(name))
                {
                    bindings.Add(createBinding(name));
                    changed = true;
                }
            }

            return changed;
        }

        private void Start()
        {
            if (playOnStart && dialogueGraphs != null && dialogueGraphs.Length > 0 && activeGraphIndex >= 0 && activeGraphIndex < dialogueGraphs.Length)
            {
                StartDialogue();
            }
        }

        private void Update()
        {
            if (!isRunning)
                return;

            // Handle skip key input - only works after text is fully displayed (waiting for input)
            // During typing, clicking/tapping the screen skips the typewriter effect
            if (isWaitingForInput && Input.GetKeyDown(skipKey))
            {
                SkipCurrentStep();
            }
        }

        /// <summary>
        /// Start executing the dialogue graph.
        /// </summary>
        public void StartDialogue()
        {
            StartDialogue(activeGraphIndex);
        }

        /// <summary>
        /// Start executing a specific dialogue graph by index.
        /// </summary>
        public void StartDialogue(int graphIndex)
        {
            if (dialogueGraphs == null || dialogueGraphs.Length == 0)
            {
                Debug.LogError("No dialogue graphs assigned!");
                return;
            }

            if (graphIndex < 0 || graphIndex >= dialogueGraphs.Length)
            {
                Debug.LogError($"Invalid graph index: {graphIndex}. Must be between 0 and {dialogueGraphs.Length - 1}.");
                return;
            }

            activeGraphIndex = graphIndex;

            if (dialogueGraphs[activeGraphIndex] == null)
            {
                Debug.LogError($"Dialogue graph at index {activeGraphIndex} is null!");
                return;
            }

            if (isRunning)
            {
                Debug.LogWarning("Dialogue is already running!");
                return;
            }

            context = new DialogueContext();
            InitializeGraphVariables();
            isRunning = true;
            activeDialogueCount++;
            isWaitingForInput = false;
            skipAllActive = false;

            DialogueNode startNode = dialogueGraphs[activeGraphIndex].GetStartNode();
            if (startNode == null)
            {
                Debug.LogError("No start node found in dialogue graph!");
                EndDialogue();
                return;
            }

            OnDialogueStart?.Invoke();
            ExecuteNode(startNode);
        }

        /// <summary>
        /// Wrapper method for Unity Events to start dialogue by index.
        /// Use this in Unity Inspector events instead of StartDialogue(int).
        /// </summary>
        public void StartDialogueInt(int graphIndex)
        {
            StartDialogue(graphIndex);
        }

        /// <summary>
        /// Stop the dialogue execution.
        /// </summary>
        public void StopDialogue()
        {
            if (isRunning)
                activeDialogueCount--;
            isRunning = false;
            isWaitingForInput = false;
            currentNode = null;
            activeTypewriter = null;
            skipAllActive = false;

            if (textEffectManager != null)
            {
                textEffectManager.StopCurrentEffect();
            }

            // Clear UI
            if (dialogueText != null)
            {
                dialogueText.text = "";
            }
            if (speakerNameText != null)
            {
                speakerNameText.text = "";
            }
            if (speakerSpriteImage != null)
            {
                speakerSpriteImage.sprite = null;
                speakerSpriteImage.enabled = false;
            }
            if (choicePanel != null)
            {
                choicePanel.SetActive(false);
            }

            // Hide dialogue panel
            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(false);
            }

            // Clear world space UI
            ClearWorldSpaceText();
            ClearWorldSpaceChoices();

            OnDialogueEnd?.Invoke();
        }

        /// <summary>
        /// Set the dialogue graph to run.
        /// </summary>
        public void SetDialogueGraph(DialogueGraph graph)
        {
            if (dialogueGraphs == null)
            {
                dialogueGraphs = new DialogueGraph[1];
            }

            if (dialogueGraphs.Length == 0)
            {
                dialogueGraphs = new DialogueGraph[1];
            }

            dialogueGraphs[0] = graph;
            activeGraphIndex = 0;
            SynchronizeGraphBindings();
        }

        /// <summary>
        /// Add a dialogue graph to the array.
        /// </summary>
        public void AddDialogueGraph(DialogueGraph graph)
        {
            if (graph == null)
            {
                Debug.LogWarning("Cannot add null dialogue graph.");
                return;
            }

            if (dialogueGraphs == null)
            {
                dialogueGraphs = new DialogueGraph[0];
            }

            Array.Resize(ref dialogueGraphs, dialogueGraphs.Length + 1);
            dialogueGraphs[dialogueGraphs.Length - 1] = graph;
            SynchronizeGraphBindings();
        }

        /// <summary>
        /// Get the currently active dialogue graph.
        /// </summary>
        public DialogueGraph GetActiveGraph()
        {
            if (dialogueGraphs == null || dialogueGraphs.Length == 0)
            {
                return null;
            }

            if (activeGraphIndex < 0 || activeGraphIndex >= dialogueGraphs.Length)
            {
                return null;
            }

            return dialogueGraphs[activeGraphIndex];
        }

        private void InitializeGraphVariables()
        {
            SynchronizeGraphBindings();

            DialogueGraph activeGraph = GetActiveGraph();
            if (activeGraph == null)
            {
                return;
            }

            foreach (DialogueVariableDefinition definition in activeGraph.Variables)
            {
                if (definition == null || string.IsNullOrWhiteSpace(definition.variableName))
                {
                    continue;
                }

                VariableOverride variableOverride = variableOverrides.Find(binding => binding.variableName == definition.variableName);
                object value = definition.GetDefaultValue();
                if (variableOverride != null && variableOverride.overrideGraphDefault)
                {
                    value = variableOverride.GetValue(definition.variableType);
                }

                context.SetVariable(definition.variableName, value);
            }
        }

        /// <summary>
        /// Execute a dialogue node.
        /// </summary>
        private void ExecuteNode(DialogueNode node)
        {
            if (node == null)
            {
                EndDialogue();
                return;
            }

            currentNode = node;
            context.SetCurrentNode(node.NodeGuid);

            // Execute the node's logic
            node.Execute(context);

            // Handle node type-specific logic
            HandleNodeExecution(node);
        }

        /// <summary>
        /// Handle node type-specific execution logic.
        /// </summary>
        private void HandleNodeExecution(DialogueNode node)
        {
            switch (node)
            {
                case StartNode startNode:
                    HandleStartNode(startNode);
                    break;

                case TextNode textNode:
                    HandleTextNode(textNode);
                    break;

                case ChoiceNode choiceNode:
                    HandleChoiceNode(choiceNode);
                    break;

                case ConditionNode conditionNode:
                    HandleConditionNode(conditionNode);
                    break;

                case SetVariableNode setVarNode:
                    HandleSetVariableNode(setVarNode);
                    break;

                case WaitNode waitNode:
                    HandleWaitNode(waitNode);
                    break;

                case EventNode eventNode:
                    HandleEventNode(eventNode);
                    break;

                case EndNode endNode:
                    HandleEndNode(endNode);
                    break;

                default:
                    // Default behavior: move to next node
                    MoveToNextNode();
                    break;
            }
        }

        /// <summary>
        /// Handle start node execution.
        /// </summary>
        private void HandleStartNode(StartNode node)
        {
            // Clear any previous world space UI
            ClearWorldSpaceText();
            ClearWorldSpaceChoices();

            // Show dialogue panel when start node is executed
            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(true);
            }
            MoveToNextNode();
        }

        /// <summary>
        /// Handle text node execution.
        /// </summary>
        private void HandleTextNode(TextNode node)
        {
            string text = context.GetTemporaryData<string>("dialogueText");
            string speaker = context.GetTemporaryData<string>("speakerName");
            Sprite speakerSprite = context.GetTemporaryData<Sprite>("speakerSprite");
            bool enableTypewriter = context.GetTemporaryData<bool>("enableTypewriterEffect");
            bool clickToProceed = context.GetTemporaryData<bool>("clickToProceed");
            bool displayInWorldSpace = context.GetTemporaryData<bool>("displayInWorldSpace");

            ClearWorldSpaceText();

            // Auto-switch camera to speaker's camera if enabled
            if (autoswapCamToSpeaker)
            {
                SwitchToSpeakerCamera(speaker);
            }

            if (displayInWorldSpace)
            {
                if (dialoguePanel != null)
                {
                    dialoguePanel.SetActive(false);
                }
                HandleWorldSpaceText(node, text, speaker, speakerSprite, enableTypewriter, clickToProceed, GetSpeakerTransform(speaker));
            }
            else
            {
                HandleScreenSpaceText(node, text, speaker, speakerSprite, enableTypewriter, clickToProceed);
            }
        }

        /// <summary>
        /// Get the bound transform for a speaker name.
        /// </summary>
        private Transform GetSpeakerTransform(string speakerName)
        {
            if (string.IsNullOrWhiteSpace(speakerName) || speakerTransformBindings == null)
            {
                return null;
            }

            SpeakerTransformBinding binding = speakerTransformBindings.Find(item => item != null && item.speakerName == speakerName);
            return binding?.speakerTransform;
        }

        /// <summary>
        /// Get the bound Cinemachine camera for a speaker name.
        /// </summary>
        private CinemachineCamera GetSpeakerCamera(string speakerName)
        {
            if (string.IsNullOrWhiteSpace(speakerName) || speakerCameraBindings == null)
            {
                return null;
            }

            SpeakerCameraBinding binding = speakerCameraBindings.Find(item => item != null && item.speakerName == speakerName);
            return binding?.speakerCamera;
        }

        /// <summary>
        /// Switch to the camera bound to the specified speaker.
        /// </summary>
        private void SwitchToSpeakerCamera(string speakerName)
        {
            CinemachineCamera speakerCamera = GetSpeakerCamera(speakerName);
            if (speakerCamera != null)
            {
                CinemachineCameraManager cameraManager = CinemachineCameraManager.Instance;
                if (cameraManager != null)
                {
                    cameraManager.SwitchToCamera(speakerCamera);
                }
                else
                {
                    Debug.LogWarning("CinemachineCameraManager instance not found. Cannot switch camera.", this);
                }
            }
        }

        /// <summary>
        /// Handle text display in screen space (dialogue panel).
        /// </summary>
        private void HandleScreenSpaceText(TextNode node, string text, string speaker, Sprite speakerSprite, bool enableTypewriter, bool clickToProceed)
        {
            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(true);
            }

            // Update UI
            if (speakerNameText != null)
            {
                speakerNameText.text = speaker;
            }

            if (speakerSpriteImage != null)
            {
                speakerSpriteImage.sprite = speakerSprite;
                speakerSpriteImage.enabled = speakerSprite != null;
            }

            if (dialogueText != null)
            {
                if (enableTypewriter)
                {
                    // Use TypewriterEffect component
                    TypewriterEffect typewriter = dialogueText.GetComponent<TypewriterEffect>();
                    if (typewriter == null)
                    {
                        typewriter = dialogueText.gameObject.AddComponent<TypewriterEffect>();
                    }

                    typewriter.charactersPerSecond = node.typingSpeed;
                    typewriter.SetTypingSound(typingSound);
                    typewriter.SetText(text);
                    activeTypewriter = typewriter;
                    StartCoroutine(WaitForTypewriterThenProceed(typewriter, clickToProceed, node.autoAdvanceDelay));
                }
                else
                {
                    // Show text immediately
                    dialogueText.text = text;
                    OnTextDisplay?.Invoke(speaker, text, speakerSprite);

                    if (clickToProceed)
                    {
                        StartCoroutine(WaitForInputThenProceed());
                    }
                    else
                    {
                        StartCoroutine(WaitForTimeThenProceed(Mathf.Max(0f, node.autoAdvanceDelay)));
                    }
                }
            }
            else
            {
                MoveToNextNode();
            }
        }

        /// <summary>
        /// Handle text display in world space (over speaker transform).
        /// </summary>
        private void HandleWorldSpaceText(TextNode node, string text, string speaker, Sprite speakerSprite, bool enableTypewriter, bool clickToProceed, Transform speakerTransform)
        {
            if (speakerTransform == null)
            {
                Debug.LogWarning($"World space display enabled but no transform is bound for speaker '{speaker}'. Falling back to screen space.", this);
                HandleScreenSpaceText(node, text, speaker, speakerSprite, enableTypewriter, clickToProceed);
                return;
            }

            if (worldSpaceTextPrefab == null)
            {
                Debug.LogWarning("World space text prefab not assigned. Falling back to screen space.", this);
                HandleScreenSpaceText(node, text, speaker, speakerSprite, enableTypewriter, clickToProceed);
                return;
            }

            // Create world space text object
            currentWorldSpaceText = Instantiate(worldSpaceTextPrefab, speakerTransform.position + Vector3.up * 2f, Quaternion.identity);
            currentWorldSpaceText.transform.SetParent(speakerTransform);

            TextMeshProUGUI worldText = currentWorldSpaceText.GetComponent<TextMeshProUGUI>();
            if (worldText == null)
            {
                worldText = currentWorldSpaceText.GetComponentInChildren<TextMeshProUGUI>();
            }

            if (worldText != null)
            {
                if (enableTypewriter)
                {
                    TypewriterEffect typewriter = worldText.GetComponent<TypewriterEffect>();
                    if (typewriter == null)
                    {
                        typewriter = worldText.gameObject.AddComponent<TypewriterEffect>();
                    }

                    typewriter.charactersPerSecond = node.typingSpeed;
                    typewriter.SetTypingSound(typingSound);
                    typewriter.SetText(text);
                    activeTypewriter = typewriter;
                    StartCoroutine(WaitForTypewriterThenProceed(typewriter, clickToProceed, node.autoAdvanceDelay));
                }
                else
                {
                    worldText.text = text;
                    OnTextDisplay?.Invoke(speaker, text, speakerSprite);

                    if (clickToProceed)
                    {
                        StartCoroutine(WaitForInputThenProceed());
                    }
                    else
                    {
                        StartCoroutine(WaitForTimeThenProceed(Mathf.Max(0f, node.autoAdvanceDelay)));
                    }
                }
            }
            else
            {
                Debug.LogError("World space text prefab must have a TextMeshProUGUI component.", this);
                Destroy(currentWorldSpaceText);
                currentWorldSpaceText = null;
                MoveToNextNode();
            }
        }

        /// <summary>
        /// Clear the current world space text object.
        /// </summary>
        private void ClearWorldSpaceText()
        {
            if (currentWorldSpaceText != null)
            {
                Destroy(currentWorldSpaceText);
                currentWorldSpaceText = null;
            }
            activeTypewriter = null;
        }

        /// <summary>
        /// Handle choice node execution.
        /// </summary>
        private void HandleChoiceNode(ChoiceNode node)
        {
            // Disable skip all when reaching a choice node
            skipAllActive = false;

            List<ChoiceNode.ChoiceOption> choices = node.GetValidChoices(context);
            if (choices.Count == 0)
            {
                Debug.LogWarning($"Choice node '{node.NodeName}' has no valid options. Add choices or check their conditions.", this);
                EndDialogue();
                return;
            }

            List<string> choiceTexts = new List<string>();

            foreach (var choice in choices)
            {
                choiceTexts.Add(choice.choiceText);
            }

            OnChoicesPresented?.Invoke(choiceTexts);

            bool displayInWorldSpace = context.GetTemporaryData<bool>("displayInWorldSpace");
            string speaker = context.GetTemporaryData<string>("speakerName");

            ClearWorldSpaceChoices();

            if (displayInWorldSpace)
            {
                if (choicePanel != null)
                {
                    choicePanel.SetActive(false);
                }
                DisplayWorldSpaceChoices(node, choices, speaker, GetSpeakerTransform(speaker));
            }
            else
            {
                // Display choices in UI
                if (choicePanel != null && choiceButtonPrefab != null)
                {
                    DisplayChoicesUI(node, choices);
                }
                else
                {
                    List<string> missingReferences = new List<string>();
                    if (choicePanel == null) missingReferences.Add("Choice Panel");
                    if (choiceButtonPrefab == null) missingReferences.Add("Choice Button Prefab");
                    Debug.LogWarning($"Choice UI is missing: {string.Join(", ", missingReferences)}. Assign these fields on DialogueGraphRunner.", this);
                    // Default to first choice
                    SelectChoice(node, 0);
                }
            }
        }

        /// <summary>
        /// Handle end node execution.
        /// </summary>
        private void HandleEndNode(EndNode node)
        {
            string endReason = context.GetTemporaryData<string>("endReason");
            Debug.Log($"Dialogue ended: {endReason}");

            // Clear world space UI
            ClearWorldSpaceText();
            ClearWorldSpaceChoices();

            // Hide dialogue panel explicitly before ending
            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(false);
            }
            EndDialogue();
        }

        /// <summary>
        /// Display choices in the UI.
        /// </summary>
        private void DisplayChoicesUI(ChoiceNode node, List<ChoiceNode.ChoiceOption> choices)
        {
            // Clear existing buttons
            foreach (Transform child in choicePanel.transform)
            {
                Destroy(child.gameObject);
            }

            choicePanel.SetActive(true);

            for (int i = 0; i < choices.Count; i++)
            {
                GameObject buttonObj = Instantiate(choiceButtonPrefab, choicePanel.transform);
                Button button = buttonObj.GetComponent<Button>();
                TextMeshProUGUI buttonText = buttonObj.GetComponentInChildren<TextMeshProUGUI>();

                if (buttonText != null)
                {
                    buttonText.text = choices[i].choiceText;
                }

                if (button != null)
                {
                    int choiceIndex = i;
                    button.onClick.AddListener(() => SelectChoice(node, choiceIndex));
                }
            }

            isWaitingForInput = true;
        }

        /// <summary>
        /// Display choices in world space to the right of the speaker.
        /// </summary>
        private void DisplayWorldSpaceChoices(ChoiceNode node, List<ChoiceNode.ChoiceOption> choices, string speakerName, Transform speakerTransform)
        {
            if (speakerTransform == null)
            {
                Debug.LogWarning($"World space display enabled but no transform is bound for speaker '{speakerName}'. Falling back to screen space.", this);
                if (choicePanel != null && choiceButtonPrefab != null)
                {
                    DisplayChoicesUI(node, choices);
                }
                else
                {
                    SelectChoice(node, 0);
                }
                return;
            }

            if (worldSpaceChoiceButtonPrefab == null)
            {
                Debug.LogWarning("World space choice button prefab not assigned. Falling back to screen space.", this);
                if (choicePanel != null && choiceButtonPrefab != null)
                {
                    DisplayChoicesUI(node, choices);
                }
                else
                {
                    SelectChoice(node, 0);
                }
                return;
            }

            Vector3 startPosition = speakerTransform.position + Vector3.right * 2f + Vector3.up * 1f;
            float verticalSpacing = 0.5f;

            GameObject panel;
            if (worldSpaceChoicePanelPrefab != null)
            {
                panel = Instantiate(worldSpaceChoicePanelPrefab, startPosition, Quaternion.identity);
            }
            else
            {
                panel = new GameObject("WorldSpaceChoicePanel", typeof(RectTransform));
                panel.transform.position = startPosition;
            }
            panel.transform.SetParent(speakerTransform);
            currentWorldSpaceChoicePanel = panel;
            AssignWorldCamera(panel);

            for (int i = 0; i < choices.Count; i++)
            {
                GameObject buttonObj = Instantiate(worldSpaceChoiceButtonPrefab, panel.transform);
                buttonObj.transform.localPosition = new Vector3(0f, -i * verticalSpacing, 0f);
                AssignWorldCamera(buttonObj);

                Button button = buttonObj.GetComponent<Button>();
                TextMeshProUGUI buttonText = buttonObj.GetComponentInChildren<TextMeshProUGUI>();

                if (buttonText != null)
                {
                    buttonText.text = choices[i].choiceText;
                }

                if (button != null)
                {
                    int choiceIndex = i;
                    button.onClick.AddListener(() => SelectChoice(node, choiceIndex));
                }

                currentWorldSpaceChoices.Add(buttonObj);
            }

            isWaitingForInput = true;
        }

        /// <summary>
        /// Assign the main camera to a world space canvas so its GraphicRaycaster can receive input.
        /// </summary>
        private static void AssignWorldCamera(GameObject obj)
        {
            Canvas canvas = obj.GetComponent<Canvas>();
            if (canvas != null && canvas.worldCamera == null)
            {
                canvas.worldCamera = Camera.main;
            }
        }

        /// <summary>
        /// Clear current world space choice buttons.
        /// </summary>
        private void ClearWorldSpaceChoices()
        {
            if (currentWorldSpaceChoicePanel != null)
            {
                Destroy(currentWorldSpaceChoicePanel);
                currentWorldSpaceChoicePanel = null;
            }
            foreach (GameObject choiceObj in currentWorldSpaceChoices)
            {
                if (choiceObj != null)
                {
                    Destroy(choiceObj);
                }
            }
            currentWorldSpaceChoices.Clear();
        }

        /// <summary>
        /// Handle player choice selection.
        /// </summary>
        public void SelectChoice(ChoiceNode node, int choiceIndex)
        {
            if (choicePanel != null)
            {
                choicePanel.SetActive(false);
            }

            ClearWorldSpaceChoices();

            isWaitingForInput = false;

            string nextNodeGuid = node.GetNodeForChoice(choiceIndex);
            if (!string.IsNullOrEmpty(nextNodeGuid))
            {
                DialogueGraph activeGraph = GetActiveGraph();
                if (activeGraph != null)
                {
                    DialogueNode nextNode = activeGraph.GetNodeByGuid(nextNodeGuid);
                    ExecuteNode(nextNode);
                }
                else
                {
                    EndDialogue();
                }
            }
            else
            {
                EndDialogue();
            }
        }

        /// <summary>
        /// Handle condition node execution.
        /// </summary>
        private void HandleConditionNode(ConditionNode node)
        {
            List<string> nextNodes = node.GetNextNodes(context);
            if (nextNodes.Count > 0)
            {
                DialogueGraph activeGraph = GetActiveGraph();
                if (activeGraph != null)
                {
                    DialogueNode nextNode = activeGraph.GetNodeByGuid(nextNodes[0]);
                    ExecuteNode(nextNode);
                }
                else
                {
                    EndDialogue();
                }
            }
            else
            {
                EndDialogue();
            }
        }

        /// <summary>
        /// Handle set variable node execution.
        /// </summary>
        private void HandleSetVariableNode(SetVariableNode node)
        {
            MoveToNextNode();
        }

        /// <summary>
        /// Handle wait node execution.
        /// </summary>
        private void HandleWaitNode(WaitNode node)
        {
            WaitNode.WaitType waitType = context.GetTemporaryData<WaitNode.WaitType>("waitType");

            switch (waitType)
            {
                case WaitNode.WaitType.Time:
                    float duration = context.GetTemporaryData<float>("waitDuration");
                    StartCoroutine(WaitForTimeThenProceed(duration));
                    break;

                case WaitNode.WaitType.Input:
                    StartCoroutine(WaitForInputThenProceed());
                    break;

                case WaitNode.WaitType.Button:
                    // Skip all mode doesn't skip button waits - these are important interactions
                    string inputName = context.GetTemporaryData<string>("buttonInputName");
                    ButtonBinding buttonBinding = buttonBindings.Find(binding => binding.inputName == inputName);
                    if (buttonBinding != null && buttonBinding.button != null)
                    {
                        StartCoroutine(WaitForButtonThenProceed(buttonBinding.button));
                    }
                    else
                    {
                        Debug.LogWarning($"Wait node '{node.NodeName}' has no Button assigned for graph input '{inputName}'.", this);
                        EndDialogue();
                    }
                    break;
            }
        }

        /// <summary>
        /// Handle event node execution.
        /// </summary>
        private void HandleEventNode(EventNode node)
        {
            FunctionBinding binding = functionBindings.Find(item => item.functionName == node.eventName);
            if (binding == null || binding.function == null)
            {
                Debug.LogWarning($"Event node '{node.NodeName}' references an unbound graph function '{node.eventName}'.", this);
            }
            else
            {
                binding.function.Invoke();
            }

            MoveToNextNode();
        }

        /// <summary>
        /// Move to the next node in the sequence.
        /// </summary>
        private void MoveToNextNode()
        {
            if (currentNode == null)
            {
                EndDialogue();
                return;
            }

            List<string> nextNodeGuids = currentNode.GetNextNodes(context);
            if (nextNodeGuids.Count > 0)
            {
                DialogueGraph activeGraph = GetActiveGraph();
                if (activeGraph != null)
                {
                    DialogueNode nextNode = activeGraph.GetNodeByGuid(nextNodeGuids[0]);
                    ExecuteNode(nextNode);
                }
                else
                {
                    EndDialogue();
                }
            }
            else
            {
                EndDialogue();
            }
        }

        /// <summary>
        /// Wait for typewriter effect to complete.
        /// Clicking/tapping skips the typewriter and shows full text immediately.
        /// Skip all mode skips both typewriter and waiting for input.
        /// </summary>
        private IEnumerator WaitForTypewriterThenProceed(TypewriterEffect typewriter, bool clickToProceed, float autoAdvanceDelay)
        {
            // Wait for typewriter to complete, but allow click/tap to skip
            while (typewriter.IsTyping)
            {
                // Skip all active or click/touch skips the typewriter effect
                if (skipAllActive || Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began))
                {
                    typewriter.SkipTyping();
                }
                yield return null;
            }

            activeTypewriter = null;
            OnTextDisplay?.Invoke(context.GetTemporaryData<string>("speakerName"), dialogueText.text, context.GetTemporaryData<Sprite>("speakerSprite"));

            if (clickToProceed)
            {
                isWaitingForInput = true;
                while (isWaitingForInput)
                {
                    // Skip all active bypasses waiting for input
                    if (skipAllActive || Input.GetMouseButtonDown(0))
                    {
                        isWaitingForInput = false;
                    }
                    yield return null;
                }
            }
            else if (autoAdvanceDelay > 0f)
            {
                // Skip all active bypasses auto-advance delay
                if (!skipAllActive)
                {
                    yield return new WaitForSeconds(autoAdvanceDelay);
                }
            }

            MoveToNextNode();
        }

        /// <summary>
        /// Wait for time then proceed.
        /// </summary>
        private IEnumerator WaitForTimeThenProceed(float duration)
        {
            // Skip all active bypasses the delay
            if (!skipAllActive)
            {
                yield return new WaitForSeconds(duration);
            }
            MoveToNextNode();
        }

        /// <summary>
        /// Wait for input then proceed.
        /// </summary>
        private IEnumerator WaitForInputThenProceed()
        {
            isWaitingForInput = true;
            while (isWaitingForInput)
            {
                // Skip all active or click bypasses waiting for input
                if (skipAllActive || Input.GetMouseButtonDown(0))
                {
                    isWaitingForInput = false;
                }
                yield return null;
            }
            MoveToNextNode();
        }

        /// <summary>
        /// Wait for button click then proceed.
        /// </summary>
        private IEnumerator WaitForButtonThenProceed(Button button)
        {
            isWaitingForInput = true;
            UnityAction onButtonClicked = () => isWaitingForInput = false;
            button.onClick.AddListener(onButtonClicked);

            while (isWaitingForInput && isRunning)
            {
                yield return null;
            }

            button.onClick.RemoveListener(onButtonClicked);
            if (isRunning)
            {
                MoveToNextNode();
            }
        }

        /// <summary>
        /// End the dialogue.
        /// </summary>
        private void EndDialogue()
        {
            if (isRunning)
                activeDialogueCount--;
            isRunning = false;
            isWaitingForInput = false;
            currentNode = null;
            skipAllActive = false;

            // Switch camera back to index 0 when dialogue ends (if enabled and not suppressed)
            if (autoswapCamToSpeaker && resetCameraOnDialogueEnd && !suppressCameraReset)
            {
                CinemachineCameraManager cameraManager = CinemachineCameraManager.Instance;
                if (cameraManager != null)
                {
                    cameraManager.SwitchToCamera(0);
                }
            }

            // Reset suppress flag
            suppressCameraReset = false;

            OnDialogueEnd?.Invoke();
        }

        /// <summary>
        /// Call this before ending dialogue if a minigame or other system will handle camera switching.
        /// Prevents the dialogue system from resetting the camera to index 0.
        /// </summary>
        public void SuppressCameraReset()
        {
            suppressCameraReset = true;
        }

        /// <summary>
        /// Skip current dialogue step.
        /// Only proceeds to next node if waiting for input (after typewriter completes).
        /// Use this from UI buttons or keyboard to advance the dialogue.
        /// Typewriter effect is skipped by clicking/tapping the screen, not by this method.
        /// </summary>
        public void SkipCurrentStep()
        {
            // Only skip waiting for input (advance to next node)
            if (isWaitingForInput)
            {
                isWaitingForInput = false;
            }
        }

        /// <summary>
        /// Skip all dialogue until a choice node is reached.
        /// This is a one-time action that auto-advances through text nodes and stops at choices.
        /// </summary>
        public void SkipAllDialogue()
        {
            if (!isRunning)
                return;

            skipAllActive = true;

            // Immediately skip current typewriter if typing
            if (activeTypewriter != null && activeTypewriter.IsTyping)
            {
                activeTypewriter.SkipTyping();
            }

            // Immediately skip waiting for input if waiting
            if (isWaitingForInput)
            {
                isWaitingForInput = false;
            }
        }

        /// <summary>
        /// Get a variable value from the dialogue context.
        /// </summary>
        public T GetVariable<T>(string key, T defaultValue = default(T))
        {
            if (context != null)
            {
                return context.GetVariable<T>(key, defaultValue);
            }
            return defaultValue;
        }

        /// <summary>
        /// Set a variable value in the dialogue context.
        /// </summary>
        public void SetVariable(string key, object value)
        {
            if (context != null)
            {
                context.SetVariable(key, value);
            }
        }
    }
}