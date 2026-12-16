// GameHUDController.cs - the in-game HUD for Human vs AI and AI vs AI: player cards with live
// portraits, disc counts, clocks, current-player indicator, AI thinking indicator and real thinking
// times / node counts, move history, game timer, engine status, speech bubbles and controls.
// Also contains the Pause menu and the Replay screen.
using System.Text;
using OthelloCore;
using UnityEngine;
using UnityEngine.UI;

namespace OthelloArena
{
    public class PlayerCard
    {
        public RectTransform root;
        public RawImage portrait;
        public Text name, role, discs, clock, stats;
        public Image discIcon, glow, border;

        public static PlayerCard Build(Transform parent, float x, float y, bool rightSide)
        {
            var c = new PlayerCard();
            c.glow = UIFactory.Img(parent, "TurnGlow", UIFactory.Glow, Palette.Gold.WithAlpha(0));
            UIFactory.Place(c.glow.rectTransform, x - 26, y - 26, 452, 262);
            c.root = UIFactory.Panel(parent, "PlayerCard", x, y, 400, 210, 0.86f);
            var pb = UIFactory.Img(c.root, "PortraitBack", UIFactory.RoundedSmall, new Color(0, 0, 0, 0.35f));
            float px = rightSide ? 270 : 14;
            UIFactory.Place(pb.rectTransform, px, 14, 116, 150);
            c.portrait = ScreenKit.Raw(c.root, px, 14, 116, 150);
            float tx = rightSide ? 16 : 144;
            var align = rightSide ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            c.name = UIFactory.Label(c.root, "", tx, 12, 240, 40, 25, Color.white, align, true);
            c.role = UIFactory.Label(c.root, "", tx, 48, 240, 28, 18, Palette.GoldLight, align, true, FontStyle.Italic);
            c.discIcon = UIFactory.Img(c.root, "Disc", UIFactory.Circle, Color.black);
            UIFactory.Place(c.discIcon.rectTransform, rightSide ? 214 : 144, 88, 40, 40);
            var ring = UIFactory.Img(c.discIcon.transform, "Ring", UIFactory.OutlineThin, Palette.Gold);
            UIFactory.Stretch(ring.rectTransform, -3, -3, -3, -3);
            c.discs = UIFactory.Label(c.root, "2", rightSide ? 110 : 194, 76, 96, 64, 50, Color.white, rightSide ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true, FontStyle.Bold);
            c.clock = UIFactory.Label(c.root, "", tx, 138, 240, 26, 18, Palette.Muted, align);
            c.stats = UIFactory.Label(c.root, "", 14, 172, 372, 30, 16, Palette.Muted, TextAnchor.MiddleCenter);
            return c;
        }
    }

    public class GameHUDController : UIScreen
    {
        public override CamPose Pose => CamPose.Gameplay;
        protected PlayerCard[] cards = new PlayerCard[2];
        protected Text turnText, messageText, timerText, seriesText, historyText, pill, thinking;
        protected RectTransform[] bubbles = new RectTransform[2];
        protected Text[] bubbleTexts = new Text[2];
        Button undoBtn, hintBtn, pauseBtn, speedBtn, camBtn;
        RectTransform hvaiBar, aivaiBar;
        int shownSerial = -1;

