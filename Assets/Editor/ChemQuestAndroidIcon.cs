using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

public static class ChemQuestAndroidIcon
{
    private const string AssetFolder = "Assets/ChemQuestAppIcon/";

    [MenuItem("Tools/ChemQuest/Set Android App Icon")]
    public static void Apply()
    {
        var background = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetFolder + "Background.png");
        var foreground = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetFolder + "Foreground.png");
        if (background == null || foreground == null)
        {
            Debug.LogError("ChemQuest icon files could not be loaded from " + AssetFolder);
            return;
        }

        SetIcons(AndroidPlatformIconKind.Adaptive, background, foreground);
        AssetDatabase.SaveAssets();
        Debug.Log("ChemQuest Android app icon applied. Build a new APK to include it.");
    }

    private static void SetIcons(PlatformIconKind kind, params Texture2D[] textures)
    {
        var slots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
        foreach (var slot in slots)
            slot.SetTextures(textures);
        PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, slots);
    }
}
