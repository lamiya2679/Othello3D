#if UNITY_EDITOR
// EmeraldArenaSetup.cs - Tools > Othello > Setup Emerald Arena (also batch: -executeMethod EmeraldArenaSetup.SetupBatch)
// Creates everything the runtime needs that must exist as assets:
//   * URP pipeline asset + Universal renderer (Forward+), assigned in Graphics settings
//   * ArenaMaterials: template URP materials (Lit / Lit emissive / transparent / Unlit / additive / particles)
//   * placeholder character animation clips on the CharacterRig bone paths + an Animator Controller
//   * "Board" and "Portrait" layers, GUI/Text Shader in Always Included Shaders
//   * the EmeraldArena scene (camera + GameManager) as the first scene in Build Settings
// It never deletes or overwrites the original Othello3D scene or its assets.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using OthelloArena;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class EmeraldArenaSetup
{
    const string Root = "Assets/Othello/EmeraldArena";
    const string ScenePath = "Assets/Othello/Scenes/EmeraldArena.unity";
    const string PipelinePath = Root + "/Rendering/EmeraldURP.asset";
    const string MaterialsPath = Root + "/ArenaMaterials.asset";
    const string ControllerPath = Root + "/Animation/ArenaCharacter.controller";

    [MenuItem("Tools/Othello/Setup Emerald Arena", priority = 0)]
    public static void SetupMenu()
    {
        string log = Setup();
        Debug.Log(log);
        EditorUtility.DisplayDialog("Emerald Strategy Arena", "Setup finished. Press Play to start the game.\n\n" + log, "OK");
    }

    public static void SetupBatch()
    {
        try
        {
            Debug.Log(Setup());
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogError("EMERALD SETUP FAILED: " + e);
            EditorApplication.Exit(5);
        }
    }

    public static string Setup()
    {
        var log = new System.Text.StringBuilder("EMERALD SETUP\n");
        Folder(Root); Folder(Root + "/Rendering"); Folder(Root + "/Materials"); Folder(Root + "/Animation");
        var pipeline = SetupPipeline(log);
        var mats = SetupMaterials(log);
        var controller = SetupAnimation(log);
        SetupLayers(log);
        AlwaysInclude("GUI/Text Shader", log);
        CopyResultsToStreamingAssets();
        SetupScene(mats, controller, log);
        AssetDatabase.SaveAssets();
        log.AppendLine("pipeline: " + (GraphicsSettings.defaultRenderPipeline != null ? GraphicsSettings.defaultRenderPipeline.name : "none"));
        log.AppendLine("EMERALD SETUP: DONE");
        return log.ToString();
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        Folder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    // ------------------------------------------------------------------ URP
    static UniversalRenderPipelineAsset SetupPipeline(System.Text.StringBuilder log)
    {
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        if (asset == null)
        {
            ScriptableRendererData data = null;
            var create = typeof(UniversalRenderPipelineAsset).GetMethod("CreateRendererAsset", BindingFlags.NonPublic | BindingFlags.Static);
            if (create != null)
            {
                var ps = create.GetParameters();
                var args = new object[ps.Length];
                args[0] = PipelinePath;
                args[1] = RendererType.UniversalRenderer;
                for (int i = 2; i < ps.Length; i++) args[i] = ps[i].HasDefaultValue ? ps[i].DefaultValue : null;
                data = create.Invoke(null, args) as ScriptableRendererData;
            }
            asset = UniversalRenderPipelineAsset.Create(data);
            AssetDatabase.CreateAsset(asset, PipelinePath);
            if (data == null) asset.LoadBuiltinRendererData();
            log.AppendLine("created URP asset " + PipelinePath);
        }
        asset.supportsHDR = true;
        asset.msaaSampleCount = 4;
        asset.renderScale = 1f;
        asset.mainLightShadowmapResolution = 4096;
        asset.shadowDistance = 30f;
        asset.shadowCascadeCount = 2;
        var so = new SerializedObject(asset);
        so.FindProperty("m_MainLightShadowsSupported").boolValue = true;
        so.FindProperty("m_SoftShadowsSupported").boolValue = true;
        so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
        so.FindProperty("m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.PerPixel;
        so.ApplyModifiedPropertiesWithoutUndo();
        asset.additionalLightsShadowmapResolution = 2048;
        asset.supportsCameraDepthTexture = true;
        var rd = asset.rendererDataList != null && asset.rendererDataList.Length > 0 ? asset.rendererDataList[0] as UniversalRendererData : null;
        if (rd != null)
        {
            rd.renderingMode = RenderingMode.ForwardPlus;
            EditorUtility.SetDirty(rd);
        }
        EditorUtility.SetDirty(asset);
        GraphicsSettings.defaultRenderPipeline = asset;
        int current = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = asset;
        }
        QualitySettings.SetQualityLevel(current, false);
        PlayerSettings.colorSpace = ColorSpace.Linear;
        log.AppendLine("URP: Forward+ " + (rd != null) + ", HDR, MSAA 4x, soft shadows; linear colour space");
        return asset;
    }

    // ------------------------------------------------------------------ materials
    static Material Mat(string name, string shader, Action<Material> setup)
    {
        string path = Root + "/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find(shader);
        if (sh == null) throw new Exception("Shader not found: " + shader + " (is URP installed?)");
        if (m == null)
        {
            m = new Material(sh) { name = name };
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = sh;
        setup(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Transparent(Material m, bool additive)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", additive ? 2f : 0f);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlendAlpha", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetShaderPassEnabled("DepthOnly", false);
        m.SetShaderPassEnabled("ShadowCaster", false);
    }

    static void Keywords(Material m)
    {
        // Let URP's own material editor finish the keyword / pass setup when it is available.
        var t = Type.GetType("UnityEditor.BaseShaderGUI, Unity.RenderPipelines.Universal.Editor");
        var mi = t?.GetMethod("SetMaterialKeywords", BindingFlags.Public | BindingFlags.Static);
        if (mi == null) return;
        var ps = mi.GetParameters();
        var args = new object[ps.Length];
        args[0] = m;
        try { mi.Invoke(null, args); } catch (Exception e) { Debug.LogWarning("SetMaterialKeywords: " + e.Message); }
    }

    static ArenaMaterials SetupMaterials(System.Text.StringBuilder log)
    {
        var am = AssetDatabase.LoadAssetAtPath<ArenaMaterials>(MaterialsPath);
        if (am == null)
        {
            am = ScriptableObject.CreateInstance<ArenaMaterials>();
            AssetDatabase.CreateAsset(am, MaterialsPath);
        }
        am.lit = Mat("Arena_Lit", "Universal Render Pipeline/Lit", m => { m.SetFloat("_Smoothness", 0.4f); Keywords(m); });
        am.litEmissive = Mat("Arena_LitEmissive", "Universal Render Pipeline/Lit", m =>
        {
            m.SetColor("_EmissionColor", Color.white);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            Keywords(m);
            m.EnableKeyword("_EMISSION");
        });
        am.litTransparent = Mat("Arena_LitTransparent", "Universal Render Pipeline/Lit", m => { Transparent(m, false); Keywords(m); });
        am.unlit = Mat("Arena_Unlit", "Universal Render Pipeline/Unlit", m => Keywords(m));
        am.unlitTransparent = Mat("Arena_UnlitTransparent", "Universal Render Pipeline/Unlit", m => { Transparent(m, false); Keywords(m); });
        am.unlitAdditive = Mat("Arena_UnlitAdditive", "Universal Render Pipeline/Unlit", m => { Transparent(m, true); Keywords(m); });
        am.particles = Mat("Arena_Particles", "Universal Render Pipeline/Particles/Unlit", m => { Transparent(m, true); Keywords(m); });
        EditorUtility.SetDirty(am);
        log.AppendLine("materials: 7 URP templates in " + Root + "/Materials");
        return am;
    }

    // ------------------------------------------------------------------ animation
    /// <summary>One key pose: euler angles per bone (degrees), optional Rig offset and mouth scale.</summary>
    class Pose
    {
        public readonly Dictionary<string, Vector3> rot = new Dictionary<string, Vector3>();
        public Vector3 rig;
        public Vector3 mouth = Vector3.one;
        public Pose R(string bone, float x, float y = 0, float z = 0) { rot[bone] = new Vector3(x, y, z); return this; }
        public Pose Up(float y) { rig = new Vector3(0, y, 0); return this; }
        public Pose Mouth(float x, float y) { mouth = new Vector3(x, y, 1); return this; }
    }

    static Pose P() => new Pose().R(CharacterRig.ShoulderL, 0, 0, -6).R(CharacterRig.ShoulderR, 0, 0, 6);

    static AnimationClip Clip(string name, bool loop, bool mouth, params (float t, Pose p)[] keys)
    {
        string path = Root + "/Animation/" + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip { name = name };
            AssetDatabase.CreateAsset(clip, path);
        }
        clip.ClearCurves();
        clip.frameRate = 30;
        foreach (string bone in CharacterRig.Rotated)
        {
            var cx = new AnimationCurve(); var cy = new AnimationCurve(); var cz = new AnimationCurve(); var cw = new AnimationCurve();
            foreach (var (t, p) in keys)
            {
                var e = p.rot.TryGetValue(bone, out var v) ? v : Vector3.zero;
                var q = Quaternion.Euler(e);
                cx.AddKey(t, q.x); cy.AddKey(t, q.y); cz.AddKey(t, q.z); cw.AddKey(t, q.w);
            }
            Smooth(cx, loop); Smooth(cy, loop); Smooth(cz, loop); Smooth(cw, loop);
            clip.SetCurve(bone, typeof(Transform), "localRotation.x", cx);
            clip.SetCurve(bone, typeof(Transform), "localRotation.y", cy);
            clip.SetCurve(bone, typeof(Transform), "localRotation.z", cz);
            clip.SetCurve(bone, typeof(Transform), "localRotation.w", cw);
        }
        var py = new AnimationCurve(); var px = new AnimationCurve(); var pz = new AnimationCurve();
        foreach (var (t, p) in keys) { px.AddKey(t, p.rig.x); py.AddKey(t, p.rig.y); pz.AddKey(t, p.rig.z); }
        Smooth(px, loop); Smooth(py, loop); Smooth(pz, loop);
        clip.SetCurve(CharacterRig.Rig, typeof(Transform), "localPosition.x", px);
        clip.SetCurve(CharacterRig.Rig, typeof(Transform), "localPosition.y", py);
        clip.SetCurve(CharacterRig.Rig, typeof(Transform), "localPosition.z", pz);
        if (mouth)
        {
            var mx = new AnimationCurve(); var my = new AnimationCurve(); var mz = new AnimationCurve();
            foreach (var (t, p) in keys) { mx.AddKey(t, p.mouth.x); my.AddKey(t, p.mouth.y); mz.AddKey(t, p.mouth.z); }
            Smooth(mx, loop); Smooth(my, loop); Smooth(mz, loop);
            clip.SetCurve(CharacterRig.Mouth, typeof(Transform), "localScale.x", mx);
            clip.SetCurve(CharacterRig.Mouth, typeof(Transform), "localScale.y", my);
            clip.SetCurve(CharacterRig.Mouth, typeof(Transform), "localScale.z", mz);
        }
        clip.EnsureQuaternionContinuity();
        var s = AnimationUtility.GetAnimationClipSettings(clip);
        s.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, s);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    static void Smooth(AnimationCurve c, bool loop)
    {
        for (int i = 0; i < c.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto);
        }
    }

    const string H = CharacterRig.Hips, T = CharacterRig.Torso, Hd = CharacterRig.Head, SL = CharacterRig.ShoulderL, SR = CharacterRig.ShoulderR,
                 EL = CharacterRig.ElbowL, ER = CharacterRig.ElbowR, LL = CharacterRig.LegL, LR = CharacterRig.LegR;

    static AnimatorController SetupAnimation(System.Text.StringBuilder log)
    {
        var idle = Clip("Idle", true, false,
            (0f, P().R(T, 0).R(Hd, 0, 0)),
            (1.2f, P().R(T, 2.5f).R(Hd, -1, 5).R(SL, 0, 0, -8).R(SR, 0, 0, 8).Up(0.006f)),
            (2.4f, P().R(T, 0).R(Hd, 0, 0)));
        var walk = Clip("Walk", true, false,
            (0f, P().R(LL, 26).R(LR, -26).R(SL, -22, 0, -6).R(SR, 22, 0, 6).R(EL, -15).R(ER, -15)),
            (0.2f, P().R(LL, 0).R(LR, 0).R(EL, -12).R(ER, -12).Up(0.025f)),
            (0.4f, P().R(LL, -26).R(LR, 26).R(SL, 22, 0, -6).R(SR, -22, 0, 6).R(EL, -15).R(ER, -15)),
            (0.6f, P().R(LL, 0).R(LR, 0).R(EL, -12).R(ER, -12).Up(0.025f)),
            (0.8f, P().R(LL, 26).R(LR, -26).R(SL, -22, 0, -6).R(SR, 22, 0, 6).R(EL, -15).R(ER, -15)));
        var think = Clip("Think", true, false,
            (0f, P().R(SR, -62, 0, 16).R(ER, -118).R(SL, -25, 0, -12).R(EL, -80).R(Hd, 8, 6, 7).R(T, 4)),
            (1.1f, P().R(SR, -64, 0, 16).R(ER, -122).R(SL, -25, 0, -12).R(EL, -80).R(Hd, 10, -6, 5).R(T, 5).Up(0.004f)),
            (2.2f, P().R(SR, -62, 0, 16).R(ER, -118).R(SL, -25, 0, -12).R(EL, -80).R(Hd, 8, 6, 7).R(T, 4)));
        var focus = Clip("LookAtBoard", true, false,
            (0f, P().R(T, 10).R(Hd, 22, 4).R(SL, -14, 0, -6).R(SR, -14, 0, 6).R(EL, -30).R(ER, -30)),
            (1.3f, P().R(T, 12).R(Hd, 24, -6).R(SL, -14, 0, -6).R(SR, -14, 0, 6).R(EL, -30).R(ER, -30)),
            (2.6f, P().R(T, 10).R(Hd, 22, 4).R(SL, -14, 0, -6).R(SR, -14, 0, 6).R(EL, -30).R(ER, -30)));
        var reach = Clip("Reach", false, false,
            (0f, P()),
            (0.32f, P().R(T, 16).R(Hd, 20).R(SR, -78, 0, 4).R(ER, -12)),
            (0.62f, P().R(T, 17).R(Hd, 22).R(SR, -80, 0, 4).R(ER, -8)),
            (0.95f, P()));
        var happy = Clip("Happy", false, true,
            (0f, P()),
            (0.25f, P().R(SL, 0, 0, -150).R(SR, 0, 0, 150).R(EL, -20).R(ER, -20).R(Hd, -12).Up(0.07f).Mouth(1.1f, 1.7f)),
            (0.45f, P().R(SL, 0, 0, -140).R(SR, 0, 0, 140).R(Hd, -8).Up(0f).Mouth(1.1f, 1.6f)),
            (0.65f, P().R(SL, 0, 0, -150).R(SR, 0, 0, 150).R(Hd, -12).Up(0.045f).Mouth(1.1f, 1.7f)),
            (1.2f, P()));
        var surprised = Clip("Surprised", false, true,
            (0f, P()),
            (0.15f, P().R(T, -10).R(Hd, -14).R(SL, -35, 0, -38).R(SR, -35, 0, 38).R(EL, -60).R(ER, -60).Up(0.025f).Mouth(0.8f, 2.4f)),
            (0.7f, P().R(T, -8).R(Hd, -10).R(SL, -30, 0, -32).R(SR, -30, 0, 32).R(EL, -55).R(ER, -55).Mouth(0.8f, 2.1f)),
            (1.05f, P()));
        var entrance = Clip("Entrance", false, false,
            (0f, P()),
            (0.5f, P().R(T, 34).R(Hd, 12).R(SR, -40, 0, 10).R(ER, -95).R(SL, 10, 0, -4)),
            (0.95f, P().R(T, 36).R(Hd, 14).R(SR, -42, 0, 10).R(ER, -98).R(SL, 10, 0, -4)),
            (1.5f, P()));
        var victory = Clip("Victory", true, true,
            (0f, P().R(SR, 0, 0, 162).R(ER, -8).R(SL, 0, 0, -22).R(Hd, -12).R(T, -4).Mouth(1.15f, 1.5f)),
            (0.7f, P().R(SR, 0, 0, 150).R(ER, -18).R(SL, 0, 0, -26).R(Hd, -10, 8).R(T, -5).Up(0.035f).Mouth(1.15f, 1.6f)),
            (1.4f, P().R(SR, 0, 0, 162).R(ER, -8).R(SL, 0, 0, -22).R(Hd, -12).R(T, -4).Mouth(1.15f, 1.5f)));
        var defeat = Clip("Defeat", true, true,
            (0f, P().R(T, 22).R(Hd, 28, 0).R(SL, 8, 0, -3).R(SR, 8, 0, 3).Up(-0.03f).Mouth(0.7f, 0.6f)),
            (1.2f, P().R(T, 24).R(Hd, 30, -10).R(SL, 8, 0, -3).R(SR, 8, 0, 3).Up(-0.035f).Mouth(0.7f, 0.6f)),
            (2.4f, P().R(T, 22).R(Hd, 28, 0).R(SL, 8, 0, -3).R(SR, 8, 0, 3).Up(-0.03f).Mouth(0.7f, 0.6f)));

        if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);   // generated asset, rebuilt every setup
        var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        foreach (var b in new[] { "Think", "Focus", "Walk", "Victory", "Defeat" }) ac.AddParameter(b, AnimatorControllerParameterType.Bool);
        foreach (var t in new[] { "Entrance", "Reach", "Happy", "Surprised" }) ac.AddParameter(t, AnimatorControllerParameterType.Trigger);
        var sm = ac.layers[0].stateMachine;
        AnimatorState S(string n, Motion m, Vector3 pos) { var s = sm.AddState(n, pos); s.motion = m; s.writeDefaultValues = true; return s; }
        var sIdle = S("Idle", idle, new Vector3(300, 0));
        sm.defaultState = sIdle;
        var sWalk = S("Walk", walk, new Vector3(300, -120));
        var sThink = S("Think", think, new Vector3(560, 60));
        var sFocus = S("LookAtBoard", focus, new Vector3(560, -60));
        var sVictory = S("Victory", victory, new Vector3(300, 180));
        var sDefeat = S("Defeat", defeat, new Vector3(300, 260));
        var sEntrance = S("Entrance", entrance, new Vector3(0, -160));
        var sReach = S("Reach", reach, new Vector3(0, -60));
        var sHappy = S("Happy", happy, new Vector3(0, 40));
        var sSurprised = S("Surprised", surprised, new Vector3(0, 140));

        void Cond(AnimatorStateTransition tr, string p, bool value) =>
            tr.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, p);
        AnimatorStateTransition Tr(AnimatorState a, AnimatorState b, float dur = 0.25f)
        {
            var tr = a.AddTransition(b); tr.hasExitTime = false; tr.duration = dur; return tr;
        }
        Cond(Tr(sIdle, sWalk), "Walk", true); Cond(Tr(sWalk, sIdle), "Walk", false);
        Cond(Tr(sIdle, sThink), "Think", true); Cond(Tr(sThink, sIdle), "Think", false);
        Cond(Tr(sIdle, sFocus), "Focus", true); Cond(Tr(sFocus, sIdle), "Focus", false);
        Cond(Tr(sVictory, sIdle), "Victory", false); Cond(Tr(sDefeat, sIdle), "Defeat", false);
        foreach (var (state, trig) in new[] { (sEntrance, "Entrance"), (sReach, "Reach"), (sHappy, "Happy"), (sSurprised, "Surprised") })
        {
            var any = sm.AddAnyStateTransition(state);
            any.hasExitTime = false; any.duration = 0.12f; any.canTransitionToSelf = false;
            any.AddCondition(AnimatorConditionMode.If, 0, trig);
            var back = state.AddTransition(sIdle);
            back.hasExitTime = true; back.exitTime = 0.92f; back.duration = 0.2f;
        }
        foreach (var (state, flag) in new[] { (sVictory, "Victory"), (sDefeat, "Defeat") })
        {
            var any = sm.AddAnyStateTransition(state);
            any.hasExitTime = false; any.duration = 0.3f; any.canTransitionToSelf = false;
            any.AddCondition(AnimatorConditionMode.If, 0, flag);
        }
        EditorUtility.SetDirty(ac);
        log.AppendLine("animation: 10 clips (Idle, Walk, Think, LookAtBoard, Reach, Happy, Surprised, Entrance, Victory, Defeat) + controller");
        return ac;
    }

    // ------------------------------------------------------------------ project settings
    static void SetupLayers(System.Text.StringBuilder log)
    {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tm.FindProperty("layers");
        foreach (string name in new[] { "Board", "Portrait" })
        {
            bool found = false;
            for (int i = 8; i < layers.arraySize; i++) if (layers.GetArrayElementAtIndex(i).stringValue == name) found = true;
            if (found) continue;
            for (int i = 8; i < layers.arraySize; i++)
            {
                var el = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(el.stringValue)) { el.stringValue = name; log.AppendLine("layer " + i + " = " + name); break; }
            }
        }
        tm.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AlwaysInclude(string shaderName, System.Text.StringBuilder log)
    {
        var shader = Shader.Find(shaderName);
        if (shader == null) return;
        var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
        var arr = gs.FindProperty("m_AlwaysIncludedShaders");
        for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
        arr.InsertArrayElementAtIndex(arr.arraySize);
        arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = shader;
        gs.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine("always included: " + shaderName);
    }

    /// <summary>Copies the Python experiment results (CSV + chart PNGs) into StreamingAssets so a built game can show them.</summary>
    public static void CopyResultsToStreamingAssets()
    {
        string project = Path.GetDirectoryName(Application.dataPath);
        string src = null;
        string dir = project;
        for (int i = 0; i < 6 && dir != null; i++)
        {
            string c = Path.Combine(dir, "Othello_AI", "othello_ai", "results");
            if (Directory.Exists(c)) { src = c; break; }
            dir = Path.GetDirectoryName(dir);
        }
        if (src == null) return;
        string dst = Path.Combine(Application.dataPath, "StreamingAssets", "results");
        Directory.CreateDirectory(Path.Combine(dst, "charts"));
        foreach (var f in Directory.GetFiles(src, "*.csv")) File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
        if (Directory.Exists(Path.Combine(src, "charts")))
            foreach (var f in Directory.GetFiles(Path.Combine(src, "charts"), "*.png")) File.Copy(f, Path.Combine(dst, "charts", Path.GetFileName(f)), true);
        string v1 = Path.Combine(Path.GetDirectoryName(src), "results_v1");
        if (Directory.Exists(v1))
        {
            string d1 = Path.Combine(Application.dataPath, "StreamingAssets", "results_v1");
            Directory.CreateDirectory(d1);
            foreach (var f in Directory.GetFiles(v1, "*.csv")) File.Copy(f, Path.Combine(d1, Path.GetFileName(f)), true);
        }
        AssetDatabase.Refresh();
    }

    // ------------------------------------------------------------------ scene
    static void SetupScene(ArenaMaterials mats, AnimatorController controller, System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.01f, 0.03f, 0.02f);
        cam.allowHDR = true;
        camGo.AddComponent<AudioListener>();
        var data = camGo.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        camGo.transform.position = new Vector3(0, 2.3f, -5.2f);
        camGo.transform.LookAt(new Vector3(0, 1.4f, 1.5f));
        var gm = new GameObject("GameManager").AddComponent<GameManager>();
        gm.materials = mats;
        gm.characterController = controller;
        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path != ScenePath) list.Add(new EditorBuildSettingsScene(s.path, false));   // older scenes kept, not built
        EditorBuildSettings.scenes = list.ToArray();
        log.AppendLine("scene: " + ScenePath + " (first in Build Settings)");
    }
}
#endif
