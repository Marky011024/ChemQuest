using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public static class ChemQuestLevelSelectButtons
{
    private static readonly Color LabelColor = new Color32(255, 246, 224, 255);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Apply(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Apply(scene);
    }

    private static int Apply(Scene scene, bool recordUndo = false)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            return 0;

        bool stageSelect = scene.name == "StageSelection";
        bool levelSelect = scene.name.Length == "Stage1LevelSelection".Length &&
            scene.name.StartsWith("Stage", System.StringComparison.Ordinal) &&
            scene.name[5] >= '1' && scene.name[5] <= '5' &&
            scene.name.EndsWith("LevelSelection", System.StringComparison.Ordinal);
        if (!stageSelect && !levelSelect)
            return 0;

        var sprite = levelSelect ? Resources.Load<Sprite>("ChemQuestMenuButton") : null;
        string prefix = stageSelect ? "Stage" : "Level";

        int updated = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                int index = button.name.Length == (prefix + "1SelectButton").Length
                    ? button.name[prefix.Length] - '0'
                    : 0;
                if (index < 1 || index > (stageSelect ? 5 : 3) ||
                    button.name != prefix + index + "SelectButton")
                    continue;

                var label = button.GetComponentInChildren<TMP_Text>(true);
#if UNITY_EDITOR
                if (recordUndo && label != null)
                {
                    Undo.RecordObject(label, "Preview Selection Lock");
                    bool unlocked = stageSelect ? ChemQuestStudentProgress.IsStageUnlocked(index) :
                        index == 1 || PlayerPrefs.GetInt(scene.name.Substring(0, 6) +
                            "Level" + (index - 1) + "Completed", 0) == 1;
                    label.text = unlocked ? "SELECT" : "LOCKED";
                    PrefabUtility.RecordPrefabInstancePropertyModifications(label);
                }
#endif
                if (sprite != null && button.TryGetComponent<Image>(out var image))
                {
#if UNITY_EDITOR
                    if (recordUndo)
                        Undo.RecordObject(image, "Style Level Select Button");
#endif
                    image.sprite = sprite;
                    image.type = Image.Type.Sliced;
                    image.color = Color.white;
                    if (label != null)
                        label.color = LabelColor;
#if UNITY_EDITOR
                    if (recordUndo)
                        PrefabUtility.RecordPrefabInstancePropertyModifications(image);
#endif
                }

                if (label != null)
                    ChemQuestSelectionLockIcon.Install(button, label, recordUndo);

                updated++;
            }
        }

        return updated;
    }

#if UNITY_EDITOR
    public static int SaveSelectionDesign(Scene scene) => Apply(scene, recordUndo: true);

    [MenuItem("ChemQuest/Apply Selection Button Design", true)]
    private static bool CanStyleOpenScene()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    [MenuItem("ChemQuest/Apply Selection Button Design")]
    private static void StyleOpenScene()
    {
        var scene = SceneManager.GetActiveScene();
        int updated = Apply(scene, recordUndo: true);
        if (updated == 0)
        {
            Debug.LogWarning("Open Stage Selection or one of the five Level Selection scenes.");
            return;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Updated {updated} selection buttons in {scene.name}. Save the scene to keep the changes.");
    }
#endif
}