        protected override void Build()
        {
            cards[0] = PlayerCard.Build(root, 24, 24, false);
            cards[1] = PlayerCard.Build(root, 1496, 24, true);
            var top = UIFactory.Panel(root, "TurnBanner", 640, 18, 640, 124, 0.88f);
            turnText = UIFactory.Label(top, "", 20, 10, 470, 46, 30, Color.white, TextAnchor.MiddleLeft, true);
            timerText = UIFactory.Label(top, "00:00", 470, 10, 150, 46, 30, Palette.GoldLight, TextAnchor.MiddleRight, true);
            thinking = UIFactory.Label(top, "", 20, 56, 600, 30, 21, Palette.GoldLight, TextAnchor.MiddleLeft, true, FontStyle.Italic);
            messageText = UIFactory.Label(top, "", 20, 86, 600, 30, 20, Palette.Ivory, TextAnchor.MiddleLeft);
            seriesText = UIFactory.Label(root, "", 640, 146, 640, 30, 20, Palette.GoldLight, TextAnchor.MiddleCenter, true);
            UIFactory.AddShadow(seriesText);
            pill = ScreenKit.StatusPill(root, 1496, 246, 400);

            var hist = UIFactory.Panel(root, "History", 24, 600, 300, 340, 0.8f);
            UIFactory.Label(hist, "Move history", 16, 8, 268, 34, 24, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            historyText = UIFactory.Label(hist, "", 16, 46, 268, 286, 18, Palette.Ivory, TextAnchor.UpperLeft);
            historyText.font = UIFactory.BodyFont;

            for (int i = 0; i < 2; i++)
            {
                var b = UIFactory.Img(root, "Bubble", UIFactory.Rounded, Palette.Ivory.WithAlpha(0.95f));
                b.rectTransform.pivot = new Vector2(0.5f, 0);
                b.rectTransform.anchorMin = b.rectTransform.anchorMax = Vector2.zero;
                b.rectTransform.sizeDelta = new Vector2(330, 74);
                var bo = UIFactory.Img(b.transform, "Border", UIFactory.OutlineThin, Palette.Gold);
                UIFactory.Stretch(bo.rectTransform);
                bubbleTexts[i] = UIFactory.Txt(b.transform, "T", "", 21, Palette.Hex(0x14231B), TextAnchor.MiddleCenter, true, FontStyle.Italic);
                UIFactory.Stretch(bubbleTexts[i].rectTransform, 12, 6, 12, 6);
                bubbles[i] = b.rectTransform;
                b.gameObject.SetActive(false);
            }

            hvaiBar = UIFactory.Node("HvAIControls", root);
            UIFactory.Place(hvaiBar, 0, 0, 1920, 1080);
            undoBtn = UIFactory.Btn(hvaiBar, "Undo (U)", 600, 990, 220, 60, () => game.Undo(), UIFactory.ButtonStyle.Dark, "↶", 22);
            hintBtn = UIFactory.Btn(hvaiBar, "Hints: On (H)", 840, 990, 240, 60, () => game.SetHints(!game.Config.hints), UIFactory.ButtonStyle.Dark, "✦", 22);
            UIFactory.Btn(hvaiBar, "Pause (Esc)", 1100, 990, 220, 60, () => game.TogglePause(), UIFactory.ButtonStyle.Dark, "❚❚", 22);

            aivaiBar = UIFactory.Node("AIvAIControls", root);
            UIFactory.Place(aivaiBar, 0, 0, 1920, 1080);
            pauseBtn = UIFactory.Btn(aivaiBar, "Pause", 470, 990, 220, 60, () => game.TogglePause(), UIFactory.ButtonStyle.Dark, "❚❚", 22);
            speedBtn = UIFactory.Btn(aivaiBar, "Speed: Normal", 710, 990, 260, 60, CycleSpeed, UIFactory.ButtonStyle.Dark, "»", 22);
            camBtn = UIFactory.Btn(aivaiBar, "Camera: Follow", 990, 990, 260, 60, () => GameSettings.CameraMotion = !GameSettings.CameraMotion, UIFactory.ButtonStyle.Dark, "◎", 22);
            UIFactory.Btn(aivaiBar, "Menu", 1270, 990, 180, 60, () => game.QuitToMenu(), UIFactory.ButtonStyle.Ghost, "⌂", 22);
        }

        void CycleSpeed()
        {
            game.Config.speed = (game.Config.speed + 1) % 3;
        }

        public override void OnShow()
        {
            PortraitStudio.Instance.BeginScreen();
            for (int s = 0; s < 2; s++)
            {
                var p = s == 0 ? game.Config.profileA : game.Config.profileB;
                if (p != null) cards[s].portrait.texture = PortraitStudio.Instance.Get(p, false);
            }
            bool hv = game.Config.mode == GameMode.HumanVsAI;
            hvaiBar.gameObject.SetActive(hv);
            aivaiBar.gameObject.SetActive(game.Config.mode == GameMode.AIVsAI);
            shownSerial = -1;
        }

        public override void OnEscape()
        {
            if (game.Config.mode == GameMode.AIVsAI) game.QuitToMenu();
            else game.TogglePause();
        }

        protected static string Clock(float s) => $"{(int)(s / 60):00}:{(int)(s % 60):00}";

        public override void Tick()
        {
            ScreenKit.UpdatePill(pill);
            UpdateCards();
            var b = game.Board;
            int tm = b.ToMove;
            if (game.GameOver) turnText.text = "Game over";
            else if (!game.InMatch) turnText.text = "";
            else turnText.text = (tm == Rules.Black ? "● Black" : "○ White") + " to move — " + UIFactory.Esc(Short(game.NameOf(tm)));
            timerText.text = Clock(game.GameTime);
            if (game.ThinkingColor != 0)
            {
                int dots = (int)(Time.time * 3) % 4;
                thinking.text = UIFactory.Esc(Short(game.NameOf(game.ThinkingColor))) + " is thinking" + new string('.', dots) +
                                "  (" + game.AgentOf(game.ThinkingColor) + ", depth " + game.Config.depth + ")";
            }
            else thinking.text = game.IsHumanTurn ? "Your turn: click a glowing square." : game.Paused ? "Paused" : "";
            messageText.text = UIFactory.Esc(game.Message);
            if (game.Config.mode == GameMode.AIVsAI)
                seriesText.text = $"Game {game.SeriesIndex + 1} of {game.Config.seriesGames}   ·   {game.Config.profileA.heuristic} {game.SeriesWins[0]} : {game.SeriesWins[1]} {game.Config.profileB.heuristic}" +
                                  (game.SeriesWins[2] > 0 ? $"   ({game.SeriesWins[2]} draws)" : "");
            else seriesText.text = "";
            if (shownSerial != game.Moves.Count) { shownSerial = game.Moves.Count; historyText.text = History(); }
            if (undoBtn != null)
            {
                undoBtn.interactable = game.CanUndo;
                UIFactory.SetButtonLabel(hintBtn, "Hints: " + (game.Config.hints ? "On" : "Off") + " (H)");
                UIFactory.SetButtonLabel(pauseBtn, game.Paused ? "Resume" : "Pause");
                UIFactory.SetButtonLabel(speedBtn, "Speed: " + new[] { "Slow", "Normal", "Fast" }[game.Config.speed]);
                UIFactory.SetButtonLabel(camBtn, "Camera: " + (GameSettings.CameraMotion ? "Follow" : "Fixed"));
            }
            UpdateBubbles();
        }

        static string Short(string s) => s.Length > 26 ? s.Substring(0, 26) + "…" : s;

        protected void UpdateCards()
        {
            var b = game.Board;
            for (int s = 0; s < 2; s++)
            {
                var c = cards[s];
                int color = game.ColorOfSeat(s);
                var p = s == 0 ? game.Config.profileA : game.Config.profileB;
                bool human = game.IsHuman(color);
                c.name.text = UIFactory.Esc(human ? game.Config.playerName : p != null ? p.heuristic + " – " + p.title : "");
                c.role.text = human ? "You · " + (color == Rules.Black ? "Black" : "White") : p != null ? p.strategy : "";
                c.discIcon.color = color == Rules.Black ? Palette.Hex(0x0D0D10) : Palette.Ivory;
                c.discs.text = (color == Rules.Black ? b.BlackCount : b.WhiteCount).ToString();
                var st = game.Stats[color];
                c.clock.text = "Time " + Clock(st.clock) + (p != null && p.isPlaceholderModel ? "   ·   placeholder model" : "");
                c.stats.text = human ? (game.Config.mode == GameMode.HumanVsAI ? "Undos: " + game.Undos : "")
                    : st.aiMoves > 0 ? $"avg {st.AvgMs:0.0} ms/move · {st.nodes:N0} nodes · {EngineName(st.Engine)}" : "waiting for first move";
                bool active = game.InMatch && !game.GameOver && b.ToMove == color;
                float pulse = game.ThinkingColor == color ? 0.45f + 0.25f * Mathf.Sin(Time.time * 6f) : 0.32f;
                c.glow.color = (game.ThinkingColor == color ? Palette.EmeraldBright : Palette.Gold).WithAlpha(active ? pulse : 0f);
            }
        }

        static string EngineName(string e) => e == "python" ? "Python engine" : e == "csharp" ? "C# engine" : e == "mixed" ? "Python + C#" : e;

        string History()
        {
            var sb = new StringBuilder();
            var m = game.Moves;
            int start = Mathf.Max(0, (m.Count - 1) / 2 - 11) * 2;
            for (int i = start; i < m.Count; i += 2)
            {
                string a = m[i] < 0 ? "pass" : Rules.SquareName(m[i]);
                string bb = i + 1 < m.Count ? (m[i + 1] < 0 ? "pass" : Rules.SquareName(m[i + 1])) : "";
                sb.Append($"{i / 2 + 1,3}.  ● {a,-5}  ○ {bb}\n");
            }
            return sb.Length == 0 ? "<color=#A9BDB2>No moves yet.</color>" : sb.ToString();
        }

        protected void UpdateBubbles()
        {
            var cam = game.Cam;
            var canvasScale = ui.Canvas.transform.localScale.x;
            for (int s = 0; s < 2; s++)
            {
                var seat = game.Characters.seats[s];
                bool on = seat.go != null && seat.bubble != null && Time.time < seat.bubbleUntil;
                bubbles[s].gameObject.SetActive(on);
                if (!on) continue;
                var p = game.Characters.HeadScreen(s, cam);
                if (p.z < 0) { bubbles[s].gameObject.SetActive(false); continue; }
                bubbleTexts[s].text = UIFactory.Esc(seat.bubble);
                bubbles[s].anchoredPosition = new Vector2(Mathf.Clamp(p.x / canvasScale, 180, 1920 - 180), Mathf.Min(p.y / canvasScale, 860));
            }
        }
    }

