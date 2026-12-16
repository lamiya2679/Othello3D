using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Procedurally builds the playable-scene environment for Othello 3D.
/// Attach to an empty GameObject, then use the component context menu:
/// "Build Othello 3D Environment".
/// Visual geometry only. Rules, selection, highlighting, animation and AI come later.
/// </summary>
[DisallowMultipleComponent]
public class OthelloEnvironmentBuilder : MonoBehaviour
{
    [Header("Environment dimensions")]
    [Min(15f)] public float roomSize = 32f;
    [Min(6f)] public float wallHeight = 9f;
    [Min(0.5f)] public float cellSize = 1f;

    [Header("Visual options")]
    public bool createInitialFourDiscs = true;
    public bool createDecorativePillars = true;
    public bool createCameraAndLighting = true;

    [Header("Interaction")]
    [Tooltip("Layer for the 64 clickable tiles. Create it in Project Settings > Tags and Layers.")]
    public string boardLayerName = "Board";

    private const string GeneratedRootName = "OthelloGeneratedEnvironment";
    private const string MaterialFolder = "Assets/Othello/Materials";

    private const float TableTopY = 1.65f;
    private const float FrameThickness = 0.24f;
    private const float BorderThickness = 0.04f;
    private const float InsetThickness = 0.04f;
    private const float TileThickness = 0.07f;
    private const float DiscHalfThickness = 0.04f;
    private const float DiscDiameterRatio = 0.82f;

    private static float FrameBottomY => TableTopY;
    private static float BorderBottomY => FrameBottomY + FrameThickness;
    private static float InsetBottomY => BorderBottomY + BorderThickness;
    private static float TileBottomY => InsetBottomY + InsetThickness;
    public static float TileTopY => TileBottomY + TileThickness;

    private static readonly Color Emerald = new Color(0.025f, 0.16f, 0.12f);
    private static readonly Color DeepEmerald = new Color(0.012f, 0.075f, 0.06f);
    private static readonly Color BoardGreenA = new Color(0.055f, 0.30f, 0.20f);
    private static readonly Color BoardGreenB = new Color(0.045f, 0.265f, 0.18f);
    private static readonly Color Walnut = new Color(0.20f, 0.095f, 0.045f);
    private static readonly Color WalnutLight = new Color(0.34f, 0.17f, 0.075f);
    private static readonly Color Gold = new Color(0.72f, 0.49f, 0.16f);
    private static readonly Color Ivory = new Color(0.92f, 0.89f, 0.78f);
    private static readonly Color Obsidian = new Color(0.025f, 0.03f, 0.04f);

    private Transform generatedRoot;

    public Vector3 CellToWorld(int row, int col, float y)
    {
        return new Vector3((col - 3.5f) * cellSize, y, (3.5f - row) * cellSize);
    }

    public static string CellName(int row, int col)
    {
        return "abcdefgh"[col].ToString() + (row + 1);
    }

    [ContextMenu("Build Othello 3D Environment")]
    public void BuildEnvironment()
    {
        RemovePreviousBuild();
        GameObject rootObject = new GameObject(GeneratedRootName);
        generatedRoot = rootObject.transform;
        generatedRoot.SetParent(transform, false);

        Material floorMat = GetMaterial("MAT_Floor_Stone", new Color(0.055f, 0.065f, 0.07f), 0.12f, 0.32f);
        Material wallMat = GetMaterial("MAT_Wall_Emerald", Emerald, 0.22f, 0.42f);
        Material wallInsetMat = GetMaterial("MAT_Wall_Inset", DeepEmerald, 0.18f, 0.35f);
        Material walnutMat = GetMaterial("MAT_Walnut", Walnut, 0.12f, 0.38f);
        Material walnutTopMat = GetMaterial("MAT_Walnut_Top", WalnutLight, 0.18f, 0.42f);
        Material goldMat = GetMaterial("MAT_Brushed_Gold", Gold, 0.72f, 0.72f);
        Material boardAMat = GetMaterial("MAT_Board_Green_A", BoardGreenA, 0.08f, 0.3f);
        Material boardBMat = GetMaterial("MAT_Board_Green_B", BoardGreenB, 0.08f, 0.3f);
        Material blackDiscMat = GetMaterial("MAT_Disc_Obsidian", Obsidian, 0.48f, 0.82f);
        Material whiteDiscMat = GetMaterial("MAT_Disc_Ivory", Ivory, 0.2f, 0.68f);

        BuildRoom(floorMat, wallMat, wallInsetMat, goldMat);
        BuildStrategyTable(walnutMat, walnutTopMat, goldMat);
        BuildBoard(boardAMat, boardBMat, walnutMat, goldMat, blackDiscMat, whiteDiscMat);
        if (createDecorativePillars)
            BuildPillars(wallMat, goldMat);
        if (createCameraAndLighting)
            BuildCameraAndLighting();

#if UNITY_EDITOR
        if (!Application.isPlaying)
            Undo.RegisterCreatedObjectUndo(rootObject, "Build Othello 3D Environment");
#endif
        Debug.Log("Othello 3D environment created. Next: check the Game view and save the scene.");
    }

