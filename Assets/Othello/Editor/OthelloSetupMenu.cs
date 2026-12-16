#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click setup for Othello 3D.
/// Menu: Tools > Othello > Setup Scene (One Click)
/// Menu: Tools > Othello > Rebuild Environment
/// Batch: Unity.exe -batchmode -quit -projectPath <path> -executeMethod OthelloSetupMenu.SetupSceneBatch
/// Must live in a folder named "Editor".
/// </summary>
public static class OthelloSetupMenu
{
    private const string LayerName = "Board";
    private const string SceneFolder = "Assets/Othello/Scenes";
    private const string ScenePath = SceneFolder + "/Othello3D.unity";

    [MenuItem("Tools/Othello/Setup Scene (One Click)", priority = 1)]
    public static void SetupScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("Othello 3D", ScenePath + " already exists. Replace it?", "Replace", "Cancel"))
            return;

        EnsureLayer(LayerName);

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject root = new GameObject("Othello");
        OthelloEnvironmentBuilder builder = root.AddComponent<OthelloEnvironmentBuilder>();
        builder.boardLayerName = LayerName;
        builder.BuildEnvironment();
        root.AddComponent<OthelloGame>();

        EnsureFolder(SceneFolder);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        AddSceneToBuildSettings();
        Selection.activeGameObject = root;
        Debug.Log("Othello 3D scene ready: " + ScenePath + "  -  press Play or look at the Game view.");
    }

    public static void SetupSceneBatch()
    {
        EnsureLayer(LayerName);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject root = new GameObject("Othello");
        OthelloEnvironmentBuilder builder = root.AddComponent<OthelloEnvironmentBuilder>();
        builder.boardLayerName = LayerName;
        builder.BuildEnvironment();
        root.AddComponent<OthelloGame>();
        EnsureFolder(SceneFolder);
        bool saved = EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        AddSceneToBuildSettings();
        Debug.Log(saved ? "Othello 3D scene ready: " + ScenePath : "ERROR: scene could not be saved");
        CapturePreview(Path.Combine(Directory.GetCurrentDirectory(), "OthelloPreview.png"));
    }

    private static void AddSceneToBuildSettings()
    {
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            if (s.path == ScenePath) return;
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    private static void CapturePreview(string file)
    {
        Camera cam = Camera.main;
        if (cam == null) { Debug.LogWarning("No main camera; preview skipped."); return; }
        const int w = 1600, h = 900;
        RenderTexture rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = null;
        RenderTexture.active = null;
        File.WriteAllBytes(file, tex.EncodeToPNG());
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Debug.Log("Preview saved: " + file);
    }

    [MenuItem("Tools/Othello/Rebuild Environment", priority = 2)]
    public static void Rebuild()
    {
        OthelloEnvironmentBuilder builder = Object.FindAnyObjectByType<OthelloEnvironmentBuilder>();
        if (builder == null)
        {
            EditorUtility.DisplayDialog("Othello 3D", "No OthelloEnvironmentBuilder in this scene. Use 'Setup Scene (One Click)' first.", "OK");
            return;
        }
        EnsureLayer(builder.boardLayerName);
        builder.BuildEnvironment();
        if (builder.GetComponent<OthelloGame>() == null)
            builder.gameObject.AddComponent<OthelloGame>();
        EditorSceneManager.MarkSceneDirty(builder.gameObject.scene);
    }

    private static int EnsureLayer(string name)
    {
        int existing = LayerMask.NameToLayer(name);
        if (existing >= 0) return existing;

        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0)
        {
            Debug.LogError("Could not open TagManager.asset; create the '" + name + "' layer by hand.");
            return -1;
        }
        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(slot.stringValue))
            {
                slot.stringValue = name;
                tagManager.ApplyModifiedProperties();
                Debug.Log("Created layer '" + name + "' at index " + i);
                return i;
            }
        }
        Debug.LogError("All user layers are used; free one for '" + name + "'.");
        return -1;
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
#endif
