using UnityEngine;
using UnityEditor;
using LevelDirectorSystem;

namespace LevelDirectorSystem.CustomEditors
{
    /// <summary>
    /// Custom editor for SceneDataSO to provide better inspector organization and validation.
    /// </summary>
    [CustomEditor(typeof(SceneDataSO))]
    public class SceneDataSOEditor : Editor
    {
        private SerializedProperty sceneNameProp;
        private SerializedProperty characterReferencesProp;
        private SerializedProperty seatAssignmentsProp;
        private SerializedProperty movementAssignmentsProp;
        private SerializedProperty forceParallelMovementsProp;
        private SerializedProperty sceneEventsProp;
        private SerializedProperty branchesProp;
        private SerializedProperty autoExecuteNextProp;
        private SerializedProperty autoExecuteDelayProp;
        private SerializedProperty seatChecksProp;

        private bool showSeatAssignments = true;
        private bool showMovementAssignments = true;
        private bool showSceneEvents = true;
        private bool showBranches = true;
        private bool showSeatChecks = true;
        private bool showAutoExecute = true;

        private GUIStyle headerStyle;
        private GUIStyle warningStyle;

        private void OnEnable()
        {
            sceneNameProp = serializedObject.FindProperty("sceneName");
            characterReferencesProp = serializedObject.FindProperty("characterReferences");
            seatAssignmentsProp = serializedObject.FindProperty("seatAssignments");
            movementAssignmentsProp = serializedObject.FindProperty("movementAssignments");
            forceParallelMovementsProp = serializedObject.FindProperty("forceParallelMovements");
            sceneEventsProp = serializedObject.FindProperty("sceneEvents");
            branchesProp = serializedObject.FindProperty("branches");
            autoExecuteNextProp = serializedObject.FindProperty("autoExecuteNext");
            autoExecuteDelayProp = serializedObject.FindProperty("autoExecuteDelay");
            seatChecksProp = serializedObject.FindProperty("seatChecks");

            headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };

            warningStyle = new GUIStyle(EditorStyles.helpBox)
            {
                fontSize = 11
            };
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            SceneDataSO sceneData = (SceneDataSO)target;

            // Header
            DrawHeader();

            EditorGUILayout.Space();

            // Basic Info
            DrawBasicInfo();

            EditorGUILayout.Space();

            // Validation Warnings
            DrawValidationWarnings(sceneData);

            EditorGUILayout.Space();

            // Seat Assignments Section
            showSeatAssignments = EditorGUILayout.Foldout(showSeatAssignments, $"Seat Assignments ({seatAssignmentsProp.arraySize})", true);
            if (showSeatAssignments)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(seatAssignmentsProp, true);
                DrawSeatAssignmentQuickActions();
                EditorGUI.indentLevel--;
                EditorGUILayout.Space();
            }

