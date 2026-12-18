using UnityEngine;
using UnityEditor;
using System.Linq;
using LevelDirectorSystem;

namespace LevelDirectorSystem.CustomEditors
{
    /// <summary>
    /// Editor window to help migrate from legacy LevelDirector to V2 system.
    /// Provides analysis of existing scenes and guidance for migration.
    /// </summary>
    public class MigrationHelper : EditorWindow
    {
        [MenuItem("Tools/Level Director/Migration Helper")]
        public static void ShowWindow()
        {
            GetWindow<MigrationHelper>("Level Director Migration");
        }

        private Vector2 scrollPosition;
        private bool showAnalysis = true;
        private bool showGuidance = true;

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Level Director Migration Helper", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            // Analysis Section
            showAnalysis = EditorGUILayout.Foldout(showAnalysis, "Project Analysis", true);
            if (showAnalysis)
            {
                DrawAnalysisSection();
            }

            EditorGUILayout.Space();

            // Guidance Section
            showGuidance = EditorGUILayout.Foldout(showGuidance, "Migration Guidance", true);
            if (showGuidance)
            {
                DrawGuidanceSection();
            }

            EditorGUILayout.Space();

            // Quick Actions
            EditorGUILayout.LabelField("Quick Actions", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            if (GUILayout.Button("Open Documentation"))
            {
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<TextAsset>(
                    "Assets/Scripts/V2LevelDirectorSystem/README.md");
            }

            if (GUILayout.Button("Open SceneData Examples"))
            {
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<MonoScript>(
                    "Assets/Scripts/V2LevelDirectorSystem/Examples/SceneDataExamples.cs");
            }

            EditorGUILayout.Space();

            // Create Assets
            EditorGUILayout.LabelField("Create Assets", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            if (GUILayout.Button("Create LevelDirectorConfig"))
            {
                CreateLevelDirectorConfig();
            }

            if (GUILayout.Button("Create SceneDataSO"))
            {
                CreateSceneDataSO();
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawAnalysisSection()
        {
            EditorGUILayout.HelpBox(
                "This section analyzes your project for legacy LevelDirector components.",
                MessageType.Info);

            EditorGUILayout.Space();

            // Find LevelDirector components
            var levelDirectors = Object.FindObjectsOfType<LevelDirector>();
            var legacyDirectors = Object.FindObjectsOfType<LevelDirectors>();
            var level1Directors = Object.FindObjectsOfType<Level1Director>();

            // Find V2 components
            var sceneSequencers = Object.FindObjectsOfType<SceneSequencer>();

            EditorGUILayout.LabelField("Legacy Components Found:", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"  LevelDirector.cs: {levelDirectors.Length}");
            EditorGUILayout.LabelField($"  LevelDirectors.cs: {legacyDirectors.Length}");
            EditorGUILayout.LabelField($"  Level1Director.cs: {level1Directors.Length}");

            EditorGUILayout.Space();

            EditorGUILayout.LabelField("V2 Components Found:", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"  SceneSequencer: {sceneSequencers.Length}");

            EditorGUILayout.Space();

            // Check for LevelDirectorConfig
            var configs = Resources.LoadAll<LevelDirectorConfig>("");
            EditorGUILayout.LabelField($"LevelDirectorConfig in Resources: {configs.Length}");

            if (configs.Length == 0)
            {
                EditorGUILayout.HelpBox(
                    "No LevelDirectorConfig found in Resources folder. Click 'Create LevelDirectorConfig' to create one.",
                    MessageType.Warning);
            }

            EditorGUILayout.Space();

            // Check for SceneDataSO assets
            var sceneDataAssets = AssetDatabase.FindAssets("t:SceneDataSO");
            EditorGUILayout.LabelField($"SceneDataSO Assets: {sceneDataAssets.Length}");

            if (sceneDataAssets.Length == 0)
            {
                EditorGUILayout.HelpBox(
                    "No SceneDataSO assets found. Click 'Create SceneDataSO' to create one.",
                    MessageType.Warning);
            }

            EditorGUILayout.Space();

            // Recommendations
            EditorGUILayout.LabelField("Recommendations:", EditorStyles.boldLabel);

            if (levelDirectors.Length > 0)
            {
                EditorGUILayout.HelpBox(
                    $"Found {levelDirectors.Length} LevelDirector instances. These should be migrated to SceneSequencer.",
                    MessageType.Warning);
            }

            if (level1Directors.Length > 0)
            {
                EditorGUILayout.HelpBox(
                    $"Found {level1Directors.Length} Level1Director instances. The branching logic should be migrated to SceneBranch in SceneDataSO.",
                    MessageType.Warning);
            }

            if (sceneSequencers.Length == 0 && levelDirectors.Length > 0)
            {
                EditorGUILayout.HelpBox(
                    "No SceneSequencer instances found. Add SceneSequencer to replace LevelDirector.",
                    MessageType.Warning);
            }
        }

        private void DrawGuidanceSection()
        {
            EditorGUILayout.LabelField("Migration Steps:", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            DrawStep(1, "Create LevelDirectorConfig", "Right-click > Create > Game > Level Director Config");
            DrawStep(2, "Create SceneDataSO Assets", "Right-click > Create > Game > Level Director > Scene Data");
            DrawStep(3, "Migrate Seat Assignments", "Copy SeatAssignment data to SeatAssignmentData in SceneDataSO");
            DrawStep(4, "Migrate Movement Assignments", "Copy MovementAssignment data to MovementAssignmentData in SceneDataSO");
            DrawStep(5, "Migrate Scene Events", "Copy SceneEvent data to SceneEventData in SceneDataSO");
            DrawStep(6, "Migrate Branching Logic", "Replace hardcoded if-else with SceneBranch in SceneDataSO");
            DrawStep(7, "Setup SceneSequencer", "Add component and assign SceneDataSO assets");
            DrawStep(8, "Test and Validate", "Use context menu validation tools");
            DrawStep(9, "Deprecate Legacy Files", "Move old files to Legacy/ folder");

            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Key Differences:", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Legacy LevelDirector:");
            EditorGUILayout.LabelField("  • Monolithic class (1200+ lines)");
            EditorGUILayout.LabelField("  • Hardcoded values (scale, rotation)");
            EditorGUILayout.LabelField("  • Hardcoded branching (if-else chains)");
            EditorGUILayout.LabelField("  • Difficult to test components");

            EditorGUILayout.Space();

            EditorGUILayout.LabelField("V2 System:");
            EditorGUILayout.LabelField("  • Component-based architecture");
            EditorGUILayout.LabelField("  • Configurable via LevelDirectorConfig");
            EditorGUILayout.LabelField("  • Data-driven branching (SceneBranch)");
            EditorGUILayout.LabelField("  • Testable, reusable components");
        }

        private void DrawStep(int number, string title, string description)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"{number}.", GUILayout.Width(30));
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField($"   {description}", EditorStyles.label);
            EditorGUILayout.Space();
        }

        private void CreateLevelDirectorConfig()
        {
            string path = EditorUtility.SaveFilePanelInProject(
                "Create LevelDirectorConfig",
                "LevelDirectorConfig",
                "asset",
                "Choose location for LevelDirectorConfig");

            if (!string.IsNullOrEmpty(path))
            {
                LevelDirectorConfig config = ScriptableObject.CreateInstance<LevelDirectorConfig>();
                AssetDatabase.CreateAsset(config, path);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Selection.activeObject = config;
                EditorGUIUtility.PingObject(config);
            }
        }

        private void CreateSceneDataSO()
        {
            string path = EditorUtility.SaveFilePanelInProject(
                "Create SceneDataSO",
                "NewSceneData",
                "asset",
                "Choose location for SceneDataSO");

            if (!string.IsNullOrEmpty(path))
            {
                SceneDataSO sceneData = ScriptableObject.CreateInstance<SceneDataSO>();
                AssetDatabase.CreateAsset(sceneData, path);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Selection.activeObject = sceneData;
                EditorGUIUtility.PingObject(sceneData);
            }
        }
    }
}
