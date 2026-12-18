using UnityEngine;
using UnityEditor;
using LevelDirectorSystem;

namespace LevelDirectorSystem.CustomEditors
{
    /// <summary>
    /// Custom editor for SceneSequencer to provide runtime debugging and quick actions.
    /// </summary>
    [CustomEditor(typeof(SceneSequencer))]
    public class SceneSequencerEditor : Editor
    {
        private SerializedProperty configProp;
        private SerializedProperty dialogueGraphRunnerProp;
        private SerializedProperty playerProp;
        private SerializedProperty movementControllerProp;
        private SerializedProperty seatManagerBridgeProp;
        private SerializedProperty sceneDataListProp;
        private SerializedProperty activeSceneIndexProp;
        private SerializedProperty playFirstSceneOnStartProp;

        private bool showConfiguration = true;
        private bool showReferences = true;
        private bool showComponents = true;
        private bool showSceneData = true;
        private bool showRuntimeInfo = true;

        private GUIStyle headerStyle;
        private GUIStyle infoStyle;

        private void OnEnable()
        {
            configProp = serializedObject.FindProperty("config");
            dialogueGraphRunnerProp = serializedObject.FindProperty("dialogueGraphRunner");
            playerProp = serializedObject.FindProperty("player");
            movementControllerProp = serializedObject.FindProperty("movementController");
            seatManagerBridgeProp = serializedObject.FindProperty("seatManagerBridge");
            sceneDataListProp = serializedObject.FindProperty("sceneDataList");
            activeSceneIndexProp = serializedObject.FindProperty("activeSceneIndex");
            playFirstSceneOnStartProp = serializedObject.FindProperty("playFirstSceneOnStart");

            headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };

            infoStyle = new GUIStyle(EditorStyles.helpBox)
            {
                fontSize = 11
            };
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            SceneSequencer sequencer = (SceneSequencer)target;

            // Header
            DrawHeader();

            EditorGUILayout.Space();

            // Configuration
            showConfiguration = EditorGUILayout.Foldout(showConfiguration, "Configuration", true);
            if (showConfiguration)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(configProp, new GUIContent("Level Director Config", "Configuration for movement, seating, and debug settings"));
                if (configProp.objectReferenceValue == null)
                {
                    EditorGUILayout.HelpBox("No config assigned. Will attempt to load from Resources folder.", MessageType.Info);
                }
                EditorGUI.indentLevel--;
                EditorGUILayout.Space();
            }

