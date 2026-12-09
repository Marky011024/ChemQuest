using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Persists certificate layout adjustments as editable scene objects.
// Safe to reapply outside Play Mode; never modifies certificate scores,
// player preferences, student identity, or export files.
public static class ChemQuestCertificateLayoutFix
{
    [MenuItem("Tools/ChemQuest/Certificate/Show Energy Columns in Hierarchy", true)]
    private static bool CanShowEnergyColumns()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode &&
            SceneManager.GetActiveScene().path == "Assets/Scenes/ChemQuestCertificate.unity";
    }

    [MenuItem("Tools/ChemQuest/Certificate/Show Energy Columns in Hierarchy")]
    private static void ShowEnergyColumns()
    {
        var scene = SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
        {
            var controller = root.GetComponent<ChemQuestCertificate>();
            if (controller == null) continue;

            Undo.RegisterFullObjectHierarchyUndo(controller.gameObject, "Show Certificate Energy Columns");
            controller.BuildEditableUI();
            const string tablePath = "CertificateCanvas/CertificatePage/CertificatePerformanceTable";
            var previous = controller.transform.Find(tablePath);
            if (previous != null) Undo.DestroyObjectImmediate(previous.gameObject);
            controller.EnsurePerformanceTable();
            controller.PreviewFinalCertificate();

            var table = controller.transform.Find(tablePath);
            if (table == null) return;

            Undo.RegisterCreatedObjectUndo(table.gameObject, "Show Certificate Energy Columns");
            var header = table.Find("TablePanel0/Header");
            header.Find("Heading5").name = "QuizEnergyLostHeader";
            header.Find("Heading6").name = "PuzzleEnergyLostHeader";
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = header.gameObject;
            EditorGUIUtility.PingObject(header.gameObject);
            return;
        }

        Debug.LogWarning("ChemQuest: No certificate controller was found in the open scene.");
    }

    [MenuItem("Tools/ChemQuest/Certificate/Fix Certificate UI Layout")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Stop Play Mode",
                "Please stop Play Mode before saving the certificate layout.", "OK");
            return;
        }
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "ChemQuestCertificate")
        {
            EditorUtility.DisplayDialog("Open Certificate Scene",
                "Open Assets/Scenes/ChemQuestCertificate.unity first.", "OK");
            return;
        }
        var controller = Object.FindFirstObjectByType<ChemQuestCertificate>();
        if (controller == null)
        {
            EditorUtility.DisplayDialog("Missing Certificate Controller",
                "Could not find the ChemQuestCertificate component in the scene.", "OK");
            return;
        }
        Undo.RegisterFullObjectHierarchyUndo(controller.gameObject, "Polish Certificate Layout");
        controller.BuildEditableUI();
        controller.ApplyGameCertificateDesign();
        controller.EnsurePerformanceTable();
        controller.EnsureLockedUI();
        controller.PreviewFinalCertificate();
        var assessment = controller.GetComponent<ChemQuestAssessmentGate>();
        if (assessment == null) assessment = controller.gameObject.AddComponent<ChemQuestAssessmentGate>();
        assessment.BuildResultsTemplate();
        EditorUtility.SetDirty(assessment);
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("CHEMQUEST certificate: transcript, footer and metadata layout saved in scene hierarchy.");
        EditorUtility.DisplayDialog("Certificate Layout Saved",
            "The certificate layout and editable Test Results canvas have been saved. Press Play to verify before exporting PNG/PDF.", "OK");
    }
}
