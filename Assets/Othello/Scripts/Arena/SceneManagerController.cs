// SceneManagerController.cs - switches between the game's screens (all built with uGUI on one canvas)
// with a short fade, moves the camera to the matching pose (CameraDirector), and handles Esc / keys.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace OthelloArena
{
    public enum UIScreenId { MainMenu, HumanSelect, AISelect, AIvAIConfig, Playing, Pause, Results, Stats, History, Replay, Settings, HowTo }
    public enum CamPose { MenuOrbit, Select, Gameplay, Focus, Results }

    /// <summary>Base class of every screen: owns a full-screen root with a CanvasGroup.</summary>
    public abstract class UIScreen
    {
        public RectTransform root;
        public CanvasGroup group;
        protected GameManager game;
        protected SceneManagerController ui;
        public virtual CamPose Pose => CamPose.Select;
        public virtual bool Overlay => false;      // true: drawn over the previous screen (pause)

        public void Create(SceneManagerController u, GameManager g, Transform canvas, string name)
        {
            ui = u; game = g;
            root = UIFactory.Node(name, canvas);
            UIFactory.Stretch(root);
            group = root.gameObject.AddComponent<CanvasGroup>();
            Build();
            root.gameObject.SetActive(false);
        }

        protected abstract void Build();
        public virtual void OnShow() { }
        public virtual void OnHide() { }
        public virtual void Tick() { }
        public virtual void OnEscape() { ui.Back(); }
    }

    public class CameraDirector
    {
        readonly Camera cam;
        Vector3 pos, look, vel, lookVel;
        Vector3 targetPos, targetLook;
        CamPose pose;
        float orbit, orbitTime;
        public CamPose Pose => pose;

        public CameraDirector(Camera c)
        {
            cam = c;
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 120f;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            SetPose(CamPose.MenuOrbit, false);
        }

        public void SetPose(CamPose p, bool smooth)
        {
            pose = p;
            switch (p)
            {
                case CamPose.Select: targetPos = new Vector3(0, 1.75f, -2.6f); targetLook = new Vector3(0, 1.58f, 3f); break;   // board low in the centre, palace behind
                case CamPose.Gameplay: targetPos = new Vector3(0, 2.02f, -2.12f); targetLook = new Vector3(0, 0.74f, 0.22f); break;
                case CamPose.Focus: targetPos = new Vector3(0, 1.86f, -1.05f); targetLook = new Vector3(0, 0.78f, 0.1f); break;
                case CamPose.Results: targetPos = new Vector3(0, 1.7f, -2.75f); targetLook = new Vector3(0, 1.05f, 0.4f); break;
                default: OrbitTarget(); break;
            }
            if (!smooth || !GameSettings.CameraMotion) { pos = targetPos; look = targetLook; vel = lookVel = Vector3.zero; Apply(); }
        }

        void OrbitTarget()
        {
            float a = orbit * Mathf.Deg2Rad;
            targetPos = new Vector3(Mathf.Sin(a) * 5.2f, 2.3f + Mathf.Sin(orbit * 0.05f) * 0.2f, -Mathf.Cos(a) * 5.2f);
            targetLook = new Vector3(0, 1.4f, 1.5f);
        }

        public void Update(float dt)
        {
            if (pose == CamPose.MenuOrbit)
            {
                orbitTime += dt * (GameSettings.CameraMotion ? 1f : 0f);
                orbit = Mathf.Sin(orbitTime * 0.07f) * 36f;      // slow swing, always in front of the table
                OrbitTarget();
            }
            pos = Vector3.SmoothDamp(pos, targetPos, ref vel, 0.6f, 20f, dt);
            look = Vector3.SmoothDamp(look, targetLook, ref lookVel, 0.6f, 20f, dt);
            Apply();
        }

        void Apply()
        {
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(look - pos);
        }
    }

    public class SceneManagerController : MonoBehaviour
    {
        public GameManager Game { get; private set; }
        public CameraDirector Director { get; private set; }
        public Canvas Canvas { get; private set; }
        readonly Dictionary<UIScreenId, UIScreen> screens = new Dictionary<UIScreenId, UIScreen>();
        public UIScreenId Current { get; private set; } = UIScreenId.MainMenu;
        readonly Stack<UIScreenId> history = new Stack<UIScreenId>();
        UIScreen fadingOut;
        float fadeT;
        Text toast;
        float toastUntil;

        public void Init(GameManager g)
        {
            Game = g;
            Director = new CameraDirector(g.Cam);
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
            Canvas = UIFactory.MakeCanvas("UI", transform, 10);
            Add(UIScreenId.MainMenu, new MainMenuScreen());
            Add(UIScreenId.HumanSelect, new HumanSelectScreen());
            Add(UIScreenId.AISelect, new AISelectScreen());
            Add(UIScreenId.AIvAIConfig, new AIvAIConfigScreen());
            Add(UIScreenId.Playing, new GameHUDController());
            Add(UIScreenId.Replay, new ReplayScreen());
            Add(UIScreenId.Pause, new PauseScreen());
            Add(UIScreenId.Results, new GameResultController());
            Add(UIScreenId.Stats, new StatsScreen());
            Add(UIScreenId.History, new HistoryScreen());
            Add(UIScreenId.Settings, new SettingsScreen());
            Add(UIScreenId.HowTo, new HowToScreen());
            toast = UIFactory.Label(Canvas.transform, "", 560, 980, 800, 50, 26, Palette.GoldLight, TextAnchor.MiddleCenter, true);
            UIFactory.AddShadow(toast);
            ShowNow(UIScreenId.MainMenu);
        }

        void Add(UIScreenId id, UIScreen s)
        {
            s.Create(this, Game, Canvas.transform, id.ToString());
            screens[id] = s;
        }

        public T Get<T>(UIScreenId id) where T : UIScreen => screens[id] as T;

        public void Toast(string text, float seconds = 2.5f) { toast.text = text; toastUntil = Time.time + seconds; }

        /// <summary>Show a screen. Remembers where we came from so "Back" works for Settings / How to play.</summary>
        public void Show(UIScreenId id)
        {
            if (id == Current && screens[id].root.gameObject.activeSelf) return;
            if (id == UIScreenId.MainMenu) history.Clear();
            else history.Push(Current);
            ShowNow(id);
        }

        void ShowNow(UIScreenId id)
        {
            var prev = screens[Current];
            var next = screens[id];
            bool keepPrev = next.Overlay;
            if (prev != next)
            {
                prev.OnHide();
                if (!keepPrev) { fadingOut = prev; fadeT = 0; }
            }
            Current = id;
            next.root.gameObject.SetActive(true);
            next.root.SetAsLastSibling();
            toast.transform.SetAsLastSibling();
            next.group.alpha = 0;
            PortraitStudio.Instance?.BeginScreen();
            next.OnShow();
            if (!next.Overlay && id != UIScreenId.Playing && id != UIScreenId.Replay && id != UIScreenId.Results)
                Director.SetPose(next.Pose, true);
        }

        public void Back()
        {
            UIScreenId target = UIScreenId.MainMenu;
            while (history.Count > 0)
            {
                target = history.Pop();
                if (target != Current) break;
            }
            if (Current == UIScreenId.Pause) { Game.TogglePause(); return; }
            ShowNow(target);
        }

        void Update()
        {
            Director.Update(Time.deltaTime);
            var cur = screens[Current];
            if (cur.group.alpha < 1f) cur.group.alpha = Mathf.MoveTowards(cur.group.alpha, 1f, Time.unscaledDeltaTime * 5f);
            if (fadingOut != null)
            {
                fadeT += Time.unscaledDeltaTime * 6f;
                fadingOut.group.alpha = 1f - fadeT;
                if (fadeT >= 1f) { fadingOut.root.gameObject.SetActive(false); fadingOut = null; }
            }
            // keep the screen under an overlay visible but non-interactive
            cur.Tick();
            toast.enabled = Time.time < toastUntil;

            if (Input.GetKeyDown(KeyCode.Escape)) cur.OnEscape();
            if (Current == UIScreenId.Playing && Game.Config.mode == GameMode.HumanVsAI)
            {
                if (Input.GetKeyDown(KeyCode.U)) Game.Undo();
                if (Input.GetKeyDown(KeyCode.H)) Game.SetHints(!Game.Config.hints);
            }
            if (Input.GetKeyDown(KeyCode.F12)) ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.persistentDataPath, "screenshot_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png"));
        }
    }
}
