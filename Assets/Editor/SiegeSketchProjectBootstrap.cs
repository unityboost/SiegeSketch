using UnityEditor;
using UnityEngine;

public static class SiegeSketchProjectBootstrap
{
    private const string Root = "Assets/SiegeSketch";

    [MenuItem("Siege Sketch/Setup/001 - Create Project Folders")]
    public static void CreateProjectFolders()
    {
        CreateFolder("Assets", "SiegeSketch");

        // Runtime
        CreateFolder(Root, "Runtime");
        CreateFolder(Root + "/Runtime", "Core");
        CreateFolder(Root + "/Runtime", "Path");
        CreateFolder(Root + "/Runtime", "Squad");
        CreateFolder(Root + "/Runtime", "Gameplay");
        CreateFolder(Root + "/Runtime", "Feedback");
        CreateFolder(Root + "/Runtime", "Telemetry");

        // Editor tools
        CreateFolder(Root, "Editor");

        // Content
        CreateFolder(Root, "Scenes");
        CreateFolder(Root, "Prefabs");
        CreateFolder(Root, "Data");
        CreateFolder(Root, "Materials");
        CreateFolder(Root, "UI");
        CreateFolder(Root, "VFX");
        CreateFolder(Root, "Audio");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Object rootFolder = AssetDatabase.LoadAssetAtPath<Object>(Root);

        Selection.activeObject = rootFolder;
        EditorGUIUtility.PingObject(rootFolder);

        Debug.Log(
            "[Siege Sketch] Project folder structure created successfully."
        );
    }

    private static void CreateFolder(string parent, string folderName)
    {
        string fullPath = $"{parent}/{folderName}";

        if (AssetDatabase.IsValidFolder(fullPath))
            return;

        AssetDatabase.CreateFolder(parent, folderName);
    }
}