// MenuScreens.cs - Main Menu, Human Character Selection, AI Opponent Selection (+ match setup dialog)
// and AI vs AI configuration. Every button performs its real action.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OthelloArena
{
    static class ScreenKit
    {
        public static RawImage Raw(Transform parent, float x, float y, float w, float h)
        {
            var rt = UIFactory.Node("Portrait", parent);
            UIFactory.Place(rt, x, y, w, h);
            var r = rt.gameObject.AddComponent<RawImage>();
            r.raycastTarget = false;
            return r;
        }

        public static void Quote(Transform parent, string text)
        {
            UIFactory.Label(parent, text, 1380, 46, 480, 90, 26, Palette.GoldLight, TextAnchor.UpperRight, true, FontStyle.Italic);
        }

        public static Text StatusPill(Transform parent, float x, float y, float w = 430)
        {
            var bg = UIFactory.Img(parent, "StatusPill", UIFactory.Rounded, new Color(0, 0, 0, 0.55f));
            UIFactory.Place(bg.rectTransform, x, y, w, 40);
            var t = UIFactory.Txt(bg.transform, "Status", "", 20, Palette.Ivory, TextAnchor.MiddleCenter);
            UIFactory.Stretch(t.rectTransform, 12, 0, 12, 0);
            return t;
        }

        public static void UpdatePill(Text t)
        {
            var api = APIClient.Instance;
            if (api == null || t == null) return;
            string dot = api.Connected ? "<color=#4CE08A>●</color>" : api.State == BackendState.Starting || api.State == BackendState.Checking ? "<color=#E8CF8A>●</color>" : "<color=#E0606A>●</color>";
            t.text = dot + "  " + api.StatusLabel;
        }

        public static void PlaceholderTag(Transform parent, float x, float y, float w)
        {
            var bg = UIFactory.Img(parent, "PlaceholderTag", UIFactory.RoundedSmall, new Color(0, 0, 0, 0.6f));
            UIFactory.Place(bg.rectTransform, x, y, w, 26);
            var t = UIFactory.Txt(bg.transform, "T", "PLACEHOLDER MODEL", 15, Palette.GoldLight.WithAlpha(0.9f), TextAnchor.MiddleCenter);
            UIFactory.Stretch(t.rectTransform);
        }
    }

    // =====================================================================================
    public class MainMenuScreen : UIScreen
    {
        public override CamPose Pose => CamPose.MenuOrbit;
        Text pill;

        protected override void Build()
        {
            var shade = UIFactory.Img(root, "LeftShade", UIFactory.Gradient, new Color(0, 0.04f, 0.02f, 0.55f));
            UIFactory.Place(shade.rectTransform, 0, 0, 660, 1080);
            UIFactory.Logo(root, 70, 50, 1.15f);
            ScreenKit.Quote(root, "“Every corner tells a story.\nEvery move changes the board.”");
            float y = 330;
            var items = new (string label, string icon, UIFactory.ButtonStyle style, Action act)[]
            {
                ("Play vs AI", "♟", UIFactory.ButtonStyle.Green, () => ui.Show(UIScreenId.HumanSelect)),
                ("AI vs AI Arena", "⚔", UIFactory.ButtonStyle.Dark, () => ui.Show(UIScreenId.AIvAIConfig)),
                ("Statistics", "▤", UIFactory.ButtonStyle.Dark, () => ui.Show(UIScreenId.Stats)),
                ("History & Replay", "⟲", UIFactory.ButtonStyle.Dark, () => ui.Show(UIScreenId.History)),
                ("How to Play", "?", UIFactory.ButtonStyle.Dark, () => ui.Show(UIScreenId.HowTo)),
                ("Settings", "⚙", UIFactory.ButtonStyle.Dark, () => ui.Show(UIScreenId.Settings)),
                ("Quit", "✕", UIFactory.ButtonStyle.Ghost, Quit),
            };
            foreach (var it in items)
            {
                var a = it.act;
                UIFactory.Btn(root, it.label, 80, y, 470, 70, () => a(), it.style, it.icon, 30);
                y += 86;
            }
            pill = ScreenKit.StatusPill(root, 80, 970, 470);
            UIFactory.Label(root, "CSE 4383 · Minimax with Alpha-Beta pruning · four heuristic agents", 1100, 1010, 780, 40, 18, Palette.Muted, TextAnchor.MiddleRight);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public override void Tick() => ScreenKit.UpdatePill(pill);
        public override void OnEscape() { }
    }

    // =====================================================================================
    public class HumanSelectScreen : UIScreen
    {
        readonly RawImage[] previews = new RawImage[2];
        readonly Image[] glows = new Image[2];
        readonly RectTransform[] cards = new RectTransform[2];
        RectTransform outfitRow;
        Text bio, outfitName;
        InputField nameField;
        CharacterAnimationController previewAnim;

        protected override void Build()
        {
            UIFactory.Logo(root, 50, 30, 0.8f);
            UIFactory.TitleBanner(root, "Choose Your Avatar", "Who will represent you in the Emerald Arena?", 960, 30);
            for (int i = 0; i < 2; i++)
            {
                int k = i;
                float x = 150 + i * 470;
                var glow = UIFactory.Img(root, "Glow", UIFactory.Glow, Palette.Gold.WithAlpha(0f));
                UIFactory.Place(glow.rectTransform, x - 40, 180, 500, 800);
                glows[i] = glow;
                var card = UIFactory.Panel(root, "AvatarCard", x, 210, 420, 740, 0.82f, false);
                cards[i] = card;
                UIFactory.GoldFrame(card);
                previews[i] = ScreenKit.Raw(card, 20, 70, 380, 560);
                UIFactory.Label(card, i == 0 ? "Male Avatar" : "Female Avatar", 0, 16, 420, 50, 34, Color.white, TextAnchor.MiddleCenter, true);
                ScreenKit.PlaceholderTag(card, 110, 600, 200);
                UIFactory.Btn(card, "Choose", 60, 652, 300, 62, () => Pick((Gender)k), UIFactory.ButtonStyle.Green, "♛", 28);
            }
            var panel = UIFactory.Panel(root, "Profile", 1100, 210, 700, 740);
            UIFactory.Label(panel, "Player Profile", 30, 20, 640, 50, 36, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            UIFactory.Label(panel, "Avatar name", 30, 84, 300, 30, 22, Palette.Muted);
            nameField = UIFactory.Field(panel, 30, 118, 640, 60, AvatarSelectionManager.PlayerName, v => AvatarSelectionManager.PlayerName = v);
            UIFactory.Label(panel, "Outfit", 30, 196, 300, 30, 22, Palette.Muted);
            outfitRow = UIFactory.Node("OutfitRow", panel);
            UIFactory.Place(outfitRow, 30, 230, 640, 60);
            outfitName = UIFactory.Label(panel, "", 30, 296, 640, 30, 22, Palette.GoldLight, TextAnchor.MiddleLeft, true, FontStyle.Italic);
            UIFactory.Label(panel, "Profile", 30, 340, 300, 30, 22, Palette.Muted);
            bio = UIFactory.Label(panel, "", 30, 374, 640, 150, 24, Palette.Ivory, TextAnchor.UpperLeft);
            UIFactory.Label(panel, "Preview animation", 30, 540, 400, 30, 22, Palette.Muted);
            UIFactory.Btn(panel, "Greet", 30, 576, 200, 54, () => previewAnim?.Play(Reaction.Entrance), UIFactory.ButtonStyle.Dark, "☺", 22);
            UIFactory.Btn(panel, "Think", 250, 576, 200, 54, () => { previewAnim?.Play(Reaction.Think); }, UIFactory.ButtonStyle.Dark, "…", 22);
            UIFactory.Btn(panel, "Victory", 470, 576, 200, 54, () => { previewAnim?.Play(Reaction.Victory); }, UIFactory.ButtonStyle.Dark, "★", 22);
            UIFactory.Label(panel, "Your choice is saved for next time. Appearance never changes how the AI plays.", 30, 650, 640, 60, 19, Palette.Muted, TextAnchor.UpperLeft);
            UIFactory.Btn(root, "Back", 80, 980, 260, 64, () => ui.Back(), UIFactory.ButtonStyle.Dark, "←", 26);
            UIFactory.Btn(root, "Confirm Avatar", 1500, 980, 340, 64, Confirm, UIFactory.ButtonStyle.Green, "✓", 28);
        }

        void Pick(Gender g)
        {
            if (g != AvatarSelectionManager.Gender) AvatarSelectionManager.Gender = g;
            AudioManager.Instance?.Play(Sfx.Select);
            Refresh();
        }

        void Refresh()
        {
            var studio = PortraitStudio.Instance;
            studio.BeginScreen();
            for (int i = 0; i < 2; i++)
            {
                var g = (Gender)i;
                int outfit = g == AvatarSelectionManager.Gender ? AvatarSelectionManager.Outfit : 0;
                previews[i].texture = studio.Get(AvatarSelectionManager.Profile(g, outfit), true, out var a);
                if (g == AvatarSelectionManager.Gender) previewAnim = a;
            }
            var p = AvatarSelectionManager.Current;
            bio.text = p.bio + "\n\nRole: " + p.strategy;
            outfitName.text = p.Colors.name;
            foreach (Transform c in outfitRow) UnityEngine.Object.Destroy(c.gameObject);
            var names = new List<string>();
            foreach (var o in p.outfits) names.Add(o.name);
            UIFactory.Choice(outfitRow, 0, 0, 640, 56, names.ToArray(), AvatarSelectionManager.Outfit, k =>
            {
                AvatarSelectionManager.Outfit = k;
                Refresh();
            }, 20);
        }

        void Confirm()
        {
            AvatarSelectionManager.PlayerName = nameField.text;
            AudioManager.Instance?.Play(Sfx.Select);
            ui.Show(UIScreenId.AISelect);
        }

        public override void OnShow() { nameField.text = AvatarSelectionManager.PlayerName; Refresh(); }

        public override void Tick()
        {
            for (int i = 0; i < 2; i++)
            {
                bool sel = (int)AvatarSelectionManager.Gender == i;
                glows[i].color = Palette.Gold.WithAlpha(sel ? 0.35f + 0.15f * Mathf.Sin(Time.time * 3f) : 0f);
                cards[i].localScale = Vector3.Lerp(cards[i].localScale, Vector3.one * (sel ? 1.03f : 0.97f), Time.deltaTime * 8f);
            }
        }
    }

    // =====================================================================================
    public class AISelectScreen : UIScreen
    {
        readonly RawImage[] portraits = new RawImage[4];
        readonly Image[] glows = new Image[4];
        readonly RectTransform[] cards = new RectTransform[4];
        readonly Button[] selectButtons = new Button[4];
        readonly CharacterAnimationController[] anims = new CharacterAnimationController[4];
        int selected = 3;
        Text welcome;
        RectTransform dialog;
        int colorChoice;       // 0 black, 1 white, 2 random
        int depth = 4;
        bool hints = true;

        protected override void Build()
        {
            UIFactory.Logo(root, 50, 30, 0.85f);
            UIFactory.TitleBanner(root, "AI Opponent Selection", "Choose your AI opponent and appearance", 960, 24);
            ScreenKit.Quote(root, "“Challenge the smartest AI\nin the Emerald Arena!”");
            welcome = UIFactory.Label(root, "", 300, 1040, 1320, 34, 19, Palette.Ivory, TextAnchor.MiddleCenter, true, FontStyle.Italic);
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                var p = Roster.AI[i];
                float x = 52 + i * 465;   // layout follows the owner's reference image (4 cards across 1920 px)
                var glow = UIFactory.Img(root, "Glow", UIFactory.Glow, Palette.Gold.WithAlpha(0));
                UIFactory.Place(glow.rectTransform, x - 40, 176, 510, 800);
                glows[i] = glow;
                var crown = UIFactory.Icon(root, "♛", 46, Palette.GoldLight);
                UIFactory.Place(crown.rectTransform, x + 175, 168, 80, 56);
                UIFactory.AddShadow(crown);
                var card = UIFactory.Img(root, "Card_" + p.id, UIFactory.Rounded, Palette.Hex(0x052117, 0.92f), true).rectTransform;
                UIFactory.Place(card, x, 222, 430, 716);
                cards[i] = card;
                var shade = UIFactory.Img(card, "Shade", UIFactory.Gradient, Palette.Emerald.WithAlpha(0.55f));
                UIFactory.Stretch(shade.rectTransform, 4, 4, 4, 4);
                UIFactory.GoldFrame(card);
                var title = UIFactory.Label(card, p.heuristic + " – " + p.title, 10, 16, 410, 48, 33, Color.white, TextAnchor.MiddleCenter, true);
                UIFactory.AddShadow(title);
                UIFactory.Label(card, p.strategy, 10, 62, 410, 34, 25, Palette.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UIFactory.Label(card, p.tagline, 10, 98, 410, 32, 21, Palette.Ivory, TextAnchor.MiddleCenter, true, FontStyle.Italic);
                var frame = UIFactory.Img(card, "PortraitBack", UIFactory.RoundedSmall, new Color(0, 0, 0, 0.28f));
                UIFactory.Place(frame.rectTransform, 22, 136, 386, 478);
                portraits[i] = ScreenKit.Raw(card, 22, 136, 386, 478);
                ScreenKit.PlaceholderTag(card, 125, 582, 180);
                selectButtons[i] = UIFactory.Btn(card, "Select", 62, 630, 306, 66, () => Select(k), UIFactory.ButtonStyle.Green, "♛", 28);
                var hit = card.gameObject.AddComponent<Button>();
                hit.transition = Selectable.Transition.None;
                hit.onClick.AddListener(() => Select(k));
            }
            UIFactory.Btn(root, "Back", 30, 966, 260, 68, () => ui.Back(), UIFactory.ButtonStyle.Dark, "←", 30);
            UIFactory.Btn(root, "Random Selection", 745, 966, 425, 68, RandomPick, UIFactory.ButtonStyle.Dark, "⚄", 28);
            UIFactory.Btn(root, "Confirm Selection", 1447, 962, 440, 74, OpenDialog, UIFactory.ButtonStyle.Green, "✓", 28);
            BuildDialog();
        }

        void BuildDialog()
        {
            dialog = UIFactory.Node("MatchSetup", root);
            UIFactory.Stretch(dialog);
            var dim = UIFactory.Img(dialog, "Dim", null, new Color(0, 0, 0, 0.6f), true);
            UIFactory.Stretch(dim.rectTransform);
            var p = UIFactory.Panel(dialog, "Panel", 560, 260, 800, 560, 0.96f);
            UIFactory.GoldFrame(p);
            UIFactory.Label(p, "Match Setup", 0, 26, 800, 60, 44, Palette.GoldLight, TextAnchor.MiddleCenter, true);
            UIFactory.Label(p, "Your colour (Black moves first)", 60, 110, 680, 30, 22, Palette.Muted);
            UIFactory.Choice(p, 60, 146, 680, 56, new[] { "Black", "White", "Random" }, colorChoice, k => colorChoice = k);
            UIFactory.Label(p, "AI search depth (plies)", 60, 222, 680, 30, 22, Palette.Muted);
            UIFactory.Choice(p, 60, 258, 680, 56, new[] { "1", "2", "3", "4", "5", "6" }, Mathf.Clamp(GameSettings.Depth, 1, 6) - 1, k => depth = k + 1);
            UIFactory.Label(p, "Legal-move hints", 60, 334, 680, 30, 22, Palette.Muted);
            UIFactory.Choice(p, 60, 370, 680, 56, new[] { "On", "Off" }, GameSettings.ShowHints ? 0 : 1, k => hints = k == 0);
            UIFactory.Btn(p, "Cancel", 60, 470, 260, 62, () => dialog.gameObject.SetActive(false), UIFactory.ButtonStyle.Dark, "←", 24);
            UIFactory.Btn(p, "Start Match", 440, 470, 300, 62, StartMatch, UIFactory.ButtonStyle.Green, "▶", 28);
            dialog.gameObject.SetActive(false);
        }

        void Select(int k)
        {
            selected = k;
            AudioManager.Instance?.Play(Sfx.Select);
            anims[k]?.Play(Reaction.Happy);
        }

        void RandomPick()
        {
            int k = UnityEngine.Random.Range(0, 4);
            Select(k);
        }

        void OpenDialog()
        {
            depth = Mathf.Clamp(GameSettings.Depth, 1, 6);
            hints = GameSettings.ShowHints;
            dialog.gameObject.SetActive(true);
            dialog.SetAsLastSibling();
        }

        void StartMatch()
        {
            dialog.gameObject.SetActive(false);
            GameSettings.Depth = depth;
            GameSettings.ShowHints = hints;
            bool black = colorChoice == 0 || (colorChoice == 2 && UnityEngine.Random.value < 0.5f);
            var ai = Roster.AI[selected];
            game.StartMatch(new MatchConfig
            {
                mode = GameMode.HumanVsAI, agentA = "Human", agentB = ai.heuristic,
                profileA = AvatarSelectionManager.Current, profileB = ai, aIsBlack = black,
                depth = depth, playerName = AvatarSelectionManager.PlayerName, hints = hints,
            });
        }

        public override void OnShow()
        {
            dialog.gameObject.SetActive(false);
            welcome.text = "Welcome, " + UIFactory.Esc(AvatarSelectionManager.PlayerName) + "! Four AI masters await. Pick your opponent.";
            for (int i = 0; i < 4; i++) portraits[i].texture = PortraitStudio.Instance.Get(Roster.AI[i], false, out anims[i]);
        }

        public override void Tick()
        {
            for (int i = 0; i < 4; i++)
            {
                bool sel = i == selected;
                glows[i].color = Palette.Gold.WithAlpha(sel ? 0.45f + 0.2f * Mathf.Sin(Time.time * 3f) : 0f);
                cards[i].localScale = Vector3.Lerp(cards[i].localScale, Vector3.one * (sel ? 1.04f : 0.98f), Time.deltaTime * 8f);
                UIFactory.SetButtonLabel(selectButtons[i], sel ? "Selected" : "Select");
            }
        }

        public override void OnEscape()
        {
            if (dialog.gameObject.activeSelf) dialog.gameObject.SetActive(false);
            else ui.Back();
        }
    }

    // =====================================================================================
    public class AIvAIConfigScreen : UIScreen
    {
        readonly int[] pick = { 3, 2 };            // H4 vs H3 by default
        readonly RawImage[] big = new RawImage[2];
        readonly Text[] names = new Text[2], descs = new Text[2];
        readonly Action<int>[] rows = new Action<int>[2];
        int depth = 4, speed = 1, games = 1;
        static readonly int[] GameCounts = { 1, 3, 5, 10 };

        protected override void Build()
        {
            UIFactory.Logo(root, 50, 30, 0.8f);
            UIFactory.TitleBanner(root, "AI vs AI Arena", "Choose two AI strategists and watch them battle", 960, 24);
            for (int s = 0; s < 2; s++)
            {
                int side = s;
                float x = s == 0 ? 90 : 1250;
                var panel = UIFactory.Panel(root, "Side", x, 190, 580, 760);
                UIFactory.Label(panel, side == 0 ? "Black  ●  (moves first)" : "White  ○", 24, 16, 530, 40, 30, Palette.GoldLight, TextAnchor.MiddleLeft, true);
                big[s] = ScreenKit.Raw(panel, 24, 66, 300, 400);
                ScreenKit.PlaceholderTag(panel, 74, 440, 200);
                names[s] = UIFactory.Label(panel, "", 340, 80, 220, 90, 28, Color.white, TextAnchor.UpperLeft, true);
                descs[s] = UIFactory.Label(panel, "", 340, 180, 220, 280, 20, Palette.Ivory, TextAnchor.UpperLeft);
                var labels = new[] { "H1", "H2", "H3", "H4" };
                rows[s] = UIFactory.Choice(panel, 24, 490, 532, 60, labels, pick[s], k => { pick[side] = k; Refresh(); AudioManager.Instance?.Play(Sfx.Select); }, 26);
                UIFactory.Label(panel, "Each agent has one fixed character; its look never changes its play.", 24, 566, 532, 60, 18, Palette.Muted, TextAnchor.UpperLeft);
            }
            var mid = UIFactory.Panel(root, "Options", 700, 190, 520, 760);
            var vs = UIFactory.Label(mid, "VS", 0, 20, 520, 90, 80, Palette.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UIFactory.AddShadow(vs, 3);
            UIFactory.Btn(mid, "Swap colours", 130, 120, 260, 54, () => { (pick[0], pick[1]) = (pick[1], pick[0]); rows[0](pick[0]); rows[1](pick[1]); Refresh(); }, UIFactory.ButtonStyle.Dark, "⇄", 22);
            UIFactory.Label(mid, "Search depth", 40, 200, 440, 30, 22, Palette.Muted);
            UIFactory.Choice(mid, 40, 236, 440, 54, new[] { "1", "2", "3", "4", "5", "6" }, depth - 1, k => depth = k + 1);
            UIFactory.Label(mid, "Game speed", 40, 306, 440, 30, 22, Palette.Muted);
            UIFactory.Choice(mid, 40, 342, 440, 54, new[] { "Slow", "Normal", "Fast" }, speed, k => speed = k);
            UIFactory.Label(mid, "Tournament length (games)", 40, 412, 440, 30, 22, Palette.Muted);
            UIFactory.Choice(mid, 40, 448, 440, 54, new[] { "1", "3", "5", "10" }, 0, k => games = GameCounts[k]);
            UIFactory.Label(mid, "Colours alternate every game, like the Python experiment. These are demonstration games: " +
                                 "the assignment's 600-game experiment runs separately in Python (see Statistics).", 40, 520, 440, 150, 19, Palette.Muted, TextAnchor.UpperLeft);
            UIFactory.Btn(root, "Back", 80, 980, 280, 66, () => ui.Back(), UIFactory.ButtonStyle.Dark, "←", 28);
            UIFactory.Btn(root, "Start Tournament", 1450, 980, 400, 66, StartT, UIFactory.ButtonStyle.Green, "▶", 28);
        }

        void Refresh()
        {
            PortraitStudio.Instance.BeginScreen();
            for (int s = 0; s < 2; s++)
            {
                var p = Roster.AI[pick[s]];
                big[s].texture = PortraitStudio.Instance.Get(p, false);
                names[s].text = p.heuristic + " – " + p.title + "\n<size=22><color=#E8CF8A>" + p.strategy + "</color></size>";
                descs[s].text = p.bio;
            }
        }

        void StartT()
        {
            var a = Roster.AI[pick[0]]; var b = Roster.AI[pick[1]];
            game.StartMatch(new MatchConfig
            {
                mode = GameMode.AIVsAI, agentA = a.heuristic, agentB = b.heuristic, profileA = a, profileB = b,
                aIsBlack = true, depth = depth, seriesGames = games, speed = speed,
            });
        }

        public override void OnShow() => Refresh();
    }
}
