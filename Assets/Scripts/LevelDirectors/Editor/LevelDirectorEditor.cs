using UnityEngine;
using UnityEditor;
using System.Linq;

/// <summary>
/// Custom editor for LevelDirector to make the inspector cleaner and more organized.
/// Reorganizes nested scene data into collapsible sections with better visibility.
/// </summary>
[CustomEditor(typeof(LevelDirector))]
public class LevelDirectorEditor : Editor
{
    private SerializedProperty sceneDataList;
    private SerializedProperty activeSceneIndex;
    private SerializedProperty playFirstSceneOnStart;
    private SerializedProperty dialogueGraphRunner;
    private SerializedProperty player;
    private SerializedProperty uncleNPC;

    private bool showSceneSequencing = true;
    private bool showGlobalRefs = true;

    private void OnEnable()
    {
        sceneDataList = serializedObject.FindProperty("sceneDataList");
        activeSceneIndex = serializedObject.FindProperty("activeSceneIndex");
        playFirstSceneOnStart = serializedObject.FindProperty("playFirstSceneOnStart");
        dialogueGraphRunner = serializedObject.FindProperty("dialogueGraphRunner");
        player = serializedObject.FindProperty("Player");
        uncleNPC = serializedObject.FindProperty("uncleNPC");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUI.BeginChangeCheck();

        // Global References section
        showGlobalRefs = EditorGUILayout.Foldout(showGlobalRefs, "Global References", true);
        if (showGlobalRefs)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(dialogueGraphRunner, new GUIContent("Dialogue Graph Runner"));
            EditorGUILayout.PropertyField(player, new GUIContent("Player"));
            EditorGUILayout.PropertyField(uncleNPC, new GUIContent("Uncle NPC (follows player)"));
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }

        // Scene Sequencing section
        showSceneSequencing = EditorGUILayout.Foldout(showSceneSequencing, "Scene Sequencing", true);
        if (showSceneSequencing)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(playFirstSceneOnStart);
            EditorGUILayout.PropertyField(activeSceneIndex);

            // Scene list with custom rendering
            EditorGUILayout.LabelField("Scene Data List", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox($"Total Scenes: {sceneDataList.arraySize}", MessageType.None);

            if (sceneDataList.arraySize > 0)
            {
                EditorGUI.indentLevel++;
                for (int i = 0; i < sceneDataList.arraySize; i++)
                {
                    SerializedProperty sceneProp = sceneDataList.GetArrayElementAtIndex(i);
                    string sceneName = sceneProp.FindPropertyRelative("sceneName").stringValue;
                    if (string.IsNullOrEmpty(sceneName))
                        sceneName = "Unnamed Scene";

                    bool isExpanded = sceneProp.isExpanded;
                    bool expanded = EditorGUILayout.Foldout(isExpanded, $"{i}: {sceneName}", true);
                    if (expanded != isExpanded)
                        sceneProp.isExpanded = expanded;

                    if (expanded)
                    {
                        EditorGUI.indentLevel++;
                        DrawSceneData(sceneProp);
                        EditorGUI.indentLevel--;
                    }
                }
                EditorGUI.indentLevel--;
            }
            else
            {
                EditorGUILayout.HelpBox("No scenes configured. Add scenes to the sceneDataList.", MessageType.Info);
            }

            EditorGUI.indentLevel--;
        }

        if (EditorGUI.EndChangeCheck())
        {
            serializedObject.ApplyModifiedProperties();
        }
    }

    private void DrawSceneData(SerializedProperty sceneProp)
    {
        EditorGUILayout.PropertyField(sceneProp.FindPropertyRelative("sceneName"));

        // Compact view for seat assignments
        SerializedProperty seatAssignments = sceneProp.FindPropertyRelative("seatAssignments");
        bool showSeats = EditorGUILayout.Foldout(seatAssignments.isExpanded, $"Seat Assignments ({seatAssignments.arraySize})");
        if (showSeats != seatAssignments.isExpanded)
            seatAssignments.isExpanded = showSeats;

        if (showSeats)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(seatAssignments, true);
            EditorGUI.indentLevel--;
        }

        // Compact view for movement assignments
        SerializedProperty movementAssignments = sceneProp.FindPropertyRelative("movementAssignments");
        bool showMovements = EditorGUILayout.Foldout(movementAssignments.isExpanded, $"Movement Assignments ({movementAssignments.arraySize})");
        if (showMovements != movementAssignments.isExpanded)
            movementAssignments.isExpanded = showMovements;

        if (showMovements)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(movementAssignments, true);
            EditorGUI.indentLevel--;
        }

        // Scene events
        SerializedProperty sceneEvents = sceneProp.FindPropertyRelative("sceneEvents");
        bool showEvents = EditorGUILayout.Foldout(sceneEvents.isExpanded, $"Scene Events ({sceneEvents.arraySize})");
        if (showEvents != sceneEvents.isExpanded)
            sceneEvents.isExpanded = showEvents;

        if (showEvents)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(sceneEvents, true);
            EditorGUI.indentLevel--;
        }

        // Seat checks
        SerializedProperty seatChecks = sceneProp.FindPropertyRelative("seatChecks");
        bool showChecks = EditorGUILayout.Foldout(seatChecks.isExpanded, $"Seat Checks ({seatChecks.arraySize})");
        if (showChecks != seatChecks.isExpanded)
            seatChecks.isExpanded = showChecks;

        if (showChecks)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(seatChecks, true);
            EditorGUI.indentLevel--;
        }

        // Flags
        EditorGUILayout.PropertyField(sceneProp.FindPropertyRelative("forceParallelMovements"));
        EditorGUILayout.PropertyField(sceneProp.FindPropertyRelative("autoExecuteNextScene"));
        EditorGUILayout.PropertyField(sceneProp.FindPropertyRelative("autoExecuteDelay"));
    }
}
