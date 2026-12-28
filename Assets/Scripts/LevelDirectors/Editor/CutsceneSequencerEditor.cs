using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace LevelDirectors
{
    [CustomEditor(typeof(CutsceneSequencer))]
    public class CutsceneSequencerEditor : Editor
    {
        private SerializedProperty cutsceneSequencesProp;
        private SerializedProperty activeSequenceIndexProp;
        private SerializedProperty actorPrefabsProp;
        private SerializedProperty onSequenceCompleteProp;
        private SerializedProperty onAllSequencesCompleteProp;

        private bool showSequences = true;
        private Dictionary<int, bool> sequenceFoldouts = new Dictionary<int, bool>();
        private Dictionary<int, Dictionary<int, bool>> stepFoldouts = new Dictionary<int, Dictionary<int, bool>>();

        private void OnEnable()
        {
            cutsceneSequencesProp = serializedObject.FindProperty("cutsceneSequences");
            activeSequenceIndexProp = serializedObject.FindProperty("activeSequenceIndex");
            actorPrefabsProp = serializedObject.FindProperty("actorPrefabs");
            onSequenceCompleteProp = serializedObject.FindProperty("onSequenceComplete");
            onAllSequencesCompleteProp = serializedObject.FindProperty("onAllSequencesComplete");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            CutsceneSequencer sequencer = (CutsceneSequencer)target;

            // Header
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Cutscene Sequencer", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Data-driven cutscene system. Configure sequences entirely through the inspector - no coding required!", MessageType.Info);
            EditorGUILayout.Space();

            // Global References
            EditorGUILayout.LabelField("Global References", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(actorPrefabsProp, new GUIContent("Actor Prefabs", "Optional: Prefab references for commonly used objects"));
            EditorGUILayout.Space();

            // Events
            EditorGUILayout.LabelField("Events", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(onSequenceCompleteProp, new GUIContent("On Sequence Complete", "Invoked when a cutscene sequence completes"));
            EditorGUILayout.PropertyField(onAllSequencesCompleteProp, new GUIContent("On All Sequences Complete", "Invoked when all sequences are complete"));
            EditorGUILayout.Space();

            // Runtime Info
            EditorGUILayout.LabelField("Runtime Info", EditorStyles.boldLabel);
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.IntField("Active Sequence Index", activeSequenceIndexProp.intValue);
            EditorGUILayout.IntField("Total Sequences", cutsceneSequencesProp.arraySize);
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.Space();

            // Cutscene Sequences
            showSequences = EditorGUILayout.Foldout(showSequences, "Cutscene Sequences", true);
            if (showSequences)
            {
                EditorGUI.indentLevel++;

                // Add/Remove buttons
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Add Sequence", GUILayout.Width(120)))
                {
                    cutsceneSequencesProp.arraySize++;
                    int newIndex = cutsceneSequencesProp.arraySize - 1;
                    sequenceFoldouts[newIndex] = true;
                    stepFoldouts[newIndex] = new Dictionary<int, bool>();
                }
                if (GUILayout.Button("Clear All", GUILayout.Width(100)))
                {
                    if (EditorUtility.DisplayDialog("Clear All Sequences", "Are you sure you want to delete all sequences?", "Yes", "No"))
                    {
                        cutsceneSequencesProp.arraySize = 0;
                        sequenceFoldouts.Clear();
                        stepFoldouts.Clear();
                    }
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space();

                // Draw sequences
                for (int i = 0; i < cutsceneSequencesProp.arraySize; i++)
                {
                    SerializedProperty sequenceProp = cutsceneSequencesProp.GetArrayElementAtIndex(i);

                    // Initialize foldouts if needed
                    if (!sequenceFoldouts.ContainsKey(i))
                        sequenceFoldouts[i] = true;
                    if (!stepFoldouts.ContainsKey(i))
                        stepFoldouts[i] = new Dictionary<int, bool>();

                    EditorGUILayout.Space();
                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                    // Sequence header
                    EditorGUILayout.BeginHorizontal();
                    sequenceFoldouts[i] = EditorGUILayout.Foldout(sequenceFoldouts[i], $"Sequence {i}: {GetSequenceName(sequenceProp)}", true);
                    if (GUILayout.Button("▲", GUILayout.Width(25)) && i > 0)
                    {
                        cutsceneSequencesProp.MoveArrayElement(i, i - 1);
                        UpdateFoldoutIndices(i, i - 1);
                        i--;
                    }
                    if (GUILayout.Button("▼", GUILayout.Width(25)) && i < cutsceneSequencesProp.arraySize - 1)
                    {
                        cutsceneSequencesProp.MoveArrayElement(i, i + 1);
                        UpdateFoldoutIndices(i, i + 1);
                        i++;
                    }
                    if (GUILayout.Button("×", GUILayout.Width(25)))
                    {
                        cutsceneSequencesProp.DeleteArrayElementAtIndex(i);
                        sequenceFoldouts.Remove(i);
                        stepFoldouts.Remove(i);
                        UpdateFoldoutIndicesAfterDelete(i);
                        EditorGUILayout.EndVertical();
                        break;
                    }
                    EditorGUILayout.EndHorizontal();

                    if (sequenceFoldouts[i])
                    {
                        EditorGUI.indentLevel++;

                        // Sequence properties
                        SerializedProperty sequenceNameProp = sequenceProp.FindPropertyRelative("sequenceName");
                        SerializedProperty descriptionProp = sequenceProp.FindPropertyRelative("description");
                        SerializedProperty autoExecuteNextProp = sequenceProp.FindPropertyRelative("autoExecuteNextSequence");
                        SerializedProperty autoExecuteDelayProp = sequenceProp.FindPropertyRelative("autoExecuteDelay");
                        SerializedProperty cutsceneStepsProp = sequenceProp.FindPropertyRelative("cutsceneSteps");

                        EditorGUILayout.PropertyField(sequenceNameProp, new GUIContent("Sequence Name", "Identifier for this cutscene sequence"));
                        EditorGUILayout.PropertyField(descriptionProp, new GUIContent("Description", "What this cutscene does"));
                        EditorGUILayout.PropertyField(autoExecuteNextProp, new GUIContent("Auto Execute Next", "Automatically execute next sequence after this one"));
                        if (autoExecuteNextProp.boolValue)
                        {
                            EditorGUILayout.PropertyField(autoExecuteDelayProp, new GUIContent("Auto Execute Delay", "Delay before auto-executing next sequence (seconds)"));
                        }

                        EditorGUILayout.Space();

                        // Cutscene Steps
                        EditorGUILayout.LabelField("Cutscene Steps", EditorStyles.boldLabel);
                        DrawCutsceneSteps(cutsceneStepsProp, i);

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
            if (GUILayout.Button("Execute Active Sequence"))
            {
                if (Application.isPlaying)
                {
                    sequencer.ExecuteActiveSequence();
                }
                else
                {
                    EditorUtility.DisplayDialog("Not in Play Mode", "You must be in play mode to execute sequences.", "OK");
                }
            }
            if (GUILayout.Button("Execute First Sequence"))
            {
                if (Application.isPlaying)
                {
                    sequencer.ExecuteFirstSequence();
                }
                else
                {
                    EditorUtility.DisplayDialog("Not in Play Mode", "You must be in play mode to execute sequences.", "OK");
                }
            }
            EditorGUILayout.EndHorizontal();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawCutsceneSteps(SerializedProperty stepsProp, int sequenceIndex)
        {
            if (stepsProp == null) return;

            // Add/Remove buttons
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Add Step", GUILayout.Width(100)))
            {
                stepsProp.arraySize++;
                int newStepIndex = stepsProp.arraySize - 1;
                stepFoldouts[sequenceIndex][newStepIndex] = true;
            }
            if (GUILayout.Button("Clear Steps", GUILayout.Width(100)))
            {
                stepsProp.arraySize = 0;
                stepFoldouts[sequenceIndex].Clear();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();

            for (int i = 0; i < stepsProp.arraySize; i++)
            {
                SerializedProperty stepProp = stepsProp.GetArrayElementAtIndex(i);

                if (!stepFoldouts[sequenceIndex].ContainsKey(i))
                    stepFoldouts[sequenceIndex][i] = true;

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                // Step header
                EditorGUILayout.BeginHorizontal();
                stepFoldouts[sequenceIndex][i] = EditorGUILayout.Foldout(stepFoldouts[sequenceIndex][i], $"Step {i}: {GetStepTypeName(stepProp)}", true);
                if (GUILayout.Button("▲", GUILayout.Width(25)) && i > 0)
                {
                    stepsProp.MoveArrayElement(i, i - 1);
                    UpdateStepFoldoutIndices(sequenceIndex, i, i - 1);
                    i--;
                }
                if (GUILayout.Button("▼", GUILayout.Width(25)) && i < stepsProp.arraySize - 1)
                {
                    stepsProp.MoveArrayElement(i, i + 1);
                    UpdateStepFoldoutIndices(sequenceIndex, i, i + 1);
                    i++;
                }
                if (GUILayout.Button("×", GUILayout.Width(25)))
                {
                    stepsProp.DeleteArrayElementAtIndex(i);
                    stepFoldouts[sequenceIndex].Remove(i);
                    UpdateStepFoldoutIndicesAfterDelete(sequenceIndex, i);
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();

                if (stepFoldouts[sequenceIndex][i])
                {
                    EditorGUI.indentLevel++;
                    DrawStepProperties(stepProp);
                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawStepProperties(SerializedProperty stepProp)
        {
            SerializedProperty stepTypeProp = stepProp.FindPropertyRelative("stepType");
            SerializedProperty descriptionProp = stepProp.FindPropertyRelative("description");
            SerializedProperty waitForPreviousProp = stepProp.FindPropertyRelative("waitForPrevious");
            SerializedProperty completionWaitProp = stepProp.FindPropertyRelative("completionWait");

            EditorGUILayout.PropertyField(stepTypeProp, new GUIContent("Step Type", "Type of cutscene action to perform"));
            EditorGUILayout.PropertyField(descriptionProp, new GUIContent("Description", "Description of this step for clarity"));
            EditorGUILayout.PropertyField(waitForPreviousProp, new GUIContent("Wait For Previous", "Wait for previous step to complete before executing this one"));
            EditorGUILayout.PropertyField(completionWaitProp, new GUIContent("Completion Wait", "How long to wait after executing this step (seconds)"));

            EditorGUILayout.Space();

            // Draw type-specific properties
            CutsceneStepType stepType = (CutsceneStepType)stepTypeProp.enumValueIndex;

            switch (stepType)
            {
                case CutsceneStepType.SwitchCamera:
                    DrawCameraSettings(stepProp);
                    break;
                case CutsceneStepType.ShowActors:
                case CutsceneStepType.HideActors:
                case CutsceneStepType.ShowCutsceneObjects:
                case CutsceneStepType.HideCutsceneObjects:
                    DrawObjectSettings(stepProp);
                    break;
                case CutsceneStepType.MoveCharacter:
                    DrawMovementSettings(stepProp);
                    break;
                case CutsceneStepType.CustomEvent:
                    DrawCustomEventSettings(stepProp);
                    break;
                case CutsceneStepType.Wait:
                    DrawWaitSettings(stepProp);
                    break;
                case CutsceneStepType.CameraDolly:
                    DrawCameraDollySettings(stepProp);
                    break;
                case CutsceneStepType.WaitForAnimation:
                    DrawAnimationSettings(stepProp);
                    break;
                case CutsceneStepType.BoardCharacter:
                    DrawBoardingSettings(stepProp);
                    break;
                case CutsceneStepType.SetObjectActive:
                    DrawSetActiveSettings(stepProp);
                    break;
            }
        }

        private void DrawCameraSettings(SerializedProperty stepProp)
        {
            SerializedProperty cameraReferenceProp = stepProp.FindPropertyRelative("cameraReference");
            SerializedProperty cameraIndexProp = stepProp.FindPropertyRelative("cameraIndex");
            SerializedProperty cameraNameProp = stepProp.FindPropertyRelative("cameraName");
            SerializedProperty cameraRefProp = stepProp.FindPropertyRelative("cameraRef");

            EditorGUILayout.LabelField("Camera Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(cameraReferenceProp, new GUIContent("Camera Reference", "How to reference the camera"));

            switch ((CameraReference)cameraReferenceProp.enumValueIndex)
            {
                case CameraReference.ByIndex:
                    EditorGUILayout.PropertyField(cameraIndexProp, new GUIContent("Camera Index", "Camera index in CinemachineCameraManager"));
                    break;
                case CameraReference.ByName:
                    EditorGUILayout.PropertyField(cameraNameProp, new GUIContent("Camera Name", "Camera name in CinemachineCameraManager"));
                    break;
                case CameraReference.ByReference:
                    EditorGUILayout.PropertyField(cameraRefProp, new GUIContent("Camera Reference", "Direct camera reference"));
                    break;
            }
        }

        private void DrawObjectSettings(SerializedProperty stepProp)
        {
            SerializedProperty targetObjectsProp = stepProp.FindPropertyRelative("targetObjects");

            EditorGUILayout.LabelField("Object Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(targetObjectsProp, new GUIContent("Target Objects", "Objects to show/hide"), true);
        }

        private void DrawMovementSettings(SerializedProperty stepProp)
        {
            SerializedProperty characterProp = stepProp.FindPropertyRelative("character");
            SerializedProperty targetPositionProp = stepProp.FindPropertyRelative("targetPosition");
            SerializedProperty useNavMeshProp = stepProp.FindPropertyRelative("useNavMesh");
            SerializedProperty arrivalDistanceProp = stepProp.FindPropertyRelative("arrivalDistance");
            SerializedProperty snapToPositionProp = stepProp.FindPropertyRelative("snapToPosition");
            SerializedProperty overrideYProp = stepProp.FindPropertyRelative("overrideY");
            SerializedProperty targetRotationProp = stepProp.FindPropertyRelative("targetRotation");

            EditorGUILayout.LabelField("Movement Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(characterProp, new GUIContent("Character", "Character to move"));
            EditorGUILayout.PropertyField(targetPositionProp, new GUIContent("Target Position", "Target position to move to"));
            EditorGUILayout.PropertyField(useNavMeshProp, new GUIContent("Use NavMesh", "Use NavMesh for movement if available"));
            EditorGUILayout.PropertyField(arrivalDistanceProp, new GUIContent("Arrival Distance", "Distance threshold to consider movement complete"));
            EditorGUILayout.PropertyField(snapToPositionProp, new GUIContent("Snap To Position", "Snap instantly to position instead of animating"));
            EditorGUILayout.PropertyField(overrideYProp, new GUIContent("Override Y", "Override Y axis (if false, keeps current Y)"));
            EditorGUILayout.PropertyField(targetRotationProp, new GUIContent("Target Rotation", "Target rotation (leave zero to keep current)"));
        }

        private void DrawCustomEventSettings(SerializedProperty stepProp)
        {
            SerializedProperty onExecuteProp = stepProp.FindPropertyRelative("onExecute");

            EditorGUILayout.LabelField("Custom Event Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(onExecuteProp, new GUIContent("On Execute", "UnityEvent to invoke"));
        }

        private void DrawWaitSettings(SerializedProperty stepProp)
        {
            SerializedProperty waitDurationProp = stepProp.FindPropertyRelative("waitDuration");

            EditorGUILayout.LabelField("Wait Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(waitDurationProp, new GUIContent("Wait Duration", "Duration to wait in seconds"));
        }

        private void DrawCameraDollySettings(SerializedProperty stepProp)
        {
            SerializedProperty dollyDurationProp = stepProp.FindPropertyRelative("dollyDuration");
            SerializedProperty dollyDelayProp = stepProp.FindPropertyRelative("dollyDelay");

            EditorGUILayout.LabelField("Camera Dolly Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(dollyDurationProp, new GUIContent("Dolly Duration", "Duration of dolly movement"));
            EditorGUILayout.PropertyField(dollyDelayProp, new GUIContent("Dolly Delay", "Delay before starting dolly"));
        }

        private void DrawAnimationSettings(SerializedProperty stepProp)
        {
            SerializedProperty targetAnimatorProp = stepProp.FindPropertyRelative("targetAnimator");

            EditorGUILayout.LabelField("Animation Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(targetAnimatorProp, new GUIContent("Target Animator", "Animator to wait for"));
        }

        private void DrawBoardingSettings(SerializedProperty stepProp)
        {
            SerializedProperty characterProp = stepProp.FindPropertyRelative("character");
            SerializedProperty passengerManagerProp = stepProp.FindPropertyRelative("passengerManager");

            EditorGUILayout.LabelField("Boarding Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(characterProp, new GUIContent("Character", "Character to board"));
            EditorGUILayout.PropertyField(passengerManagerProp, new GUIContent("Passenger Manager", "PassengerManager to use for boarding"));
        }

        private void DrawSetActiveSettings(SerializedProperty stepProp)
        {
            SerializedProperty targetObjectProp = stepProp.FindPropertyRelative("targetObject");
            SerializedProperty setActiveProp = stepProp.FindPropertyRelative("setActive");

            EditorGUILayout.LabelField("Object Active Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(targetObjectProp, new GUIContent("Target Object", "Target object to set active"));
            EditorGUILayout.PropertyField(setActiveProp, new GUIContent("Set Active", "Whether to set object active or inactive"));
        }

        private string GetSequenceName(SerializedProperty sequenceProp)
        {
            SerializedProperty nameProp = sequenceProp.FindPropertyRelative("sequenceName");
            return string.IsNullOrEmpty(nameProp.stringValue) ? "Unnamed" : nameProp.stringValue;
        }

        private string GetStepTypeName(SerializedProperty stepProp)
        {
            SerializedProperty stepTypeProp = stepProp.FindPropertyRelative("stepType");
            return stepTypeProp.enumDisplayNames[stepTypeProp.enumValueIndex];
        }

        private void UpdateFoldoutIndices(int oldIndex, int newIndex)
        {
            // Swap foldout states
            bool temp = sequenceFoldouts[oldIndex];
            sequenceFoldouts[oldIndex] = sequenceFoldouts[newIndex];
            sequenceFoldouts[newIndex] = temp;

            // Swap step foldout dictionaries
            var tempSteps = stepFoldouts[oldIndex];
            stepFoldouts[oldIndex] = stepFoldouts[newIndex];
            stepFoldouts[newIndex] = tempSteps;
        }

        private void UpdateFoldoutIndicesAfterDelete(int deletedIndex)
        {
            // Shift all foldout states after deleted index
            var newSequenceFoldouts = new Dictionary<int, bool>();
            var newStepFoldouts = new Dictionary<int, Dictionary<int, bool>>();

            int offset = 0;
            for (int i = 0; i <= sequenceFoldouts.Count; i++)
            {
                if (i == deletedIndex)
                {
                    offset = 1;
                    continue;
                }
                if (sequenceFoldouts.ContainsKey(i))
                {
                    newSequenceFoldouts[i - offset] = sequenceFoldouts[i];
                    if (stepFoldouts.ContainsKey(i))
                    {
                        newStepFoldouts[i - offset] = stepFoldouts[i];
                    }
                }
            }

            sequenceFoldouts = newSequenceFoldouts;
            stepFoldouts = newStepFoldouts;
        }

        private void UpdateStepFoldoutIndices(int sequenceIndex, int oldIndex, int newIndex)
        {
            // Swap step foldout states
            bool temp = stepFoldouts[sequenceIndex][oldIndex];
            stepFoldouts[sequenceIndex][oldIndex] = stepFoldouts[sequenceIndex][newIndex];
            stepFoldouts[sequenceIndex][newIndex] = temp;
        }

        private void UpdateStepFoldoutIndicesAfterDelete(int sequenceIndex, int deletedIndex)
        {
            // Shift all step foldout states after deleted index
            var newStepFoldouts = new Dictionary<int, bool>();

            int offset = 0;
            for (int i = 0; i <= stepFoldouts[sequenceIndex].Count; i++)
            {
                if (i == deletedIndex)
                {
                    offset = 1;
                    continue;
                }
                if (stepFoldouts[sequenceIndex].ContainsKey(i))
                {
                    newStepFoldouts[i - offset] = stepFoldouts[sequenceIndex][i];
                }
            }

            stepFoldouts[sequenceIndex] = newStepFoldouts;
        }
    }
}