    // =====================================================================================
    public class PauseScreen : UIScreen
    {
        public override bool Overlay => true;

        protected override void Build()
        {
            var dim = UIFactory.Img(root, "Dim", null, new Color(0, 0.02f, 0.01f, 0.65f), true);
            UIFactory.Stretch(dim.rectTransform);
            var p = UIFactory.Panel(root, "PausePanel", 700, 220, 520, 620, 0.95f);
            UIFactory.GoldFrame(p);
            UIFactory.Label(p, "Paused", 0, 30, 520, 70, 54, Palette.GoldLight, TextAnchor.MiddleCenter, true);
            float y = 130;
            UIFactory.Btn(p, "Resume", 70, y, 380, 66, () => game.TogglePause(), UIFactory.ButtonStyle.Green, "▶", 28); y += 86;
            UIFactory.Btn(p, "Restart", 70, y, 380, 66, () => game.Restart(), UIFactory.ButtonStyle.Dark, "↻", 28); y += 86;
            UIFactory.Btn(p, "Settings", 70, y, 380, 66, () => ui.Show(UIScreenId.Settings), UIFactory.ButtonStyle.Dark, "⚙", 28); y += 86;
            UIFactory.Btn(p, "How to Play", 70, y, 380, 66, () => ui.Show(UIScreenId.HowTo), UIFactory.ButtonStyle.Dark, "?", 28); y += 86;
            UIFactory.Btn(p, "Quit to Menu", 70, y, 380, 66, () => game.QuitToMenu(), UIFactory.ButtonStyle.Red, "⌂", 28);
        }

