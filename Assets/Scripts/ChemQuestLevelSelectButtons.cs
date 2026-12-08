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
    private static readonly string[] ButtonNames =
    {
        "Level1SelectButton",
        "Level2SelectButton",
        "Level3SelectButton"
    };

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
        if (!scene.IsValid() || !scene.isLoaded || scene.name.Length != "Stage1LevelSelection".Length ||
            !scene.name.StartsWith("Stage", System.StringComparison.Ordinal) ||
            scene.name[5] < '1' || scene.name[5] > '5' ||
            !scene.name.EndsWith("LevelSelection", System.StringComparison.Ordinal))
            return 0;

        var sprite = Resources.Load<Sprite>("ChemQuestMenuButton");
        if (sprite == null)
            return 0;

        int updated = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                if (System.Array.IndexOf(ButtonNames, button.name) < 0 ||
                    !button.TryGetComponent<Image>(out var image))
                    continue;

                var label = button.GetComponentInChildren<TMP_Text>(true);
#if UNITY_EDITOR
                if (recordUndo)
                {
                    Undo.RecordObject(image, "Style Level Select Button");
                    if (label != null)
                        Undo.RecordObject(label, "Style Level Select Label");
                }
#endif
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
                if (label != null)
                    label.color = LabelColor;

#if UNITY_EDITOR
                if (recordUndo)
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(image);
                    if (label != null)
                        PrefabUtility.RecordPrefabInstancePropertyModifications(label);
                }
#endif
                updated++;
            }
        }

        return updated;
    }

#if UNITY_EDITOR
    [MenuItem("ChemQuest/Style Level Select Buttons", true)]
    private static bool CanStyleOpenScene()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    [MenuItem("ChemQuest/Style Level Select Buttons")]
    private static void StyleOpenScene()
    {
        var scene = SceneManager.GetActiveScene();
        int updated = Apply(scene, recordUndo: true);
        if (updated == 0)
        {
            Debug.LogWarning("Open a Stage 1–5 Level Selection scene and check that ChemQuestMenuButton is imported as a Sprite.");
            return;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Styled {updated} Level Select buttons in {scene.name}. Save the scene to keep the changes.");
    }
#endif
}
