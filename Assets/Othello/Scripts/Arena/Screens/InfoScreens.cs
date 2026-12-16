// InfoScreens.cs - Statistics Dashboard, Game History (with Replay), Settings and How to Play.
// Statistics only show numbers read from real files: the Python experiment CSVs
// (results/ai_vs_ai_summary.csv, overall_ranking.csv, human_vs_ai.csv, charts/*.png) and this PC's
// saved matches. Nothing is invented; missing data is shown as missing.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace OthelloArena
{
    public static class Csv
    {
        public static List<Dictionary<string, string>> Read(string path)
        {
            var rows = new List<Dictionary<string, string>>();
            if (path == null || !File.Exists(path)) return null;
            var lines = File.ReadAllLines(path);
            if (lines.Length == 0) return rows;
            var head = Split(lines[0]);
            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                var f = Split(lines[i]);
                var d = new Dictionary<string, string>();
                for (int k = 0; k < head.Count; k++) d[head[k]] = k < f.Count ? f[k] : "";
                rows.Add(d);
            }
            return rows;
        }

        public static List<string> Split(string line)
        {
            var outp = new List<string>();
            var sb = new StringBuilder();
            bool q = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (q)
                {
                    if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else if (c == '"') q = false;
                    else sb.Append(c);
                }
                else if (c == '"') q = true;
                else if (c == ',') { outp.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(c);
            }
            outp.Add(sb.ToString());
            return outp;
        }
    }

    // =====================================================================================
    public class StatsScreen : UIScreen
    {
        RectTransform body;
        Action<int> tabs;
        int tab;
        List<string> charts = new List<string>();
        int chartIdx;
        Texture2D chartTex;
        string source;

        protected override void Build()
        {
            var shade = UIFactory.Img(root, "Shade", null, new Color(0, 0.03f, 0.02f, 0.55f));
            UIFactory.Stretch(shade.rectTransform);
            UIFactory.Logo(root, 50, 30, 0.8f);
            UIFactory.TitleBanner(root, "Statistics Dashboard", "Real results from the Python experiment and your games", 960, 24);
            tabs = UIFactory.Choice(root, 200, 172, 1520, 58, new[] { "AI Tournament (600 games)", "Human vs AI", "Charts", "Games on this PC" }, 0, k => { tab = k; Refresh(); }, 22);
            body = UIFactory.Panel(root, "Body", 200, 246, 1520, 710, 0.9f);
            UIFactory.Btn(root, "Back", 80, 980, 280, 64, () => ui.Back(), UIFactory.ButtonStyle.Dark, "←", 26);
        }

        static string ResultsDir(out string label)
        {
            string py = APIClient.FindPythonProject();
            if (py != null && Directory.Exists(Path.Combine(py, "results"))) { label = Path.Combine(py, "results"); return label; }
            string sa = Path.Combine(Application.streamingAssetsPath, "results");
            label = sa + " (copy made at build time)";
            return Directory.Exists(sa) ? sa : null;
        }

        public override void OnShow() { tabs(tab); Refresh(); }

        void Clear()
        {
            for (int i = body.childCount - 1; i >= 0; i--)
            {
                var c = body.GetChild(i);
                if (c.name != "Shade" && c.name != "GoldBorder") UnityEngine.Object.Destroy(c.gameObject);
            }
        }

        void Refresh()
        {
            Clear();
            string dir = ResultsDir(out source);
            switch (tab)
            {
                case 0: Tournament(dir); break;
                case 1: HumanGames(dir); break;
                case 2: Charts(dir); break;
                default: Local(); break;
            }
        }

        static float F(Dictionary<string, string> r, string k)
        {
            return r.TryGetValue(k, out var v) && float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var f) ? f : 0f;
        }

        void Missing(string what)
        {
            UIFactory.Label(body, what, 40, 40, 1440, 600, 26, Palette.Muted, TextAnchor.UpperLeft, true, FontStyle.Italic);
        }

        void Tournament(string dir)
        {
            var summary = Csv.Read(dir == null ? null : Path.Combine(dir, "ai_vs_ai_summary.csv"));
            var ranking = Csv.Read(dir == null ? null : Path.Combine(dir, "overall_ranking.csv"));
            if (summary == null || ranking == null)
            {
                Missing("No tournament results found.\nRun  python experiment.py  and  python analyze.py  in Othello_AI/othello_ai to create them.");
                return;
            }
            UIFactory.Label(body, "Overall ranking (each agent played 300 games)", 40, 22, 700, 36, 26, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            float y = 70;
            foreach (var r in ranking)
            {
                string h = r["heuristic"];
                var p = Roster.ForHeuristic(h);
                float rate = F(r, "win_rate_%");
                UIFactory.Label(body, $"{h} – {p.title}", 40, y, 270, 40, 22, Color.white, TextAnchor.MiddleLeft, true);
                var track = UIFactory.Img(body, "Track", UIFactory.RoundedSmall, new Color(0, 0, 0, 0.4f));
                UIFactory.Place(track.rectTransform, 320, y + 6, 360, 28);
                var bar = UIFactory.Img(body, "Bar", UIFactory.RoundedSmall, p.Colors.main == Palette.Hex(0x121214) ? Palette.Gold : p.Colors.accent);
                UIFactory.Place(bar.rectTransform, 320, y + 6, Mathf.Max(8, 360 * rate / 100f), 28);
                UIFactory.Label(body, $"{rate:0.0}%", 690, y, 90, 40, 22, Palette.GoldLight, TextAnchor.MiddleLeft, true);
                UIFactory.Label(body, $"W {r["wins"]}  L {r["losses"]}  D {r["draws"]}  ·  W/L {r["win_loss_ratio"]}  ·  {F(r, "avg_move_ms"):0.0} ms/move  ·  {F(r, "avg_nodes_per_game"):N0} nodes/game",
                    40, y + 36, 760, 28, 17, Palette.Muted);
                y += 84;
            }
            UIFactory.Label(body, "Pairings (100 games each, colours alternate)", 830, 22, 660, 36, 26, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            var sb = new StringBuilder();
            sb.Append("<b>Pairing        A wins   B wins   Draws   A win %   avg disc margin (A)</b>\n");
            foreach (var r in summary)
                sb.Append($"{r["pairing"],-13}  {r["A_wins"],7}  {r["B_wins"],8}  {r["draws"],6}  {r["A_win_rate_%"],8}  {r["avg_disc_margin_for_A"],12}\n");
            var t = UIFactory.Label(body, sb.ToString(), 830, 70, 660, 330, 20, Palette.Ivory, TextAnchor.UpperLeft);
            t.font = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Courier New" }, 20);
            // H4 version comparison, only if the original results are present
            string v1 = dir == null ? null : Path.Combine(Path.GetDirectoryName(dir.TrimEnd('/', '\\')) ?? "", "results_v1", "overall_ranking.csv");
            var old = Csv.Read(v1);
            string cmp = "";
            if (old != null)
            {
                var o4 = old.FirstOrDefault(r => r["heuristic"] == "H4");
                var n4 = ranking.FirstOrDefault(r => r["heuristic"] == "H4");
                if (o4 != null && n4 != null)
                    cmp = $"H4 upgrade: original static Positional Weights won {o4["win_rate_%"]}% of its 300 games; the new Adaptive Hybrid H4 wins {n4["win_rate_%"]}%.\n" +
                          "H1, H2 and H3 results are identical in both runs (same seeds, same search decisions).";
            }
            UIFactory.Label(body, cmp, 830, 420, 660, 110, 19, Palette.GoldLight, TextAnchor.UpperLeft, false, FontStyle.Italic);
            UIFactory.Label(body, "Settings: depth 4, 4 random opening plies, base seed 2026, Minimax + Alpha-Beta.\nSource: " + source,
                40, 610, 1440, 70, 17, Palette.Muted, TextAnchor.UpperLeft);
        }

        void HumanGames(string dir)
        {
            string path = Path.Combine(MatchHistory.ResultsDir, "human_vs_ai.csv");
            var rows = Csv.Read(path);
            if (rows == null || rows.Count == 0)
            {
                Missing("No Human vs AI games recorded yet.\nPlay against each of the four agents: every finished game adds one row to\n" + path +
                        "\n\nThese numbers are never invented — this table fills only from real games.");
                return;
            }
            UIFactory.Label(body, "Your results against each AI", 40, 22, 900, 36, 26, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            float y = 80;
            foreach (var h in new[] { "H1", "H2", "H3", "H4" })
            {
                var g = rows.Where(r => r["ai_heuristic"] == h).ToList();
                var p = Roster.ForHeuristic(h);
                int w = g.Count(r => r["result"] == "Human win"), l = g.Count(r => r["result"] == "AI win"), d = g.Count(r => r["result"] == "Draw");
                string avg = g.Count > 0 ? $"avg score {g.Average(r => F(r, "human_discs")):0.0} – {g.Average(r => F(r, "ai_discs")):0.0}" : "not played yet";
                UIFactory.Label(body, $"{h} – {p.title}", 40, y, 330, 44, 24, Color.white, TextAnchor.MiddleLeft, true);
                UIFactory.Label(body, $"games {g.Count}   ·   you won {w}   ·   lost {l}   ·   draws {d}   ·   {avg}", 380, y, 1100, 44, 22, Palette.Ivory);
                y += 70;
            }
            UIFactory.Label(body, "Source: " + path, 40, 640, 1440, 40, 17, Palette.Muted);
        }

        void Charts(string dir)
        {
            charts = new List<string>();
            if (dir != null && Directory.Exists(Path.Combine(dir, "charts")))
                charts = Directory.GetFiles(Path.Combine(dir, "charts"), "*.png").OrderBy(s => s).ToList();
            if (charts.Count == 0) { Missing("No charts yet. Run  python analyze.py  in Othello_AI/othello_ai."); return; }
            chartIdx = Mathf.Clamp(chartIdx, 0, charts.Count - 1);
            var img = ScreenKit.Raw(body, 260, 20, 1000, 600);
            if (chartTex == null) chartTex = new Texture2D(2, 2);
            chartTex.LoadImage(File.ReadAllBytes(charts[chartIdx]));
            img.texture = chartTex;
            float aspect = (float)chartTex.width / chartTex.height;
            img.rectTransform.sizeDelta = aspect > 1000f / 600f ? new Vector2(1000, 1000 / aspect) : new Vector2(600 * aspect, 600);
            UIFactory.Label(body, Path.GetFileName(charts[chartIdx]) + $"   ({chartIdx + 1} / {charts.Count})", 260, 630, 1000, 30, 20, Palette.GoldLight, TextAnchor.MiddleCenter);
            UIFactory.Btn(body, "Previous", 40, 290, 190, 60, () => { chartIdx = (chartIdx + charts.Count - 1) % charts.Count; Refresh(); }, UIFactory.ButtonStyle.Dark, "◀", 22);
            UIFactory.Btn(body, "Next", 1290, 290, 190, 60, () => { chartIdx = (chartIdx + 1) % charts.Count; Refresh(); }, UIFactory.ButtonStyle.Dark, "▶", 22);
        }

        void Local()
        {
            var all = MatchHistory.All;
            if (all.Count == 0) { Missing("No games played on this PC yet."); return; }
            int hv = all.Count(r => r.mode == "Human vs AI"), av = all.Count - hv;
            UIFactory.Label(body, $"Saved games: {all.Count}   ·   Human vs AI: {hv}   ·   AI vs AI: {av}", 40, 22, 1400, 40, 26, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            var sb = new StringBuilder();
            foreach (var h in new[] { "H1", "H2", "H3", "H4" })
            {
                var games = all.Where(r => r.blackAgent == h || r.whiteAgent == h).ToList();
                int wins = games.Count(r => (r.blackAgent == h && r.blackDiscs > r.whiteDiscs) || (r.whiteAgent == h && r.whiteDiscs > r.blackDiscs));
                double ms = games.Count > 0 ? games.Average(r => r.blackAgent == h ? r.blackAvgMs : r.whiteAvgMs) : 0;
                sb.Append($"{h} – {Roster.ForHeuristic(h).title}:  {games.Count} games, {wins} wins, avg thinking {ms:0.0} ms/move\n");
            }
            UIFactory.Label(body, sb.ToString(), 40, 90, 1440, 300, 24, Palette.Ivory, TextAnchor.UpperLeft);
            UIFactory.Label(body, "From " + Path.Combine(Application.persistentDataPath, "match_history.json") +
                                  "\nThese are demonstration games; the assignment results are the Python tournament.", 40, 620, 1440, 60, 17, Palette.Muted, TextAnchor.UpperLeft);
        }
    }

    // =====================================================================================
    public class HistoryScreen : UIScreen
    {
        RectTransform list;
        Text empty;

        protected override void Build()
        {
            var shade = UIFactory.Img(root, "Shade", null, new Color(0, 0.03f, 0.02f, 0.5f));
            UIFactory.Stretch(shade.rectTransform);
            UIFactory.Logo(root, 50, 30, 0.8f);
            UIFactory.TitleBanner(root, "Game History & Replay", "Every finished game is saved — watch it again move by move", 960, 24);
            list = UIFactory.ScrollList(root, 200, 180, 1520, 770, 8);
            empty = UIFactory.Label(root, "No saved games yet. Finish a game and it will appear here.", 200, 500, 1520, 60, 28, Palette.Muted, TextAnchor.MiddleCenter, true, FontStyle.Italic);
            UIFactory.Btn(root, "Back", 80, 980, 280, 64, () => ui.Back(), UIFactory.ButtonStyle.Dark, "←", 26);
        }

        public override void OnShow()
        {
            foreach (Transform c in list) UnityEngine.Object.Destroy(c.gameObject);
            var all = MatchHistory.All;
            empty.gameObject.SetActive(all.Count == 0);
            for (int i = all.Count - 1; i >= 0 && i >= all.Count - 60; i--)
            {
                var r = all[i];
                var row = UIFactory.Img(list, "Row", UIFactory.Rounded, Palette.Hex(0x0A2A1E, 0.9f));
                row.rectTransform.sizeDelta = new Vector2(0, 76);
                UIFactory.Label(row.transform, r.timestamp, 20, 8, 220, 30, 20, Palette.GoldLight);
                UIFactory.Label(row.transform, r.mode + " · depth " + r.depth, 20, 38, 240, 30, 17, Palette.Muted);
                UIFactory.Label(row.transform, $"● {UIFactory.Esc(r.blackName)}   vs   ○ {UIFactory.Esc(r.whiteName)}", 260, 8, 760, 30, 22, Color.white, TextAnchor.MiddleLeft, true);
                int moves = r.moves.Count(m => m >= 0);
                UIFactory.Label(row.transform, $"{UIFactory.Esc(r.result)}   ·   {r.blackDiscs}–{r.whiteDiscs}   ·   {moves} moves   ·   {r.seconds:0}s   ·   engine {r.engine}", 260, 40, 900, 30, 18, Palette.Ivory);
                var rec = r;
                UIFactory.Btn(row.transform, "Replay", 1280, 12, 200, 52, () => game.StartReplay(rec), UIFactory.ButtonStyle.Green, "⟲", 22);
            }
        }
    }

    // =====================================================================================
    public class SettingsScreen : UIScreen
    {
        Text backend, path;

        protected override void Build()
        {
            var shade = UIFactory.Img(root, "Shade", null, new Color(0, 0.03f, 0.02f, 0.55f));
            UIFactory.Stretch(shade.rectTransform);
            UIFactory.Logo(root, 50, 30, 0.8f);
            UIFactory.TitleBanner(root, "Settings", "Sound, visuals, gameplay and the Python AI service", 960, 24);
            var p = UIFactory.Panel(root, "Audio", 200, 190, 740, 760);
            UIFactory.Label(p, "Sound", 30, 18, 600, 44, 32, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            Row(p, "Master volume", 80); UIFactory.Sld(p, 300, 88, 400, GameSettings.MasterVolume, v => { GameSettings.MasterVolume = v; AudioManager.Instance?.ApplyVolumes(); });
            Row(p, "Music", 140); UIFactory.Sld(p, 300, 148, 400, GameSettings.MusicVolume, v => { GameSettings.MusicVolume = v; AudioManager.Instance?.ApplyVolumes(); });
            Row(p, "Effects", 200); UIFactory.Sld(p, 300, 208, 400, GameSettings.SfxVolume, v => { GameSettings.SfxVolume = v; AudioManager.Instance?.ApplyVolumes(); });
            UIFactory.Label(p, "Visuals", 30, 270, 600, 44, 32, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            Row(p, "Quality", 330);
            UIFactory.Choice(p, 300, 328, 400, 50, new[] { "Low", "Medium", "High" }, GameSettings.Quality, k => { GameSettings.Quality = k; game.Env.SetQuality(k); });
            Row(p, "Camera motion", 400);
            UIFactory.Choice(p, 300, 398, 400, 50, new[] { "On", "Off" }, GameSettings.CameraMotion ? 0 : 1, k => GameSettings.CameraMotion = k == 0);
            Row(p, "Animation speed", 470);
            UIFactory.Choice(p, 300, 468, 400, 50, new[] { "Calm", "Normal", "Quick" }, GameSettings.AnimSpeed < 0.9f ? 0 : GameSettings.AnimSpeed > 1.1f ? 2 : 1,
                k => GameSettings.AnimSpeed = k == 0 ? 0.7f : k == 1 ? 1f : 1.5f);
            Row(p, "Window", 540);
            UIFactory.Choice(p, 300, 538, 400, 50, new[] { "Windowed", "Fullscreen" }, Screen.fullScreen ? 1 : 0, k =>
            {
                if (k == 1) Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
                else Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            });
            Row(p, "Move hints", 610);
            UIFactory.Choice(p, 300, 608, 400, 50, new[] { "On", "Off" }, GameSettings.ShowHints ? 0 : 1, k => { GameSettings.ShowHints = k == 0; if (game.InMatch) game.SetHints(k == 0); });

            var q = UIFactory.Panel(root, "AI", 980, 190, 740, 760);
            UIFactory.Label(q, "AI engine", 30, 18, 600, 44, 32, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            Row(q, "Use Python AI", 80);
            UIFactory.Choice(q, 300, 78, 400, 50, new[] { "On", "Off" }, GameSettings.UsePython ? 0 : 1, k => { GameSettings.UsePython = k == 0; APIClient.Instance.Reconnect(); });
            backend = UIFactory.Label(q, "", 30, 150, 680, 70, 22, Palette.Ivory, TextAnchor.UpperLeft);
            UIFactory.Btn(q, "Reconnect / start Python", 30, 230, 420, 58, () => APIClient.Instance.Reconnect(), UIFactory.ButtonStyle.Dark, "↻", 22);
            path = UIFactory.Label(q, "", 30, 310, 680, 120, 18, Palette.Muted, TextAnchor.UpperLeft);
            UIFactory.Label(q, "How it works: the game sends the board to the local FastAPI service (server.py) at http://127.0.0.1:8765, " +
                               "which runs your Python Minimax + Alpha-Beta with the chosen heuristic. If the service cannot be reached, " +
                               "the game uses its C# port of the same search (checked against 500 Python reference values) and says so on screen.",
                30, 440, 680, 200, 19, Palette.Muted, TextAnchor.UpperLeft);
            UIFactory.Btn(root, "Back", 80, 980, 280, 64, () => ui.Back(), UIFactory.ButtonStyle.Dark, "←", 26);
        }

        static void Row(Transform p, string label, float y) => UIFactory.Label(p, label, 30, y, 260, 40, 24, Color.white, TextAnchor.MiddleLeft, true);

        public override void Tick()
        {
            var api = APIClient.Instance;
            backend.text = "Status: " + api.StatusLabel + (string.IsNullOrEmpty(api.Detail) ? "" : "\n" + UIFactory.Esc(api.Detail));
            path.text = "Python project: " + (api.PythonProjectDir ?? "not found (put Othello_AI/othello_ai next to the game, or set OTHELLO_AI_DIR)") +
                        "\nHuman vs AI results: " + Path.Combine(MatchHistory.ResultsDir, "human_vs_ai.csv");
        }
    }

    // =====================================================================================
    public class HowToScreen : UIScreen
    {
        Text pageTitle, pageBody, pageNo;
        RectTransform diagram;
        int page;
        static readonly (string title, string body)[] Pages =
        {
            ("Goal", "Othello is played on an 8×8 board with discs that are black on one side and ivory on the other.\n\n" +
                     "Black moves first. The game starts with four discs in the centre.\n\n" +
                     "At the end, the player with MORE discs of their colour wins."),
            ("Making a move", "Place a disc so that it traps one or more straight lines of your opponent's discs between the new disc and " +
                              "another disc of yours — horizontally, vertically or diagonally.\n\n" +
                              "Every trapped disc is flipped to your colour. A move that flips nothing is not allowed.\n\n" +
                              "In the game, glowing gold squares show your legal moves (turn hints on or off with H)."),
            ("Passing and the end", "If you have no legal move, you must pass and your opponent plays again.\n\n" +
                                    "The game ends when neither player can move (usually when the board is full). Discs are counted and the winner is announced."),
            ("Controls", "Mouse: hover a square to preview, left-click to play.\n\nU – undo your last move (Human vs AI)\nH – show / hide move hints\n" +
                         "Esc – pause menu (or back in menus)\nF12 – save a screenshot\n\nAI vs AI: pause / resume, game speed and camera follow are on the bottom bar."),
            ("The four AI masters", "H1 The Collector – Piece Count: wants the most discs right now.\n" +
                                    "H2 The Navigator – Mobility: keeps many moves for herself, few for you.\n" +
                                    "H3 The Guardian – Corner & Safety: takes corners, avoids squares next to empty corners.\n" +
                                    "H4 The Grandmaster – Adaptive Hybrid: mixes position, mobility, corners, stable discs, frontier discs and disc count, " +
                                    "with different weights in the opening, middle game and endgame.\n\nA character's look never changes how it plays."),
            ("How the AI thinks", "Every agent uses the same Minimax search with Alpha-Beta pruning (default depth 4): it imagines its moves, your best replies, " +
                                  "its replies to those, and scores the positions at the end with its heuristic.\n\n" +
                                  "Alpha-Beta skips branches that cannot change the decision, and move ordering plus a transposition table make it faster " +
                                  "without changing the chosen move.\n\nThe moves come from your Python engine through a local FastAPI service."),
        };

        protected override void Build()
        {
            var shade = UIFactory.Img(root, "Shade", null, new Color(0, 0.03f, 0.02f, 0.55f));
            UIFactory.Stretch(shade.rectTransform);
            UIFactory.Logo(root, 50, 30, 0.8f);
            UIFactory.TitleBanner(root, "How to Play", "Learn Othello and meet the AI masters", 960, 24);
            var p = UIFactory.Panel(root, "Page", 260, 190, 1400, 740);
            UIFactory.GoldFrame(p);
            pageTitle = UIFactory.Label(p, "", 50, 30, 900, 60, 44, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            pageBody = UIFactory.Label(p, "", 50, 110, 820, 580, 27, Palette.Ivory, TextAnchor.UpperLeft);
            pageNo = UIFactory.Label(p, "", 1100, 30, 260, 60, 24, Palette.Muted, TextAnchor.MiddleRight);
            diagram = UIFactory.Node("Diagram", p);
            UIFactory.Place(diagram, 930, 150, 420, 420);
            UIFactory.Btn(root, "Back", 80, 980, 280, 64, () => ui.Back(), UIFactory.ButtonStyle.Dark, "←", 26);
            UIFactory.Btn(root, "Previous", 1180, 980, 220, 64, () => { page = (page + Pages.Length - 1) % Pages.Length; Show(); }, UIFactory.ButtonStyle.Dark, "◀", 24);
            UIFactory.Btn(root, "Next", 1420, 980, 220, 64, () => { page = (page + 1) % Pages.Length; Show(); }, UIFactory.ButtonStyle.Green, "▶", 24);
        }

        public override void OnShow() => Show();

        void Show()
        {
            pageTitle.text = Pages[page].title;
            pageBody.text = Pages[page].body;
            pageNo.text = $"Page {page + 1} / {Pages.Length}";
            foreach (Transform c in diagram) UnityEngine.Object.Destroy(c.gameObject);
            if (page > 2) return;
            // mini board: page 0 start position, page 1 a move that flips, page 2 empty corner example
            var bg = UIFactory.Img(diagram, "Board", UIFactory.RoundedSmall, Palette.Hex(0x116B46));
            UIFactory.Stretch(bg.rectTransform);
            var frame = UIFactory.Img(diagram, "Frame", UIFactory.OutlineSprite, Palette.Gold);
            UIFactory.Stretch(frame.rectTransform, -6, -6, -6, -6);
            var pos = OthelloCore.Board.Initial;
            int highlight = -1;
            if (page >= 1) { highlight = 19; pos = pos.Play(19); }   // d3 flips d4
            if (page == 2) pos = pos.Play(18).Play(17);
            float cell = 420f / 8;
            for (int i = 0; i <= 8; i++)
            {
                var l1 = UIFactory.Img(diagram, "L", null, new Color(0, 0, 0, 0.35f)); UIFactory.Place(l1.rectTransform, i * cell - 1, 0, 2, 420);
                var l2 = UIFactory.Img(diagram, "L", null, new Color(0, 0, 0, 0.35f)); UIFactory.Place(l2.rectTransform, 0, i * cell - 1, 420, 2);
            }
            for (int sq = 0; sq < 64; sq++)
            {
                int c = pos.Cell(sq);
                if (c == 0) continue;
                var d = UIFactory.Img(diagram, "D", UIFactory.Circle, c == OthelloCore.Rules.Black ? Palette.Hex(0x101014) : Palette.Ivory);
                UIFactory.Place(d.rectTransform, (sq % 8) * cell + 6, (sq / 8) * cell + 6, cell - 12, cell - 12);
                if (sq == highlight)
                {
                    var g = UIFactory.Img(diagram, "G", UIFactory.OutlineThin, Palette.RedBright);
                    UIFactory.Place(g.rectTransform, (sq % 8) * cell + 2, (sq / 8) * cell + 2, cell - 4, cell - 4);
                }
            }
        }
    }
}
