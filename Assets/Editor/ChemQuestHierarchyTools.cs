using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ChemQuestHierarchyTools
{
    [MenuItem("Tools/ChemQuest/Hierarchy/Save Updated UI in All Scenes")]
    private static void SaveAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (Resources.Load<Sprite>("ChemQuestRoundedPanel") == null)
        {
            Debug.LogWarning("ChemQuest: Wait for the rounded panel sprite to import before saving the UI.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) return;

        var previous = SceneManager.GetActiveScene();
        int saved = 0;
        var skipped = new List<string>();
        try
        {
            foreach (string name in SceneNames())
            {
                string path = $"Assets/Scenes/{name}.unity";
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                {
                    skipped.Add(name);
                    continue;
                }

                var scene = SceneManager.GetSceneByPath(path);
                bool wasOpen = scene.IsValid() && scene.isLoaded;
                if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    SceneManager.SetActiveScene(scene);
                    if (!BuildSceneUI(scene))
                    {
                        skipped.Add(name);
                        continue;
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (EditorSceneManager.SaveScene(scene)) saved++;
                    else skipped.Add(name);
                }
                finally
                {
                    if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
        finally
        {
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
        }

        string message = $"Saved updated Hierarchy objects in {saved} scenes.";
        if (skipped.Count > 0) message += "\nSkipped: " + string.Join(", ", skipped);
        EditorUtility.DisplayDialog("ChemQuest Hierarchy", message, "OK");
    }

    private static IEnumerable<string> SceneNames()
    {
        yield return "MainMenu";
        yield return "StageSelection";
        for (int stage = 1; stage <= 5; stage++)
        {
            yield return $"Stage{stage}LevelSelection";
            for (int level = 1; level <= 3; level++)
                yield return $"Stage{stage}Level{level}";
        }
        yield return "ChemQuestCertificate";
    }

    private static bool BuildSceneUI(Scene scene)
    {
        string name = scene.name;
        if (name == "MainMenu")
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name != "MainMenuManager") continue;
                GetOrAdd<ChemQuestMainMenuExtras>(root).Build();
                GetOrAdd<ChemQuestAssessmentGate>(root).BuildResultsTemplate();
                return true;
            }
            return false;
        }

        if (name == "ChemQuestCertificate")
        {
            var certificate = FindInScene<ChemQuestCertificate>(scene);
            if (certificate == null) return false;
            certificate.BuildEditableUI();
            certificate.EnsureLockedUI();
            certificate.ApplyGameCertificateDesign();
            certificate.EnsurePerformanceTable();
            certificate.PreviewFinalCertificate();
            GetOrAdd<ChemQuestAssessmentGate>(certificate.gameObject).BuildResultsTemplate();
            return true;
        }

        if (name == "StageSelection")
            FindInScene<StageCarouselManager>(scene)?.ApplyStageSelectDesign();
        if (name.EndsWith("Selection", System.StringComparison.Ordinal))
            return ChemQuestLevelSelectButtons.SaveSelectionDesign(scene) > 0;

        if (!Regex.IsMatch(name, @"^Stage[1-5]Level[1-3]$")) return false;
        var failureView = FindInScene<ChemQuestLevelFailedView>(scene);
        if (failureView == null)
            failureView = new GameObject("ChemQuestLevelFailedView").AddComponent<ChemQuestLevelFailedView>();
        failureView.BuildEditablePopup();
        return true;
    }

    private static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var component = root.GetComponentInChildren<T>(true);
            if (component != null) return component;
        }
        return null;
    }

    private static T GetOrAdd<T>(GameObject host) where T : Component =>
        host.TryGetComponent<T>(out var component) ? component : host.AddComponent<T>();
}

public sealed class ChemQuestSavedProgressWindow : EditorWindow
{
    private Vector2 scroll;

    [MenuItem("Tools/ChemQuest/Hierarchy/View Saved Player Progress")]
    private static void Open() => GetWindow<ChemQuestSavedProgressWindow>("ChemQuest Progress");

    private void OnGUI()
    {
        EditorGUILayout.LabelField(PlayerPrefs.GetString("StudentName", "No student profile"),
            EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Pre-test", Assessment(ChemQuestAssessmentGate.PreCompleted, ChemQuestAssessmentGate.PreScore));
        EditorGUILayout.LabelField("Post-test", Assessment(ChemQuestAssessmentGate.PostCompleted, ChemQuestAssessmentGate.PostScore));
        if (GUILayout.Button("Refresh")) Repaint();

        scroll = EditorGUILayout.BeginScrollView(scroll);
        for (int stage = 1; stage <= 5; stage++)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Stage {stage}", EditorStyles.boldLabel);
            for (int level = 1; level <= 3; level++)
            {
                string key = $"Stage{stage}Level{level}";
                bool completed = PlayerPrefs.GetInt(key + "Completed") == 1;
                string score = PlayerPrefs.HasKey(key + "Score") ? $"{PlayerPrefs.GetInt(key + "Score")}%" : "—";
                EditorGUILayout.LabelField($"Level {level}", completed ? $"Completed  ·  {score}" : "Incomplete");
                if (PlayerPrefs.GetInt(key + "UnifiedScore") == 1 || PlayerPrefs.HasKey(key + "PuzzleMistakes") ||
                    PlayerPrefs.HasKey(key + "QuizQuestion1Mistakes") || PlayerPrefs.HasKey(key + "QuizQuestion2Mistakes") ||
                    PlayerPrefs.HasKey(key + "LevelRetries"))
                {
                    EditorGUILayout.LabelField($"Puzzle {PlayerPrefs.GetInt(key + "PuzzleMistakes")}   " +
                        $"Q1 {PlayerPrefs.GetInt(key + "QuizQuestion1Mistakes")}   " +
                        $"Q2 {PlayerPrefs.GetInt(key + "QuizQuestion2Mistakes")}   " +
                        $"Level retries {PlayerPrefs.GetInt(key + "LevelRetries")}", EditorStyles.miniLabel);
                }
            }
        }
        EditorGUILayout.EndScrollView();
    }

    private static string Assessment(bool done, string key) =>
        done ? $"{PlayerPrefs.GetInt(key)}/{ChemQuestAssessmentGate.ItemCount}" : "Pending";
}
