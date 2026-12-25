using UnityEngine;
using UnityEditor;

/// <summary>
/// Custom editor for Level1Director to show the boarding rules section.
/// Adds Level 1-specific controls after the base CutsceneDirector inspector.
/// </summary>
[CustomEditor(typeof(Level1Director))]
public class Level1DirectorEditor : Editor
{
    private SerializedProperty boardingOrderRules;
    private SerializedProperty sharedBoardingRuleSet;
    private SerializedProperty boolTracker;

    private bool showBoardingRules = true;

    private void OnEnable()
    {
        boardingOrderRules = serializedObject.FindProperty("boardingOrderRules");
        sharedBoardingRuleSet = serializedObject.FindProperty("sharedBoardingRuleSet");
        boolTracker = serializedObject.FindProperty("boolTracker");
    }

    public override void OnInspectorGUI()
    {
        // Draw the default inspector (which uses CutsceneDirectorEditor)
        DrawDefaultInspector();

        EditorGUILayout.Space();

        // Level 1 Boarding Rules section
        showBoardingRules = EditorGUILayout.Foldout(showBoardingRules, "Level 1 Boarding Rules", true);
        if (showBoardingRules)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(boolTracker, new GUIContent("BoolTracker (for fallback logic)"));
            EditorGUILayout.Space();

            EditorGUILayout.PropertyField(sharedBoardingRuleSet, new GUIContent("Shared Rule Set (ScriptableObject)"));

            if (sharedBoardingRuleSet.objectReferenceValue != null)
            {
                EditorGUILayout.HelpBox("Using shared rule set. Inline rules and BoolTracker fallback are ignored.", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox($"Inline Rules: {boardingOrderRules.arraySize} (first match wins; falls back to BoolTracker if none match)", MessageType.None);

                if (boardingOrderRules.arraySize > 0)
                {
                    EditorGUI.indentLevel++;
                    for (int i = 0; i < boardingOrderRules.arraySize; i++)
                    {
                        SerializedProperty ruleProp = boardingOrderRules.GetArrayElementAtIndex(i);
                        string description = ruleProp.FindPropertyRelative("description").stringValue;
                        if (string.IsNullOrEmpty(description))
                            description = "Rule " + i;

                        bool isExpanded = ruleProp.isExpanded;
                        bool expanded = EditorGUILayout.Foldout(isExpanded, $"{i}: {description}", true);
                        if (expanded != isExpanded)
                            ruleProp.isExpanded = expanded;

                        if (expanded)
                        {
                            EditorGUI.indentLevel++;
                            EditorGUILayout.PropertyField(ruleProp.FindPropertyRelative("description"));
                            EditorGUILayout.PropertyField(ruleProp.FindPropertyRelative("requiredFlags"), new GUIContent("Required Flags (must be TRUE)"));
                            EditorGUILayout.PropertyField(ruleProp.FindPropertyRelative("forbiddenFlags"), new GUIContent("Forbidden Flags (must be FALSE)"));
                            EditorGUILayout.PropertyField(ruleProp.FindPropertyRelative("orderedActors"), new GUIContent("Actor Order"));
                            EditorGUI.indentLevel--;
                        }
                    }
                    EditorGUI.indentLevel--;
                }
                else
                {
                    EditorGUILayout.HelpBox("No inline rules configured. Uses BoolTracker fallback logic.", MessageType.Info);
                }
            }
            EditorGUI.indentLevel--;
        }
    }
}