            // Movement Assignments Section
            showMovementAssignments = EditorGUILayout.Foldout(showMovementAssignments, $"Movement Assignments ({movementAssignmentsProp.arraySize})", true);
            if (showMovementAssignments)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(forceParallelMovementsProp);
                EditorGUILayout.PropertyField(movementAssignmentsProp, true);
                DrawMovementAssignmentQuickActions();
                EditorGUI.indentLevel--;
                EditorGUILayout.Space();
            }

            // Scene Events Section
            showSceneEvents = EditorGUILayout.Foldout(showSceneEvents, $"Scene Events ({sceneEventsProp.arraySize})", true);
            if (showSceneEvents)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(sceneEventsProp, true);
                DrawSceneEventQuickActions();
                EditorGUI.indentLevel--;
                EditorGUILayout.Space();
            }

            // Branching Section
            showBranches = EditorGUILayout.Foldout(showBranches, $"Branching ({branchesProp.arraySize})", true);
            if (showBranches)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(branchesProp, true);
                DrawBranchSummary();
                EditorGUI.indentLevel--;
                EditorGUILayout.Space();
            }

            // Auto-Execute Settings
            showAutoExecute = EditorGUILayout.Foldout(showAutoExecute, "Auto-Execute Settings", true);
            if (showAutoExecute)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(autoExecuteNextProp);
                if (autoExecuteNextProp.boolValue)
                {
                    EditorGUILayout.PropertyField(autoExecuteDelayProp);
                }
                EditorGUI.indentLevel--;
                EditorGUILayout.Space();
            }

            // Seat Checks Section
            if (seatChecksProp != null)
            {
                showSeatChecks = EditorGUILayout.Foldout(showSeatChecks, $"Seat Checks ({seatChecksProp.arraySize})", true);
                if (showSeatChecks)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(seatChecksProp, true);
                    EditorGUI.indentLevel--;
                    EditorGUILayout.Space();
                }
            }

            // Utility Buttons
            DrawUtilityButtons(sceneData);

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawHeader()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField("Scene Data Configuration", headerStyle);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            // Draw divider
            Rect rect = EditorGUILayout.GetControlRect(false, 1);
            rect.height = 1;
            EditorGUI.DrawRect(rect, Color.gray);
        }

        private void DrawBasicInfo()
        {
            EditorGUILayout.LabelField("Basic Information", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(sceneNameProp, new GUIContent("Scene Name", "Identifier for this scene"));
            EditorGUILayout.PropertyField(characterReferencesProp, new GUIContent("Character References", "Characters involved in this scene"));
        }

        private void DrawValidationWarnings(SceneDataSO sceneData)
        {
            if (string.IsNullOrEmpty(sceneNameProp.stringValue))
            {
                EditorGUILayout.HelpBox("Scene name is empty. This is required for scene identification.", MessageType.Warning);
            }

            if (seatAssignmentsProp.arraySize == 0 && movementAssignmentsProp.arraySize == 0 && sceneEventsProp.arraySize == 0)
            {
                EditorGUILayout.HelpBox("This scene has no seat assignments, movement assignments, or events. It will do nothing when executed.", MessageType.Info);
            }

            if (branchesProp.arraySize > 0 && autoExecuteNextProp.boolValue)
            {
                EditorGUILayout.HelpBox("Both branching and auto-execute are enabled. Branching will be evaluated first.", MessageType.Info);
            }
        }

        private void DrawSeatAssignmentQuickActions()
        {
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Add Seat Assignment", GUILayout.Width(150)))
            {
                seatAssignmentsProp.arraySize++;
                EditorGUIUtility.PingObject(target);
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawMovementAssignmentQuickActions()
        {
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Add Movement Assignment", GUILayout.Width(180)))
            {
                movementAssignmentsProp.arraySize++;
                EditorGUIUtility.PingObject(target);
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawSceneEventQuickActions()
        {
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Add Scene Event", GUILayout.Width(120)))
            {
                sceneEventsProp.arraySize++;
                EditorGUIUtility.PingObject(target);
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawBranchSummary()
        {
            if (branchesProp.arraySize > 0)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Branch Configuration Summary", EditorStyles.boldLabel);

                for (int i = 0; i < branchesProp.arraySize; i++)
                {
                    SerializedProperty branch = branchesProp.GetArrayElementAtIndex(i);
                    SerializedProperty branchName = branch.FindPropertyRelative("branchName");
                    SerializedProperty conditions = branch.FindPropertyRelative("conditions");
                    SerializedProperty targetScene = branch.FindPropertyRelative("targetScene");
                    SerializedProperty requireAll = branch.FindPropertyRelative("requireAllConditions");

                    string name = branchName.stringValue ?? "Unnamed";
                    int conditionCount = conditions.arraySize;
                    string target = targetScene.objectReferenceValue != null ? targetScene.objectReferenceValue.name : "None";
                    string requireAllText = requireAll.boolValue ? "ALL" : "ANY";

                    EditorGUILayout.LabelField($"  [{i}] {name} → {target} ({conditionCount} conditions, {requireAllText})", EditorStyles.miniLabel);
                }
            }
        }

        private void DrawUtilityButtons(SceneDataSO sceneData)
        {
            EditorGUILayout.Space();
            Rect rect = EditorGUILayout.GetControlRect(false, 1);
            rect.height = 1;
            EditorGUI.DrawRect(rect, Color.gray);
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Tools", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            // Validation
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Validate", GUILayout.Height(30)))
            {
                sceneData.Validate();
            }
            if (GUILayout.Button("Log Summary", GUILayout.Height(30)))
            {
                Debug.Log(sceneData.GetSummary());
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();

            // Quick Actions
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Open Examples", GUILayout.Height(25)))
            {
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<MonoScript>(
                    "Assets/Scripts/V2LevelDirectorSystem/Examples/SceneDataExamples.cs");
            }
            if (GUILayout.Button("Open Documentation", GUILayout.Height(25)))
            {
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<TextAsset>(
                    "Assets/Scripts/V2LevelDirectorSystem/README.md");
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();

            // Duplicate Scene
            if (GUILayout.Button("Duplicate This Scene", GUILayout.Height(25)))
            {
                DuplicateSceneData(sceneData);
            }
        }

        private void DuplicateSceneData(SceneDataSO original)
        {
            string path = AssetDatabase.GetAssetPath(original);
            string directory = System.IO.Path.GetDirectoryName(path);
            string newName = original.sceneName + "_Copy";

            string newPath = EditorUtility.SaveFilePanelInProject(
                "Duplicate Scene Data",
                newName,
                "asset",
                "Choose location for duplicate",
                directory);

            if (!string.IsNullOrEmpty(newPath))
            {
                AssetDatabase.CopyAsset(path, newPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                SceneDataSO duplicate = AssetDatabase.LoadAssetAtPath<SceneDataSO>(newPath);
                if (duplicate != null)
                {
                    Selection.activeObject = duplicate;
                    EditorGUIUtility.PingObject(duplicate);
                }
            }
        }
    }
}