    private void RemovePreviousBuild()
    {
        Transform old = transform.Find(GeneratedRootName);
        if (old == null) return;
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            Undo.DestroyObjectImmediate(old.gameObject);
            return;
        }
#endif
        Destroy(old.gameObject);
    }

    private void BuildRoom(Material floorMat, Material wallMat, Material insetMat, Material goldMat)
    {
        float half = roomSize * 0.5f;
        CreatePrimitive("Room_Floor", PrimitiveType.Cube, new Vector3(0f, -0.2f, 0f),
            new Vector3(roomSize, 0.4f, roomSize), floorMat);

        CreatePrimitive("Wall_Back", PrimitiveType.Cube, new Vector3(0f, wallHeight * 0.5f, half),
            new Vector3(roomSize, wallHeight, 0.5f), wallMat);
        CreatePrimitive("Wall_Left", PrimitiveType.Cube, new Vector3(-half, wallHeight * 0.5f, 0f),
            new Vector3(0.5f, wallHeight, roomSize), wallMat);
        CreatePrimitive("Wall_Right", PrimitiveType.Cube, new Vector3(half, wallHeight * 0.5f, 0f),
            new Vector3(0.5f, wallHeight, roomSize), wallMat);
        CreatePrimitive("Wall_Front_Low", PrimitiveType.Cube, new Vector3(0f, 1.3f, -half),
            new Vector3(roomSize, 2.6f, 0.5f), wallMat);

        for (int i = -3; i <= 3; i++)
        {
            float x = i * 3.7f;
            CreatePrimitive("BackWall_Inset_" + i, PrimitiveType.Cube,
                new Vector3(x, 4.8f, half - 0.29f), new Vector3(2.55f, 5.0f, 0.08f), insetMat);
            CreatePrimitive("BackWall_GoldLine_" + i, PrimitiveType.Cube,
                new Vector3(x - 1.3f, 4.8f, half - 0.29f), new Vector3(0.055f, 5.0f, 0.1f), goldMat);
        }

        CreatePrimitive("BackWall_Gold_Band", PrimitiveType.Cube,
            new Vector3(0f, 1.8f, half - 0.29f), new Vector3(roomSize - 1f, 0.10f, 0.08f), goldMat);
        CreatePrimitive("BackWall_Crown_Band", PrimitiveType.Cube,
            new Vector3(0f, wallHeight - 0.25f, half - 0.29f), new Vector3(roomSize - 1f, 0.12f, 0.08f), goldMat);
    }

    private void BuildStrategyTable(Material legMat, Material topMat, Material goldMat)
    {
        const float tableWidth = 12.2f;
        const float topThickness = 0.55f;
        float topBottomY = TableTopY - topThickness;

        CreatePrimitive("Table_Main_Top", PrimitiveType.Cube,
            new Vector3(0f, TableTopY - topThickness * 0.5f, 0f),
            new Vector3(tableWidth, topThickness, tableWidth), topMat);

        float trimY = TableTopY - 0.10f;
        float edge = tableWidth * 0.5f + 0.04f;
        CreatePrimitive("Table_Trim_Front", PrimitiveType.Cube,
            new Vector3(0f, trimY, -edge), new Vector3(tableWidth + 0.16f, 0.10f, 0.08f), goldMat);
        CreatePrimitive("Table_Trim_Back", PrimitiveType.Cube,
            new Vector3(0f, trimY, edge), new Vector3(tableWidth + 0.16f, 0.10f, 0.08f), goldMat);
        CreatePrimitive("Table_Trim_Left", PrimitiveType.Cube,
            new Vector3(-edge, trimY, 0f), new Vector3(0.08f, 0.10f, tableWidth), goldMat);
        CreatePrimitive("Table_Trim_Right", PrimitiveType.Cube,
            new Vector3(edge, trimY, 0f), new Vector3(0.08f, 0.10f, tableWidth), goldMat);

        const float footHeight = 0.24f;
        float legHeight = topBottomY - footHeight;
        float legCentreY = footHeight + legHeight * 0.5f;
        const float legOffset = 5.15f;
        float[] signs = { -1f, 1f };
        int n = 1;
        foreach (float sx in signs)
        {
            foreach (float sz in signs)
            {
                float x = sx * legOffset, z = sz * legOffset;
                CreatePrimitive("Table_Leg_" + n, PrimitiveType.Cube, new Vector3(x, legCentreY, z),
                    new Vector3(0.85f, legHeight, 0.85f), legMat);
                CreatePrimitive("Table_Leg_Foot_" + n, PrimitiveType.Cube, new Vector3(x, footHeight * 0.5f, z),
                    new Vector3(1.05f, footHeight, 1.05f), goldMat);
                n++;
            }
        }
    }

    private void BuildBoard(Material boardAMat, Material boardBMat, Material frameMat,
        Material goldMat, Material blackDiscMat, Material whiteDiscMat)
    {
        float boardWidth = cellSize * 8f;

        CreatePrimitive("Board_Frame_Base", PrimitiveType.Cube,
            new Vector3(0f, FrameBottomY + FrameThickness * 0.5f, 0f),
            new Vector3(boardWidth + 1.1f, FrameThickness, boardWidth + 1.1f), frameMat);
        CreatePrimitive("Board_Gold_Border", PrimitiveType.Cube,
            new Vector3(0f, BorderBottomY + BorderThickness * 0.5f, 0f),
            new Vector3(boardWidth + 0.6f, BorderThickness, boardWidth + 0.6f), goldMat);
        CreatePrimitive("Board_Inset_Surface", PrimitiveType.Cube,
            new Vector3(0f, InsetBottomY + InsetThickness * 0.5f, 0f),
            new Vector3(boardWidth + 0.10f, InsetThickness, boardWidth + 0.10f), frameMat);

        int boardLayer = LayerMask.NameToLayer(boardLayerName);
        if (boardLayer < 0)
            Debug.LogWarning("Layer '" + boardLayerName + "' not found. Tiles stay on the Default layer.");
        Transform tiles = new GameObject("Board_Tiles").transform;
        tiles.SetParent(generatedRoot, false);
        float tileSize = cellSize * 0.975f;
        float tileCentreY = TileBottomY + TileThickness * 0.5f;
        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                Material tileMat = ((row + col) % 2 == 0) ? boardAMat : boardBMat;
                GameObject tile = CreatePrimitive("Tile_" + CellName(row, col), PrimitiveType.Cube,
                    CellToWorld(row, col, tileCentreY), new Vector3(tileSize, TileThickness, tileSize),
                    tileMat, keepCollider: true, parent: tiles);
                if (boardLayer >= 0) tile.layer = boardLayer;
            }
        }

        float p = 2f * cellSize;
        Vector3[] stars =
        {
            new Vector3(-p, 0f, -p), new Vector3(p, 0f, -p),
            new Vector3(-p, 0f, p), new Vector3(p, 0f, p)
        };
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].y = TileTopY + 0.004f;
            CreatePrimitive("Board_Star_Point_" + (i + 1), PrimitiveType.Cylinder, stars[i],
                new Vector3(0.11f * cellSize, 0.004f, 0.11f * cellSize), goldMat);
        }

        if (createInitialFourDiscs)
        {
            CreateDisc(3, 3, false, blackDiscMat, whiteDiscMat);  // d4 white
            CreateDisc(3, 4, true, blackDiscMat, whiteDiscMat);   // e4 black
            CreateDisc(4, 3, true, blackDiscMat, whiteDiscMat);   // d5 black
            CreateDisc(4, 4, false, blackDiscMat, whiteDiscMat);  // e5 white
        }
    }

    private void BuildPillars(Material wallMat, Material goldMat)
    {
        float half = roomSize * 0.5f - 1.0f;
        float[] signs = { -1f, 1f };
        int n = 1;
        foreach (float sx in signs)
        {
            foreach (float sz in signs)
            {
                float x = sx * half, z = sz * half;
                CreatePrimitive("Room_Pillar_" + n, PrimitiveType.Cube, new Vector3(x, wallHeight * 0.5f, z),
                    new Vector3(0.8f, wallHeight, 0.8f), wallMat);
                CreatePrimitive("Room_Pillar_Cap_" + n, PrimitiveType.Cube, new Vector3(x, wallHeight - 0.22f, z),
                    new Vector3(1.05f, 0.18f, 1.05f), goldMat);
                CreatePrimitive("Room_Pillar_Base_" + n, PrimitiveType.Cube, new Vector3(x, 0.18f, z),
                    new Vector3(1.05f, 0.36f, 1.05f), goldMat);
                n++;
            }
        }
    }

    private void BuildCameraAndLighting()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject cameraObject = new GameObject("Othello_Main_Camera");
            cameraObject.transform.SetParent(generatedRoot, false);
            cam = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
        }
        cam.transform.position = new Vector3(0f, 12.5f, -11.5f);
        cam.transform.LookAt(new Vector3(0f, TileTopY, 0.4f));
        cam.fieldOfView = 40f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 120f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.018f, 0.028f, 0.03f);

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.20f, 0.25f, 0.23f);
        RenderSettings.ambientEquatorColor = new Color(0.09f, 0.12f, 0.11f);
        RenderSettings.ambientGroundColor = new Color(0.035f, 0.04f, 0.04f);

        GameObject keyLightObject = new GameObject("Light_Key_Directional");
        keyLightObject.transform.SetParent(generatedRoot, false);
        keyLightObject.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
        Light keyLight = keyLightObject.AddComponent<Light>();
        keyLight.type = LightType.Directional;
        keyLight.intensity = 0.9f;
        keyLight.color = new Color(1f, 0.90f, 0.76f);
        keyLight.shadows = LightShadows.Soft;

        CreateSpotlight("Light_Board_Key", new Vector3(0f, 9f, -1.5f), new Vector3(0f, TileTopY, 0f),
            3.0f, 16f, 60f, new Color(1f, 0.88f, 0.70f), LightShadows.Soft);
        CreateSpotlight("Light_Board_Fill", new Vector3(-5f, 7f, -5f), new Vector3(0f, TileTopY, 0f),
            1.2f, 15f, 65f, new Color(0.62f, 0.82f, 0.76f), LightShadows.None);
        CreateSpotlight("Light_Back_Ambient", new Vector3(0f, 7f, 11f), new Vector3(0f, 1f, 0f),
            1.5f, 18f, 75f, new Color(0.45f, 0.75f, 0.62f), LightShadows.None);
    }

    private void CreateSpotlight(string objectName, Vector3 position, Vector3 target,
        float intensity, float range, float angle, Color color, LightShadows shadows)
    {
        GameObject lightObject = new GameObject(objectName);
        lightObject.transform.SetParent(generatedRoot, false);
        lightObject.transform.localPosition = position;
        lightObject.transform.LookAt(generatedRoot.TransformPoint(target));
        Light lightComponent = lightObject.AddComponent<Light>();
        lightComponent.type = LightType.Spot;
        lightComponent.intensity = intensity;
        lightComponent.range = range;
        lightComponent.spotAngle = angle;
        lightComponent.color = color;
        lightComponent.shadows = shadows;
    }

    private GameObject CreateDisc(int row, int col, bool blackUp, Material blackMat, Material whiteMat)
    {
        GameObject disc = new GameObject("Disc_" + CellName(row, col));
        disc.transform.SetParent(generatedRoot, false);
        disc.transform.localPosition = CellToWorld(row, col, TileTopY + DiscHalfThickness);
        float d = cellSize * DiscDiameterRatio;
        Vector3 halfScale = new Vector3(d, DiscHalfThickness * 0.5f, d);
        CreatePrimitive("Half_Black", PrimitiveType.Cylinder, new Vector3(0f, DiscHalfThickness * 0.5f, 0f),
            halfScale, blackMat, parent: disc.transform);
        CreatePrimitive("Half_White", PrimitiveType.Cylinder, new Vector3(0f, -DiscHalfThickness * 0.5f, 0f),
            halfScale, whiteMat, parent: disc.transform);
        disc.transform.localRotation = blackUp ? Quaternion.identity : Quaternion.Euler(180f, 0f, 0f);
        return disc;
    }

    private GameObject CreatePrimitive(string objectName, PrimitiveType type, Vector3 localPosition,
        Vector3 localScale, Material material, bool keepCollider = false, Transform parent = null)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = objectName;
        obj.transform.SetParent(parent != null ? parent : generatedRoot, false);
        obj.transform.localPosition = localPosition;
        obj.transform.localScale = localScale;
        Renderer rend = obj.GetComponent<Renderer>();
        if (rend != null)
            rend.sharedMaterial = material;
        if (!keepCollider)
        {
            Collider col = obj.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
        }
        return obj;
    }

    private Material GetMaterial(string materialName, Color color, float metallic, float smoothness)
    {
#if UNITY_EDITOR
        string path = MaterialFolder + "/" + materialName + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
            return existing;
#endif
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader) { name = materialName };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            EnsureFolder(MaterialFolder);
            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
        }
#endif
        return mat;
    }

#if UNITY_EDITOR
    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parentFolder = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parentFolder);
        AssetDatabase.CreateFolder(parentFolder, System.IO.Path.GetFileName(folder));
    }
#endif
}
