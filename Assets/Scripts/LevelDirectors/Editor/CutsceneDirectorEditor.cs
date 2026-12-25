using UnityEngine;
using UnityEditor;

/// <summary>
/// Custom editor for CutsceneDirector to make the inspector cleaner and more organized.
/// Reorganizes the many fields into collapsible sections.
/// </summary>
[CustomEditor(typeof(CutsceneDirector))]
public class CutsceneDirectorEditor : Editor
{
    private SerializedProperty busObject;
    private SerializedProperty actorPositions;
    private SerializedProperty cutsceneActors;
    private SerializedProperty cutsceneProps;
    private SerializedProperty objectsToHideCameraClip;
    private SerializedProperty onEndingCutsceneEnd;
    private SerializedProperty endingCameraIndex;
    private SerializedProperty busBoardingPoint;
    private SerializedProperty dollyCamDelay;
    private SerializedProperty dollyDuration;
    private SerializedProperty cutsceneTimeout;
    private SerializedProperty busPassengerManager;

    private bool showSceneSetup = true;
    private bool showCameraVehicle = true;
    private bool showVisibility = true;
    private bool showEvents = true;

    private void OnEnable()
    {
        busObject = serializedObject.FindProperty("busObject");
        actorPositions = serializedObject.FindProperty("actorPositions");
        cutsceneActors = serializedObject.FindProperty("cutsceneActors");
        cutsceneProps = serializedObject.FindProperty("cutsceneProps");
        objectsToHideCameraClip = serializedObject.FindProperty("objectsToHideCameraClip");
        onEndingCutsceneEnd = serializedObject.FindProperty("onEndingCutsceneEnd");
        endingCameraIndex = serializedObject.FindProperty("endingCameraIndex");
        busBoardingPoint = serializedObject.FindProperty("busBoardingPoint");
        dollyCamDelay = serializedObject.FindProperty("dollyCamDelay");
        dollyDuration = serializedObject.FindProperty("dollyDuration");
        cutsceneTimeout = serializedObject.FindProperty("cutsceneTimeout");
        busPassengerManager = serializedObject.FindProperty("busPassengerManager");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUI.BeginChangeCheck();

        // Scene Setup section
        showSceneSetup = EditorGUILayout.Foldout(showSceneSetup, "Scene Setup", true);
        if (showSceneSetup)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(busObject, new GUIContent("Vehicle Object"));
            EditorGUILayout.PropertyField(actorPositions, new GUIContent("Actor Positions"));
            EditorGUILayout.PropertyField(cutsceneActors, new GUIContent("Cutscene Actors"));
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }

        // Visibility section
        showVisibility = EditorGUILayout.Foldout(showVisibility, "Visibility", true);
        if (showVisibility)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(cutsceneProps, new GUIContent("Cutscene Props"));
            EditorGUILayout.PropertyField(objectsToHideCameraClip, new GUIContent("Hide Camera Clip Objects"));
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }

        // Camera & Vehicle section
        showCameraVehicle = EditorGUILayout.Foldout(showCameraVehicle, "Camera & Vehicle", true);
        if (showCameraVehicle)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(endingCameraIndex, new GUIContent("Ending Camera Index"));
            EditorGUILayout.PropertyField(busBoardingPoint, new GUIContent("Vehicle Boarding Point"));
            EditorGUILayout.PropertyField(dollyCamDelay, new GUIContent("Dolly Camera Delay (s)"));
            EditorGUILayout.PropertyField(dollyDuration, new GUIContent("Dolly Duration (s)"));
            EditorGUILayout.PropertyField(cutsceneTimeout, new GUIContent("Cutscene Timeout (s)"));
            EditorGUILayout.PropertyField(busPassengerManager, new GUIContent("Passenger Manager"));
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }

        // Events section
        showEvents = EditorGUILayout.Foldout(showEvents, "Events", true);
        if (showEvents)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(onEndingCutsceneEnd, new GUIContent("On Cutscene End"));
            EditorGUI.indentLevel--;
        }

        if (EditorGUI.EndChangeCheck())
        {
            serializedObject.ApplyModifiedProperties();
        }
    }
}