            // References
            showReferences = EditorGUILayout.Foldout(showReferences, "References", true);
            if (showReferences)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(dialogueGraphRunnerProp, new GUIContent("Dialogue Graph Runner", "Reference to dialogue system"));
                EditorGUILayout.PropertyField(playerProp, new GUIContent("Player", "Reference to player GameObject"));
                EditorGUI.indentLevel--;
                EditorGUILayout.Space();
            }

            // Components
            showComponents = EditorGUILayout.Foldout(showComponents, "Components", true);
            if (showComponents)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(movementControllerProp, new GUIContent("NPC Movement Controller", "Handles NPC movement logic"));
                EditorGUILayout.PropertyField(seatManagerBridgeProp, new GUIContent("Seat Manager Bridge", "Handles seat assignment logic"));

                // Auto-add components if missing
                if (movementControllerProp.objectReferenceValue == null)
                {
                    EditorGUILayout.HelpBox("NPCMovementController not assigned. Click below to add automatically.", MessageType.Warning);
                    if (GUILayout.Button("Add NPCMovementController"))
                    {
                        AddMovementController(sequencer);
                    }
                }

                if (seatManagerBridgeProp.objectReferenceValue == null)
                {
                    EditorGUILayout.HelpBox("SeatManagerBridge not assigned. Click below to add automatically.", MessageType.Warning);
                    if (GUILayout.Button("Add SeatManagerBridge"))
                    {
                        AddSeatManagerBridge(sequencer);
                    }
                }
                EditorGUI.indentLevel--;
                EditorGUILayout.Space();
            }

            // Scene Data
            showSceneData = EditorGUILayout.Foldout(showSceneData, "Scene Data", true);
            if (showSceneData)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(sceneDataListProp, new GUIContent("Scene Data List", "List of SceneDataSO assets to execute"), true);
                EditorGUILayout.PropertyField(activeSceneIndexProp, new GUIContent("Active Scene Index", "Current scene index (0-based)"));
                EditorGUILayout.PropertyField(playFirstSceneOnStartProp, new GUIContent("Play First Scene On Start", "Automatically execute first scene when GameObject starts"));

                // Scene list summary
                if (sceneDataListProp.arraySize > 0)
                {
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField("Scene List Summary:", EditorStyles.boldLabel);
                    for (int i = 0; i < sceneDataListProp.arraySize; i++)
                    {
                        SerializedProperty sceneProp = sceneDataListProp.GetArrayElementAtIndex(i);
                        string sceneName = sceneProp.objectReferenceValue != null ?
                            (sceneProp.objectReferenceValue as SceneDataSO).sceneName : "NULL";
                        string activeMarker = i == activeSceneIndexProp.intValue ? " [ACTIVE]" : "";
                        EditorGUILayout.LabelField($"  [{i}] {sceneName}{activeMarker}", EditorStyles.miniLabel);
                    }
                }
                else
                {
                    EditorGUILayout.HelpBox("No scenes configured. Add SceneDataSO assets to the list.", MessageType.Warning);
                }

                EditorGUI.indentLevel--;
                EditorGUILayout.Space();
            }

            // Runtime Info (only in Play Mode)
            if (Application.isPlaying)
            {
                showRuntimeInfo = EditorGUILayout.Foldout(showRuntimeInfo, "Runtime Info", true);
                if (showRuntimeInfo)
                {
                    DrawRuntimeInfo(sequencer);
                }
                EditorGUILayout.Space();
            }

            // Quick Actions
            DrawQuickActions(sequencer);

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawHeader()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField("Scene Sequencer", headerStyle);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            // Draw divider
            Rect rect = EditorGUILayout.GetControlRect(false, 1);
            rect.height = 1;
            EditorGUI.DrawRect(rect, Color.gray);
        }

        private void DrawRuntimeInfo(SceneSequencer sequencer)
        {
            EditorGUILayout.LabelField("Runtime Status", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            EditorGUILayout.LabelField($"Is Scene Executing: {sequencer.IsSceneExecuting}");
            EditorGUILayout.LabelField($"Active Scene Index: {sequencer.ActiveSceneIndex}");
            EditorGUILayout.LabelField($"Total Scenes: {sequencer.SceneCount}");

            if (sequencer.ActiveSceneIndex >= 0 && sequencer.ActiveSceneIndex < sequencer.SceneCount)
            {
                SceneDataSO activeScene = sequencer.GetSceneData(sequencer.ActiveSceneIndex);
                if (activeScene != null)
                {
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField($"Active Scene: {activeScene.sceneName}");
                }
            }

            EditorGUILayout.Space();

            // Execution controls
            EditorGUILayout.LabelField("Execution Controls", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();

            GUI.enabled = !sequencer.IsSceneExecuting;
            if (GUILayout.Button("Execute Active Scene"))
            {
                sequencer.ExecuteActiveScene();
            }
            GUI.enabled = true;

            if (GUILayout.Button("Execute Next"))
            {
                sequencer.ExecuteNextScene();
            }

            if (GUILayout.Button("Execute Previous"))
            {
                sequencer.ExecutePreviousScene();
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Execute First"))
            {
                sequencer.ExecuteFirstScene();
            }

            if (GUILayout.Button("Reset to First"))
            {
                sequencer.ExecuteFirstScene();
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawQuickActions(SceneSequencer sequencer)
        {
            EditorGUILayout.Space();
            Rect rect = EditorGUILayout.GetControlRect(false, 1);
            rect.height = 1;
            EditorGUI.DrawRect(rect, Color.gray);
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Quick Actions", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            // Validation
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Validate Scene Data", GUILayout.Height(30)))
            {
                sequencer.SendMessage("ValidateSceneData");
            }
            if (GUILayout.Button("Log Scene List", GUILayout.Height(30)))
            {
                sequencer.SendMessage("LogSceneList");
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();

            // Documentation
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Open Documentation", GUILayout.Height(25)))
            {
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<TextAsset>(
                    "Assets/Scripts/V2LevelDirectorSystem/README.md");
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();

            // Component setup
            if (GUILayout.Button("Auto-Setup Components", GUILayout.Height(25)))
            {
                AutoSetupComponents(sequencer);
            }
        }

        private void AddMovementController(SceneSequencer sequencer)
        {
            NPCMovementController controller = sequencer.GetComponent<NPCMovementController>();
            if (controller == null)
            {
                controller = sequencer.gameObject.AddComponent<NPCMovementController>();
            }
            movementControllerProp.objectReferenceValue = controller;
            serializedObject.ApplyModifiedProperties();
        }

        private void AddSeatManagerBridge(SceneSequencer sequencer)
        {
            SeatManagerBridge bridge = sequencer.GetComponent<SeatManagerBridge>();
            if (bridge == null)
            {
                bridge = sequencer.gameObject.AddComponent<SeatManagerBridge>();
            }
            seatManagerBridgeProp.objectReferenceValue = bridge;
            serializedObject.ApplyModifiedProperties();
        }

        private void AutoSetupComponents(SceneSequencer sequencer)
        {
            Undo.RecordObject(sequencer, "Auto-Setup Components");

            // Add missing components
            if (movementControllerProp.objectReferenceValue == null)
            {
                AddMovementController(sequencer);
            }

            if (seatManagerBridgeProp.objectReferenceValue == null)
            {
                AddSeatManagerBridge(sequencer);
            }

            // Try to load config if not assigned
            if (configProp.objectReferenceValue == null)
            {
                LevelDirectorConfig config = Resources.Load<LevelDirectorConfig>("LevelDirectorConfig");
                if (config != null)
                {
                    configProp.objectReferenceValue = config;
                }
            }

            serializedObject.ApplyModifiedProperties();
            Debug.Log("[SceneSequencer] Auto-setup complete!");
        }
    }
}