        public override void OnEscape() => game.TogglePause();
    }

    // =====================================================================================
    public class ReplayScreen : GameHUDController
    {
        Text posText, info;
        Button playBtn;

        protected override void Build()
        {
            cards[0] = PlayerCard.Build(root, 24, 24, false);
            cards[1] = PlayerCard.Build(root, 1496, 24, true);
            var top = UIFactory.Panel(root, "ReplayBanner", 640, 18, 640, 124, 0.88f);
            UIFactory.Label(top, "Replay", 20, 10, 300, 46, 32, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            posText = UIFactory.Label(top, "", 300, 10, 320, 46, 26, Color.white, TextAnchor.MiddleRight, true);
            info = UIFactory.Label(top, "", 20, 62, 600, 56, 19, Palette.Ivory, TextAnchor.UpperLeft);
            turnText = UIFactory.Label(root, "", 0, 0, 1, 1, 1, Color.clear);
            timerText = turnText; thinking = turnText; messageText = turnText; seriesText = turnText; pill = turnText;
            var hist = UIFactory.Panel(root, "History", 24, 600, 300, 340, 0.8f);
            UIFactory.Label(hist, "Moves", 16, 8, 268, 34, 24, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            historyText = UIFactory.Label(hist, "", 16, 46, 268, 286, 18, Palette.Ivory, TextAnchor.UpperLeft);
            float x = 520;
            UIFactory.Btn(root, "Start", x, 990, 150, 60, () => game.ReplayJump(0), UIFactory.ButtonStyle.Dark, "⏮", 22); x += 165;
            UIFactory.Btn(root, "Back", x, 990, 150, 60, () => game.ReplayStep(-1), UIFactory.ButtonStyle.Dark, "◀", 22); x += 165;
            playBtn = UIFactory.Btn(root, "Play", x, 990, 180, 60, () => game.ReplayAuto = !game.ReplayAuto, UIFactory.ButtonStyle.Green, "▶", 22); x += 195;
            UIFactory.Btn(root, "Next", x, 990, 150, 60, () => game.ReplayStep(1), UIFactory.ButtonStyle.Dark, "▶", 22); x += 165;
            UIFactory.Btn(root, "End", x, 990, 150, 60, () => game.ReplayJump(int.MaxValue), UIFactory.ButtonStyle.Dark, "⏭", 22); x += 165;
            UIFactory.Btn(root, "Close", 1660, 990, 200, 60, () => { game.QuitToMenu(); ui.Show(UIScreenId.History); }, UIFactory.ButtonStyle.Ghost, "✕", 22);
            bubbles = new RectTransform[0];
        }

        public override void OnShow()
        {
            PortraitStudio.Instance.BeginScreen();
            cards[0].portrait.texture = PortraitStudio.Instance.Get(game.Config.profileA, false);
            cards[1].portrait.texture = PortraitStudio.Instance.Get(game.Config.profileB, false);
        }

        public override void OnEscape() { game.QuitToMenu(); ui.Show(UIScreenId.History); }

        public override void Tick()
        {
            var r = game.ReplayRecord;
            if (r == null) return;
            UpdateCards();
            for (int s = 0; s < 2; s++)
            {
                cards[s].name.text = UIFactory.Esc(s == 0 ? r.blackName : r.whiteName);
                cards[s].stats.text = s == 0 ? $"avg {r.blackAvgMs:0.0} ms/move" : $"avg {r.whiteAvgMs:0.0} ms/move";
                cards[s].clock.text = "";
            }
            posText.text = $"Move {game.ReplayPos} / {r.moves.Count}";
            info.text = $"{r.timestamp} · {r.mode} · depth {r.depth} · engine {r.engine}\nResult: {UIFactory.Esc(r.result)} ({r.blackDiscs}–{r.whiteDiscs})";
            UIFactory.SetButtonLabel(playBtn, game.ReplayAuto ? "Pause" : "Play");
            var sb = new StringBuilder();
            int start = Mathf.Max(0, (game.ReplayPos - 1) / 2 - 11) * 2;
            for (int i = start; i < game.ReplayPos; i += 2)
            {
                string a = r.moves[i] < 0 ? "pass" : Rules.SquareName(r.moves[i]);
                string b = i + 1 < game.ReplayPos ? (r.moves[i + 1] < 0 ? "pass" : Rules.SquareName(r.moves[i + 1])) : "";
                sb.Append($"{i / 2 + 1,3}.  ● {a,-5}  ○ {b}\n");
            }
            historyText.text = sb.ToString();
        }
    }
}
