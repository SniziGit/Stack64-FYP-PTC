using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace LevelDirectors
{
    [CustomEditor(typeof(LevelDirector))]
    public class LevelDirectorEditor : Editor
    {
        private SerializedProperty sceneDataListProp;
        private SerializedProperty activeSceneIndexProp;
        private SerializedProperty playFirstSceneOnStartProp;
        private SerializedProperty dialogueGraphRunnerProp;
        private SerializedProperty playerProp;
        private SerializedProperty uncleNPCProp;

        private bool showScenes = true;
        private Dictionary<int, bool> sceneFoldouts = new Dictionary<int, bool>();
        private Dictionary<int, Dictionary<int, bool>> seatAssignmentFoldouts = new Dictionary<int, Dictionary<int, bool>>();
        private Dictionary<int, Dictionary<int, bool>> movementAssignmentFoldouts = new Dictionary<int, Dictionary<int, bool>>();
        private Dictionary<int, Dictionary<int, bool>> seatCheckFoldouts = new Dictionary<int, Dictionary<int, bool>>();
        private Dictionary<int, Dictionary<int, bool>> sceneEventFoldouts = new Dictionary<int, Dictionary<int, bool>>();

        private void OnEnable()
        {
            sceneDataListProp = serializedObject.FindProperty("sceneDataList");
            activeSceneIndexProp = serializedObject.FindProperty("activeSceneIndex");
            playFirstSceneOnStartProp = serializedObject.FindProperty("playFirstSceneOnStart");
            dialogueGraphRunnerProp = serializedObject.FindProperty("dialogueGraphRunner");
            playerProp = serializedObject.FindProperty("Player");
            uncleNPCProp = serializedObject.FindProperty("uncleNPC");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            LevelDirector director = (LevelDirector)target;

            // Header
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Level Director", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Data-driven scene sequencing system. Configure scenes entirely through the inspector - no coding required!", MessageType.Info);
            EditorGUILayout.Space();

            // Global References
            EditorGUILayout.LabelField("Global References", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(dialogueGraphRunnerProp, new GUIContent("Dialogue Graph Runner", "Reference to dialogue system"));
            EditorGUILayout.PropertyField(playerProp, new GUIContent("Player", "Player GameObject reference"));
            EditorGUILayout.PropertyField(uncleNPCProp, new GUIContent("Uncle NPC", "NPC that follows player from start"));
            EditorGUILayout.Space();

            // Settings
            EditorGUILayout.LabelField("Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(playFirstSceneOnStartProp, new GUIContent("Play First Scene On Start", "Automatically execute first scene when game starts"));
            EditorGUILayout.Space();

            // Runtime Info
            EditorGUILayout.LabelField("Runtime Info", EditorStyles.boldLabel);
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.IntField("Active Scene Index", activeSceneIndexProp.intValue);
            EditorGUILayout.IntField("Total Scenes", sceneDataListProp.arraySize);
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.Space();

            // Scene Data
            showScenes = EditorGUILayout.Foldout(showScenes, "Scene Data", true);
            if (showScenes)
            {
                EditorGUI.indentLevel++;

                // Add/Remove buttons
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Add Scene", GUILayout.Width(120)))
                {
                    sceneDataListProp.arraySize++;
                    int newIndex = sceneDataListProp.arraySize - 1;
                    sceneFoldouts[newIndex] = true;
                    seatAssignmentFoldouts[newIndex] = new Dictionary<int, bool>();
                    movementAssignmentFoldouts[newIndex] = new Dictionary<int, bool>();
                    sceneEventFoldouts[newIndex] = new Dictionary<int, bool>();
                    seatCheckFoldouts[newIndex] = new Dictionary<int, bool>();
                }
                if (GUILayout.Button("Clear All", GUILayout.Width(100)))
                {
                    if (EditorUtility.DisplayDialog("Clear All Scenes", "Are you sure you want to delete all scenes?", "Yes", "No"))
                    {
                        sceneDataListProp.arraySize = 0;
                        sceneFoldouts.Clear();
                        seatAssignmentFoldouts.Clear();
                        movementAssignmentFoldouts.Clear();
                        sceneEventFoldouts.Clear();
                        seatCheckFoldouts.Clear();
                    }
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space();

                // Draw scenes
                for (int i = 0; i < sceneDataListProp.arraySize; i++)
                {
                    SerializedProperty sceneProp = sceneDataListProp.GetArrayElementAtIndex(i);

                    // Initialize foldouts if needed
                    if (!sceneFoldouts.ContainsKey(i))
                        sceneFoldouts[i] = true;
                    if (!seatAssignmentFoldouts.ContainsKey(i))
                        seatAssignmentFoldouts[i] = new Dictionary<int, bool>();
                    if (!movementAssignmentFoldouts.ContainsKey(i))
                        movementAssignmentFoldouts[i] = new Dictionary<int, bool>();
                    if (!sceneEventFoldouts.ContainsKey(i))
                        sceneEventFoldouts[i] = new Dictionary<int, bool>();
                    if (!seatCheckFoldouts.ContainsKey(i))
                        seatCheckFoldouts[i] = new Dictionary<int, bool>();

                    EditorGUILayout.Space();
                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                    // Scene header
                    EditorGUILayout.BeginHorizontal();
                    sceneFoldouts[i] = EditorGUILayout.Foldout(sceneFoldouts[i], $"Scene {i}: {GetSceneName(sceneProp)}", true);
                    if (GUILayout.Button("▲", GUILayout.Width(25)) && i > 0)
                    {
                        sceneDataListProp.MoveArrayElement(i, i - 1);
                        UpdateAllFoldoutIndices(i, i - 1);
                        i--;
                    }
                    if (GUILayout.Button("▼", GUILayout.Width(25)) && i < sceneDataListProp.arraySize - 1)
                    {
                        sceneDataListProp.MoveArrayElement(i, i + 1);
                        UpdateAllFoldoutIndices(i, i + 1);
                        i++;
                    }
                    if (GUILayout.Button("×", GUILayout.Width(25)))
                    {
                        sceneDataListProp.DeleteArrayElementAtIndex(i);
                        sceneFoldouts.Remove(i);
                        seatAssignmentFoldouts.Remove(i);
                        movementAssignmentFoldouts.Remove(i);
                        sceneEventFoldouts.Remove(i);
                        seatCheckFoldouts.Remove(i);
                        UpdateAllFoldoutIndicesAfterDelete(i);
                        EditorGUILayout.EndVertical();
                        break;
                    }
                    EditorGUILayout.EndHorizontal();

                    if (sceneFoldouts[i])
                    {
                        EditorGUI.indentLevel++;

                        // Scene properties
                        SerializedProperty sceneNameProp = sceneProp.FindPropertyRelative("sceneName");
                        SerializedProperty characterReferencesProp = sceneProp.FindPropertyRelative("characterReferences");
                        SerializedProperty forceParallelMovementsProp = sceneProp.FindPropertyRelative("forceParallelMovements");
                        SerializedProperty autoExecuteNextSceneProp = sceneProp.FindPropertyRelative("autoExecuteNextScene");
                        SerializedProperty autoExecuteDelayProp = sceneProp.FindPropertyRelative("autoExecuteDelay");

                        EditorGUILayout.PropertyField(sceneNameProp, new GUIContent("Scene Name", "Identifier for this scene"));
                        EditorGUILayout.PropertyField(characterReferencesProp, new GUIContent("Character References", "Array of character GameObjects involved in this scene"), true);
                        EditorGUILayout.PropertyField(forceParallelMovementsProp, new GUIContent("Force Parallel Movements", "Force all movements to execute in parallel"));
                        EditorGUILayout.PropertyField(autoExecuteNextSceneProp, new GUIContent("Auto Execute Next Scene", "Automatically execute next scene after this one"));
                        if (autoExecuteNextSceneProp.boolValue)
                        {
                            EditorGUILayout.PropertyField(autoExecuteDelayProp, new GUIContent("Auto Execute Delay", "Delay before auto-executing next scene (seconds)"));
                        }

                        EditorGUILayout.Space();

                        // Seat Assignments
                        EditorGUILayout.LabelField("Seat Assignments", EditorStyles.boldLabel);
                        DrawSeatAssignments(sceneProp.FindPropertyRelative("seatAssignments"), i);

                        EditorGUILayout.Space();

                        // Movement Assignments
                        EditorGUILayout.LabelField("Movement Assignments", EditorStyles.boldLabel);
                        DrawMovementAssignments(sceneProp.FindPropertyRelative("movementAssignments"), i);

                        EditorGUILayout.Space();

                        // Scene Events
                        EditorGUILayout.LabelField("Scene Events", EditorStyles.boldLabel);
                        DrawSceneEvents(sceneProp.FindPropertyRelative("sceneEvents"), i);

                        EditorGUILayout.Space();

                        // Seat Checks
                        EditorGUILayout.LabelField("Seat Checks", EditorStyles.boldLabel);
                        DrawSeatChecks(sceneProp.FindPropertyRelative("seatChecks"), i);

                        EditorGUI.indentLevel--;
                    }

                    EditorGUILayout.EndVertical();
                }

                EditorGUI.indentLevel--;
            }

            EditorGUILayout.Space();

            // Quick Execute Buttons (Editor-only)
            EditorGUILayout.LabelField("Editor Tools", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Execute Active Scene"))
            {
                if (Application.isPlaying)
                {
                    director.ExecuteActiveScene();
                }
                else
                {
                    EditorUtility.DisplayDialog("Not in Play Mode", "You must be in play mode to execute scenes.", "OK");
                }
            }
            if (GUILayout.Button("Execute First Scene"))
            {
                if (Application.isPlaying)
                {
                    director.ExecuteFirstScene();
                }
                else
                {
                    EditorUtility.DisplayDialog("Not in Play Mode", "You must be in play mode to execute scenes.", "OK");
                }
            }
            if (GUILayout.Button("Execute Next Scene"))
            {
                if (Application.isPlaying)
                {
                    director.ExecuteNextScene();
                }
                else
                {
                    EditorUtility.DisplayDialog("Not in Play Mode", "You must be in play mode to execute scenes.", "OK");
                }
            }
            EditorGUILayout.EndHorizontal();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawSeatAssignments(SerializedProperty assignmentsProp, int sceneIndex)
        {
            if (assignmentsProp == null) return;

            // Add/Remove buttons
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Add Assignment", GUILayout.Width(120)))
            {
                assignmentsProp.arraySize++;
                int newIndex = assignmentsProp.arraySize - 1;
                seatAssignmentFoldouts[sceneIndex][newIndex] = true;
            }
            if (GUILayout.Button("Clear", GUILayout.Width(100)))
            {
                assignmentsProp.arraySize = 0;
                seatAssignmentFoldouts[sceneIndex].Clear();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();

            for (int i = 0; i < assignmentsProp.arraySize; i++)
            {
                SerializedProperty assignmentProp = assignmentsProp.GetArrayElementAtIndex(i);

                if (!seatAssignmentFoldouts[sceneIndex].ContainsKey(i))
                    seatAssignmentFoldouts[sceneIndex][i] = true;

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                // Assignment header
                EditorGUILayout.BeginHorizontal();
                seatAssignmentFoldouts[sceneIndex][i] = EditorGUILayout.Foldout(seatAssignmentFoldouts[sceneIndex][i], $"Assignment {i}", true);
                if (GUILayout.Button("▲", GUILayout.Width(25)) && i > 0)
                {
                    assignmentsProp.MoveArrayElement(i, i - 1);
                    UpdateArrayFoldoutIndices(seatAssignmentFoldouts[sceneIndex], i, i - 1);
                    i--;
                }
                if (GUILayout.Button("▼", GUILayout.Width(25)) && i < assignmentsProp.arraySize - 1)
                {
                    assignmentsProp.MoveArrayElement(i, i + 1);
                    UpdateArrayFoldoutIndices(seatAssignmentFoldouts[sceneIndex], i, i + 1);
                    i++;
                }
                if (GUILayout.Button("×", GUILayout.Width(25)))
                {
                    assignmentsProp.DeleteArrayElementAtIndex(i);
                    seatAssignmentFoldouts[sceneIndex].Remove(i);
                    UpdateArrayFoldoutIndicesAfterDelete(seatAssignmentFoldouts[sceneIndex], i);
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();

                if (seatAssignmentFoldouts[sceneIndex][i])
                {
                    EditorGUI.indentLevel++;
                    SerializedProperty npcCharacterProp = assignmentProp.FindPropertyRelative("npcCharacter");
                    SerializedProperty seatObjectProp = assignmentProp.FindPropertyRelative("seatObject");
                    SerializedProperty seatOffsetProp = assignmentProp.FindPropertyRelative("seatOffset");
                    SerializedProperty activateOnSceneStartProp = assignmentProp.FindPropertyRelative("activateOnSceneStart");
                    SerializedProperty exitAfterInteractionProp = assignmentProp.FindPropertyRelative("exitAfterInteraction");

                    EditorGUILayout.PropertyField(npcCharacterProp, new GUIContent("NPC Character", "NPC GameObject to assign to this seat"));
                    EditorGUILayout.PropertyField(seatObjectProp, new GUIContent("Seat Object", "The seat GameObject to move to"));
                    EditorGUILayout.PropertyField(seatOffsetProp, new GUIContent("Seat Offset", "Offset from seat transform position"));
                    EditorGUILayout.PropertyField(activateOnSceneStartProp, new GUIContent("Activate On Scene Start", "Should this NPC be activated when this scene starts?"));
                    EditorGUILayout.PropertyField(exitAfterInteractionProp, new GUIContent("Exit After Interaction", "Should this NPC get off the seat after the interaction?"));
                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawMovementAssignments(SerializedProperty assignmentsProp, int sceneIndex)
        {
            if (assignmentsProp == null) return;

            // Add/Remove buttons
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Add Assignment", GUILayout.Width(120)))
            {
                assignmentsProp.arraySize++;
                int newIndex = assignmentsProp.arraySize - 1;
                movementAssignmentFoldouts[sceneIndex][newIndex] = true;
            }
            if (GUILayout.Button("Clear", GUILayout.Width(100)))
            {
                assignmentsProp.arraySize = 0;
                movementAssignmentFoldouts[sceneIndex].Clear();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();

            for (int i = 0; i < assignmentsProp.arraySize; i++)
            {
                SerializedProperty assignmentProp = assignmentsProp.GetArrayElementAtIndex(i);

                if (!movementAssignmentFoldouts[sceneIndex].ContainsKey(i))
                    movementAssignmentFoldouts[sceneIndex][i] = true;

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                // Assignment header
                EditorGUILayout.BeginHorizontal();
                movementAssignmentFoldouts[sceneIndex][i] = EditorGUILayout.Foldout(movementAssignmentFoldouts[sceneIndex][i], $"Assignment {i}", true);
                if (GUILayout.Button("▲", GUILayout.Width(25)) && i > 0)
                {
                    assignmentsProp.MoveArrayElement(i, i - 1);
                    UpdateArrayFoldoutIndices(movementAssignmentFoldouts[sceneIndex], i, i - 1);
                    i--;
                }
                if (GUILayout.Button("▼", GUILayout.Width(25)) && i < assignmentsProp.arraySize - 1)
                {
                    assignmentsProp.MoveArrayElement(i, i + 1);
                    UpdateArrayFoldoutIndices(movementAssignmentFoldouts[sceneIndex], i, i + 1);
                    i++;
                }
                if (GUILayout.Button("×", GUILayout.Width(25)))
                {
                    assignmentsProp.DeleteArrayElementAtIndex(i);
                    movementAssignmentFoldouts[sceneIndex].Remove(i);
                    UpdateArrayFoldoutIndicesAfterDelete(movementAssignmentFoldouts[sceneIndex], i);
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();

                if (movementAssignmentFoldouts[sceneIndex][i])
                {
                    EditorGUI.indentLevel++;
                    SerializedProperty npcCharacterProp = assignmentProp.FindPropertyRelative("npcCharacter");
                    SerializedProperty targetTransformProp = assignmentProp.FindPropertyRelative("targetTransform");
                    SerializedProperty targetRotationProp = assignmentProp.FindPropertyRelative("targetRotation");
                    SerializedProperty activateOnSceneStartProp = assignmentProp.FindPropertyRelative("activateOnSceneStart");
                    SerializedProperty useNavMeshProp = assignmentProp.FindPropertyRelative("useNavMesh");
                    SerializedProperty overrideYProp = assignmentProp.FindPropertyRelative("overrideY");
                    SerializedProperty arrivalDistanceProp = assignmentProp.FindPropertyRelative("arrivalDistance");
                    SerializedProperty waitForPreviousMovementProp = assignmentProp.FindPropertyRelative("waitForPreviousMovement");
                    SerializedProperty snapToPositionProp = assignmentProp.FindPropertyRelative("snapToPosition");

                    EditorGUILayout.PropertyField(npcCharacterProp, new GUIContent("NPC Character", "NPC GameObject to move"));
                    EditorGUILayout.PropertyField(targetTransformProp, new GUIContent("Target Transform", "Target Transform to move to (uses its position)"));
                    EditorGUILayout.PropertyField(targetRotationProp, new GUIContent("Target Rotation", "Target rotation (leave zero to keep current)"));
                    EditorGUILayout.PropertyField(activateOnSceneStartProp, new GUIContent("Activate On Scene Start", "Should this NPC be activated when this scene starts?"));
                    EditorGUILayout.PropertyField(useNavMeshProp, new GUIContent("Use NavMesh", "Should this NPC use NavMesh for movement?"));
                    EditorGUILayout.PropertyField(overrideYProp, new GUIContent("Override Y", "Override Y axis (if false, keeps current Y)"));
                    EditorGUILayout.PropertyField(arrivalDistanceProp, new GUIContent("Arrival Distance", "Distance threshold to consider movement complete"));
                    EditorGUILayout.PropertyField(waitForPreviousMovementProp, new GUIContent("Wait For Previous", "Wait for all previous movements to complete before executing this one"));
                    EditorGUILayout.PropertyField(snapToPositionProp, new GUIContent("Snap To Position", "Snap instantly to position instead of animating movement"));
                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawSceneEvents(SerializedProperty eventsProp, int sceneIndex)
        {
            if (eventsProp == null) return;

            // Add/Remove buttons
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Add Event", GUILayout.Width(120)))
            {
                eventsProp.arraySize++;
                int newIndex = eventsProp.arraySize - 1;
                sceneEventFoldouts[sceneIndex][newIndex] = true;
            }
            if (GUILayout.Button("Clear", GUILayout.Width(100)))
            {
                eventsProp.arraySize = 0;
                sceneEventFoldouts[sceneIndex].Clear();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();

            for (int i = 0; i < eventsProp.arraySize; i++)
            {
                SerializedProperty eventProp = eventsProp.GetArrayElementAtIndex(i);

                if (!sceneEventFoldouts[sceneIndex].ContainsKey(i))
                    sceneEventFoldouts[sceneIndex][i] = true;

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                // Event header
                EditorGUILayout.BeginHorizontal();
                sceneEventFoldouts[sceneIndex][i] = EditorGUILayout.Foldout(sceneEventFoldouts[sceneIndex][i], $"Event {i}", true);
                if (GUILayout.Button("▲", GUILayout.Width(25)) && i > 0)
                {
                    eventsProp.MoveArrayElement(i, i - 1);
                    UpdateArrayFoldoutIndices(sceneEventFoldouts[sceneIndex], i, i - 1);
                    i--;
                }
                if (GUILayout.Button("▼", GUILayout.Width(25)) && i < eventsProp.arraySize - 1)
                {
                    eventsProp.MoveArrayElement(i, i + 1);
                    UpdateArrayFoldoutIndices(sceneEventFoldouts[sceneIndex], i, i + 1);
                    i++;
                }
                if (GUILayout.Button("×", GUILayout.Width(25)))
                {
                    eventsProp.DeleteArrayElementAtIndex(i);
                    sceneEventFoldouts[sceneIndex].Remove(i);
                    UpdateArrayFoldoutIndicesAfterDelete(sceneEventFoldouts[sceneIndex], i);
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();

                if (sceneEventFoldouts[sceneIndex][i])
                {
                    EditorGUI.indentLevel++;
                    SerializedProperty onExecuteProp = eventProp.FindPropertyRelative("onExecute");
                    SerializedProperty waitForPreviousProp = eventProp.FindPropertyRelative("waitForPrevious");
                    SerializedProperty completionWaitProp = eventProp.FindPropertyRelative("completionWait");

                    EditorGUILayout.PropertyField(onExecuteProp, new GUIContent("On Execute", "UnityEvent to invoke"));
                    EditorGUILayout.PropertyField(waitForPreviousProp, new GUIContent("Wait For Previous", "Wait for previous event to complete before executing this one"));
                    EditorGUILayout.PropertyField(completionWaitProp, new GUIContent("Completion Wait", "How long to wait after executing this event (seconds)"));
                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawSeatChecks(SerializedProperty checksProp, int sceneIndex)
        {
            if (checksProp == null) return;

            // Add/Remove buttons
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Add Check", GUILayout.Width(120)))
            {
                checksProp.arraySize++;
                int newIndex = checksProp.arraySize - 1;
                seatCheckFoldouts[sceneIndex][newIndex] = true;
            }
            if (GUILayout.Button("Clear", GUILayout.Width(100)))
            {
                checksProp.arraySize = 0;
                seatCheckFoldouts[sceneIndex].Clear();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();

            for (int i = 0; i < checksProp.arraySize; i++)
            {
                SerializedProperty checkProp = checksProp.GetArrayElementAtIndex(i);

                if (!seatCheckFoldouts[sceneIndex].ContainsKey(i))
                    seatCheckFoldouts[sceneIndex][i] = true;

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                // Check header
                EditorGUILayout.BeginHorizontal();
                seatCheckFoldouts[sceneIndex][i] = EditorGUILayout.Foldout(seatCheckFoldouts[sceneIndex][i], $"Check {i}", true);
                if (GUILayout.Button("▲", GUILayout.Width(25)) && i > 0)
                {
                    checksProp.MoveArrayElement(i, i - 1);
                    UpdateArrayFoldoutIndices(seatCheckFoldouts[sceneIndex], i, i - 1);
                    i--;
                }
                if (GUILayout.Button("▼", GUILayout.Width(25)) && i < checksProp.arraySize - 1)
                {
                    checksProp.MoveArrayElement(i, i + 1);
                    UpdateArrayFoldoutIndices(seatCheckFoldouts[sceneIndex], i, i + 1);
                    i++;
                }
                if (GUILayout.Button("×", GUILayout.Width(25)))
                {
                    checksProp.DeleteArrayElementAtIndex(i);
                    seatCheckFoldouts[sceneIndex].Remove(i);
                    UpdateArrayFoldoutIndicesAfterDelete(seatCheckFoldouts[sceneIndex], i);
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();

                if (seatCheckFoldouts[sceneIndex][i])
                {
                    EditorGUI.indentLevel++;
                    SerializedProperty triggerProp = checkProp.FindPropertyRelative("trigger");
                    SerializedProperty characterProp = checkProp.FindPropertyRelative("character");
                    SerializedProperty seatObjectProp = checkProp.FindPropertyRelative("seatObject");
                    SerializedProperty onSeatedProp = checkProp.FindPropertyRelative("onSeated");
                    SerializedProperty onVacatedProp = checkProp.FindPropertyRelative("onVacated");
                    SerializedProperty executeNextSceneOnCompleteProp = checkProp.FindPropertyRelative("executeNextSceneOnComplete");
                    SerializedProperty transitionDelayProp = checkProp.FindPropertyRelative("transitionDelay");
                    SerializedProperty triggerOnceProp = checkProp.FindPropertyRelative("triggerOnce");
                    SerializedProperty descriptionProp = checkProp.FindPropertyRelative("description");

                    EditorGUILayout.PropertyField(triggerProp, new GUIContent("Trigger", "What condition triggers this check"));
                    EditorGUILayout.PropertyField(characterProp, new GUIContent("Character", "Specific character to check (only used for SpecificCharacter triggers)"));
                    EditorGUILayout.PropertyField(seatObjectProp, new GUIContent("Seat Object", "Specific seat object to check (optional - if null, checks any seat)"));
                    EditorGUILayout.PropertyField(onSeatedProp, new GUIContent("On Seated", "UnityEvent to invoke when the character sits"));
                    EditorGUILayout.PropertyField(onVacatedProp, new GUIContent("On Vacated", "UnityEvent to invoke when the character stands up"));
                    EditorGUILayout.PropertyField(executeNextSceneOnCompleteProp, new GUIContent("Execute Next Scene On Complete", "Execute next scene after this check is satisfied"));
                    EditorGUILayout.PropertyField(transitionDelayProp, new GUIContent("Transition Delay", "Delay before executing scene transition"));
                    EditorGUILayout.PropertyField(triggerOnceProp, new GUIContent("Trigger Once", "Only trigger once (won't trigger again after first activation)"));
                    EditorGUILayout.PropertyField(descriptionProp, new GUIContent("Description", "Description of this check for reference"));
                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.EndVertical();
            }
        }

        private string GetSceneName(SerializedProperty sceneProp)
        {
            SerializedProperty nameProp = sceneProp.FindPropertyRelative("sceneName");
            return string.IsNullOrEmpty(nameProp.stringValue) ? "Unnamed" : nameProp.stringValue;
        }

        private void UpdateAllFoldoutIndices(int oldIndex, int newIndex)
        {
            // Swap scene foldouts
            bool temp = sceneFoldouts[oldIndex];
            sceneFoldouts[oldIndex] = sceneFoldouts[newIndex];
            sceneFoldouts[newIndex] = temp;

            // Swap all nested foldout dictionaries
            var tempSeat = seatAssignmentFoldouts[oldIndex];
            seatAssignmentFoldouts[oldIndex] = seatAssignmentFoldouts[newIndex];
            seatAssignmentFoldouts[newIndex] = tempSeat;

            var tempMovement = movementAssignmentFoldouts[oldIndex];
            movementAssignmentFoldouts[oldIndex] = movementAssignmentFoldouts[newIndex];
            movementAssignmentFoldouts[newIndex] = tempMovement;

            var tempEvent = sceneEventFoldouts[oldIndex];
            sceneEventFoldouts[oldIndex] = sceneEventFoldouts[newIndex];
            sceneEventFoldouts[newIndex] = tempEvent;

            var tempCheck = seatCheckFoldouts[oldIndex];
            seatCheckFoldouts[oldIndex] = seatCheckFoldouts[newIndex];
            seatCheckFoldouts[newIndex] = tempCheck;
        }

        private void UpdateAllFoldoutIndicesAfterDelete(int deletedIndex)
        {
            // Shift all foldout states after deleted index
            var newSceneFoldouts = new Dictionary<int, bool>();
            var newSeatFoldouts = new Dictionary<int, Dictionary<int, bool>>();
            var newMovementFoldouts = new Dictionary<int, Dictionary<int, bool>>();
            var newEventFoldouts = new Dictionary<int, Dictionary<int, bool>>();
            var newCheckFoldouts = new Dictionary<int, Dictionary<int, bool>>();

            int offset = 0;
            for (int i = 0; i <= sceneFoldouts.Count; i++)
            {
                if (i == deletedIndex)
                {
                    offset = 1;
                    continue;
                }
                if (sceneFoldouts.ContainsKey(i))
                {
                    newSceneFoldouts[i - offset] = sceneFoldouts[i];
                    if (seatAssignmentFoldouts.ContainsKey(i))
                        newSeatFoldouts[i - offset] = seatAssignmentFoldouts[i];
                    if (movementAssignmentFoldouts.ContainsKey(i))
                        newMovementFoldouts[i - offset] = movementAssignmentFoldouts[i];
                    if (sceneEventFoldouts.ContainsKey(i))
                        newEventFoldouts[i - offset] = sceneEventFoldouts[i];
                    if (seatCheckFoldouts.ContainsKey(i))
                        newCheckFoldouts[i - offset] = seatCheckFoldouts[i];
                }
            }

            sceneFoldouts = newSceneFoldouts;
            seatAssignmentFoldouts = newSeatFoldouts;
            movementAssignmentFoldouts = newMovementFoldouts;
            sceneEventFoldouts = newEventFoldouts;
            seatCheckFoldouts = newCheckFoldouts;
        }

        private void UpdateArrayFoldoutIndices(Dictionary<int, bool> foldouts, int oldIndex, int newIndex)
        {
            bool temp = foldouts[oldIndex];
            foldouts[oldIndex] = foldouts[newIndex];
            foldouts[newIndex] = temp;
        }

        private void UpdateArrayFoldoutIndicesAfterDelete(Dictionary<int, bool> foldouts, int deletedIndex)
        {
            var newFoldouts = new Dictionary<int, bool>();
            int offset = 0;
            for (int i = 0; i <= foldouts.Count; i++)
            {
                if (i == deletedIndex)
                {
                    offset = 1;
                    continue;
                }
                if (foldouts.ContainsKey(i))
                {
                    newFoldouts[i - offset] = foldouts[i];
                }
            }
            foldouts.Clear();
            foreach (var kvp in newFoldouts)
            {
                foldouts[kvp.Key] = kvp.Value;
            }
        }
    }
}
