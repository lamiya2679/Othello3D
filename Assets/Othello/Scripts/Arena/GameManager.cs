// GameManager.cs - the heart of OTHELLO 3D: Emerald Strategy Arena.
// Builds the arena at start, runs matches (Human vs AI, AI vs AI series, replays), applies moves with
// the real rules (OthelloCore), asks AIPlayerController for AI moves, and raises events for the UI,
// characters, camera and sound. Character appearance never touches the AI: only the heuristic id does.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using OthelloCore;
using UnityEngine;

namespace OthelloArena
{
    public enum GameMode { HumanVsAI, AIVsAI, Replay }

    public class MatchConfig
    {
        public GameMode mode = GameMode.HumanVsAI;
        public string agentA = "Human", agentB = "H4";   // seat 0 (left) and seat 1 (right)
        public CharacterProfile profileA, profileB;
        public bool aIsBlack = true;                       // colour of seat 0 in the first game
        public int depth = 4;
        public string playerName = "Player";
        public int seriesGames = 1;                        // AI vs AI tournament length
        public int speed = 1;                              // 0 slow, 1 normal, 2 fast
        public bool hints = true;
    }

    public class SideStats
    {
        public double ms; public int aiMoves; public long nodes; public float clock;
        public bool usedPython, usedCSharp;
        public double AvgMs => aiMoves > 0 ? ms / aiMoves : 0;
        public string Engine => usedPython && usedCSharp ? "mixed" : usedPython ? "python" : usedCSharp ? "csharp" : "-";
    }

    public class GameOverInfo
    {
        public int winnerColor, blackDiscs, whiteDiscs, winnerSeat = -1;
        public string title, detail, csvPath;
        public MatchRecord record;
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        [Header("Assets made by Tools > Othello > Setup Emerald Arena")]
        public ArenaMaterials materials;
        public RuntimeAnimatorController characterController;

        // world
        public EnvironmentManager Env { get; private set; }
        public OthelloBoard3D Board3D { get; private set; }
        public AICharacterManager Characters { get; private set; }
        public SceneManagerController UI { get; private set; }
        public AIPlayerController AI { get; private set; }
        public HumanPlayerController Human { get; private set; }
        public Camera Cam { get; private set; }

        // match state
        public MatchConfig Config { get; private set; } = new MatchConfig();
        public Board Board { get; private set; } = Board.Initial;
        public readonly List<int> Moves = new List<int>();
        public readonly SideStats[] Stats = { new SideStats(), new SideStats(), new SideStats() };   // index by colour (1, 2)
        public bool InMatch { get; private set; }
        public bool Paused { get; private set; }
        public bool Busy { get; private set; }
        public int ThinkingColor { get; private set; }     // colour of the AI currently searching, 0 = none
        public bool GameOver { get; private set; }
        public float GameTime { get; private set; }
        public string Message { get; private set; } = "";
        public double LastEval { get; private set; }
        public int Undos { get; private set; }
        public int SeriesIndex { get; private set; }
        public readonly int[] SeriesWins = new int[3];        // seat 0, seat 1, draws
        public GameOverInfo LastResult { get; private set; }
        public MatchRecord ReplayRecord { get; private set; }
        public int ReplayPos { get; private set; }
        public bool ReplayAuto { get; set; }

        public event Action OnMatchStarted, OnBoardChanged, OnGameOver;

        int seatOfBlack;                       // 0 or 1
        int gameId;
        readonly System.Random rng = new System.Random();
        readonly List<(Board board, int moves)> undo = new List<(Board, int)>();
        readonly double[] lastValueBySeat = { double.NaN, double.NaN };
        float replayTimer;
        string shotDir;

        public int SeatOf(int color) => color == Rules.Black ? seatOfBlack : 1 - seatOfBlack;
        public int ColorOfSeat(int seat) => seat == seatOfBlack ? Rules.Black : Rules.White;
        public string AgentOf(int color) => SeatOf(color) == 0 ? Config.agentA : Config.agentB;
        public CharacterProfile ProfileOf(int color) => SeatOf(color) == 0 ? Config.profileA : Config.profileB;
        public bool IsHuman(int color) => Config.mode == GameMode.HumanVsAI && AgentOf(color) == "Human";
        public bool IsHumanTurn => InMatch && !GameOver && !Paused && !Busy && ThinkingColor == 0 && Config.mode == GameMode.HumanVsAI
                                   && IsHuman(Board.ToMove) && Board.HasMoves(Board.ToMove);
        public string NameOf(int color)
        {
            if (IsHuman(color)) return Config.playerName;
            var p = ProfileOf(color);
            return p != null ? p.DisplayName : AgentOf(color);
        }

        // ------------------------------------------------------------------ setup
        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
        }

        void Start()
        {
            int boardLayer = LayerMask.NameToLayer("Board"); if (boardLayer < 0) boardLayer = 0;
            int portraitLayer = LayerMask.NameToLayer("Portrait"); if (portraitLayer < 0) portraitLayer = 31;

            gameObject.AddComponent<AudioManager>();
            gameObject.AddComponent<APIClient>();
            AI = gameObject.AddComponent<AIPlayerController>();

            Env = new GameObject("EmeraldArena").AddComponent<EnvironmentManager>();
            Env.Build(materials);
            Board3D = new GameObject("OthelloBoard3D").AddComponent<OthelloBoard3D>();
            Board3D.transform.SetParent(Env.tableTop, false);
            Board3D.Build(materials, boardLayer);
            Board3D.ShowBoard(Board.Initial);
            Characters = new GameObject("Characters").AddComponent<AICharacterManager>();
            Characters.Init(materials, characterController);
            new GameObject("PortraitStudio").AddComponent<PortraitStudio>().Init(materials, characterController, portraitLayer);

            Cam = Camera.main;
            if (Cam == null) Cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            Cam.cullingMask &= ~(1 << portraitLayer);
            Human = gameObject.AddComponent<HumanPlayerController>();
            Human.game = this; Human.board3D = Board3D; Human.cam = Cam;

            UI = gameObject.AddComponent<SceneManagerController>();
            UI.Init(this);
            Env.SetQuality(GameSettings.Quality);
            StartCoroutine(RefreshProbeSoon());

            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-arenaShots") shotDir = args[i + 1];
            if (shotDir != null) StartCoroutine(AutoShots());
        }

        IEnumerator RefreshProbeSoon()
        {
            yield return null; yield return null;
            Env.RefreshReflections();
        }

        // ------------------------------------------------------------------ matches
        public void StartMatch(MatchConfig cfg)
        {
            Config = cfg;
            SeriesIndex = 0;
            SeriesWins[0] = SeriesWins[1] = SeriesWins[2] = 0;
            BeginGame(true);
        }

        public void NextSeriesGame()
        {
            SeriesIndex++;
            BeginGame(false);
        }

        public bool SeriesFinished => Config.mode != GameMode.AIVsAI || SeriesIndex + 1 >= Config.seriesGames;

        void BeginGame(bool walkIn)
        {
            gameId++;
            StopAllCoroutines();
            Board = Board.Initial;
            Moves.Clear(); undo.Clear();
            for (int i = 0; i < 3; i++) Stats[i] = new SideStats();
            lastValueBySeat[0] = lastValueBySeat[1] = double.NaN;
            Undos = 0; GameTime = 0; GameOver = false; Paused = false; Busy = false; ThinkingColor = 0; LastEval = 0;
            LastResult = null; ReplayRecord = null;
            // colours alternate between games of a series, like the Python experiment
            bool aBlack = Config.aIsBlack ^ (SeriesIndex % 2 == 1);
            seatOfBlack = aBlack ? 0 : 1;
            InMatch = true;
            Board3D.ClearOverlays();
            Board3D.ShowBoard(Board);
            Characters.Setup(Config.profileA, Config.mode == GameMode.HumanVsAI, Config.profileB, false, walkIn);
            Message = walkIn ? "The challengers enter the arena..." : "Game " + (SeriesIndex + 1) + " of " + Config.seriesGames;
            UI.Show(UIScreenId.Playing);
            UI.Director.SetPose(CamPose.Gameplay, false);
            OnMatchStarted?.Invoke();
            Busy = true;
            StartCoroutine(Ready(walkIn ? 2.6f : 0.6f, gameId));
        }

        IEnumerator Ready(float delay, int id)
        {
            yield return new WaitForSeconds(delay);
            if (id != gameId) yield break;
            Busy = false;
            Message = "";
            RefreshHints();
            OnBoardChanged?.Invoke();
        }

        void Update()
        {
            if (Config.mode == GameMode.Replay && ReplayRecord != null)
            {
                if (ReplayAuto && !Busy)
                {
                    replayTimer += Time.deltaTime;
                    if (replayTimer > 0.9f) { replayTimer = 0; if (!ReplayStep(1)) ReplayAuto = false; }
                }
                return;
            }
            if (!InMatch || GameOver || Paused) return;
            GameTime += Time.deltaTime;
            if (!Busy) Stats[Board.ToMove].clock += Time.deltaTime;
            if (Busy || ThinkingColor != 0) return;

            if (Board.IsGameOver) { FinishGame(); return; }
            int color = Board.ToMove;
            if (!Board.HasMoves(color))
            {
                StartCoroutine(Pass(color, gameId));
                return;
            }
            if (!IsHuman(color)) StartCoroutine(AITurn(color, gameId));
        }

        IEnumerator Pass(int color, int id)
        {
            Busy = true;
            Message = NameOf(color) + " has no legal move and must pass.";
            Moves.Add(-1);
            Characters.React(SeatOf(color), Reaction.Surprised, 0.5f);
            yield return new WaitForSeconds(Config.mode == GameMode.AIVsAI && Config.speed == 2 ? 0.3f : 1.1f);
            if (id != gameId) yield break;
            Board = Board.PassTurn();
            Busy = false;
            RefreshHints();
            OnBoardChanged?.Invoke();
        }

        float MinThink => Config.mode == GameMode.AIVsAI ? (Config.speed == 0 ? 1.1f : Config.speed == 1 ? 0.55f : 0.05f) : 0.5f;
        float AnimSpeed => (Config.mode == GameMode.AIVsAI && Config.speed == 2 ? 2.2f : 1f) * GameSettings.AnimSpeed;

        IEnumerator AITurn(int color, int id)
        {
            ThinkingColor = color;
            int seat = SeatOf(color);
            Characters.React(seat, Reaction.Think, Config.mode == GameMode.AIVsAI ? 0.25f : 0.35f);
            if (Config.mode == GameMode.AIVsAI && GameSettings.CameraMotion && Config.speed < 2) UI.Director.SetPose(CamPose.Focus, true);
            float t0 = Time.time;
            AIResult res = null;
            string h = AgentOf(color);
            yield return AI.Think(Board, h, Config.depth, rng.Next(1, int.MaxValue), r => res = r);
            if (id != gameId) yield break;
            while (Paused) { yield return null; if (id != gameId) yield break; }
            float wait = MinThink - (Time.time - t0);
            if (wait > 0) yield return new WaitForSeconds(wait);
            if (id != gameId) yield break;
            ThinkingColor = 0;
            Characters.StopThinking(seat);
            if (res == null || res.square < 0 || !Board.IsLegal(res.square))
            {
                Message = "AI error: " + (res?.error ?? "no move");
                Debug.LogError(Message);
                yield break;
            }
            var st = Stats[color];
            st.ms += res.ms; st.aiMoves++; st.nodes += res.nodes;
            if (res.engine == "python") st.usedPython = true; else st.usedCSharp = true;
            LastEval = res.value;
            // reactions to the evaluation swing: a big jump means the opponent probably blundered
            double prev = lastValueBySeat[seat];
            lastValueBySeat[seat] = res.value;
            bool reacted = false;
            if (!double.IsNaN(prev) && Math.Abs(res.value) < 5000 && Math.Abs(prev) < 5000)
            {
                if (res.value - prev > 25) { Characters.React(seat, Reaction.Happy, 0.8f); reacted = true; }
                else if (prev - res.value > 25) { Characters.React(seat, Reaction.Surprised, 0.8f); reacted = true; }
            }
            if (!reacted && res.value > 9000) Characters.Say(seat, "I can see the end of this game...");
            yield return PlayMove(res.square, id);
        }

        public void HumanMove(int sq)
        {
            if (!IsHumanTurn || !Board.IsLegal(sq)) { AudioManager.Instance?.Play(Sfx.Error); return; }
            undo.Add((Board, Moves.Count));
            StartCoroutine(PlayMove(sq, gameId));
        }

        IEnumerator PlayMove(int sq, int id)
        {
            Busy = true;
            int color = Board.ToMove, seat = SeatOf(color), other = 1 - seat;
            Board3D.ShowHints(0, false);
            Characters.Play(seat, Reaction.Reach);
            yield return new WaitForSeconds(0.38f / AnimSpeed);
            if (id != gameId) yield break;
            ulong flips = Board.FlipsFor(sq);
            Board = Board.Play(sq);
            Moves.Add(sq);
            Board3D.ShowLastMove(sq);
            Message = "";
            OnBoardChanged?.Invoke();
            yield return Board3D.AnimateMove(sq, color, flips, AnimSpeed);
            if (id != gameId) yield break;
            int nFlips = Rules.PopCount(flips);
            bool corner = sq == 0 || sq == 7 || sq == 56 || sq == 63;
            if (corner)
            {
                Board3D.FlashCorner(sq);
                AudioManager.Instance?.Play(Sfx.Corner);
                Characters.React(seat, Reaction.Happy);
                Characters.React(other, Reaction.Surprised, 0.7f);
                Message = NameOf(color) + " captures a corner!";
            }
            else if (nFlips >= 6)
            {
                Characters.React(seat, Reaction.Happy, 0.6f);
                Message = NameOf(color) + " flips " + nFlips + " discs!";
            }
            if (Config.mode == GameMode.AIVsAI && GameSettings.CameraMotion && Config.speed < 2) UI.Director.SetPose(CamPose.Gameplay, true);
            if (Config.mode == GameMode.HumanVsAI && IsHuman(Board.ToMove) == false) Characters.Play(SeatOf(Board.ToMove), Reaction.Focus);
            Busy = false;
            RefreshHints();
            OnBoardChanged?.Invoke();
        }

        public void RefreshHints()
        {
            bool show = InMatch && !GameOver && Config.mode == GameMode.HumanVsAI && Config.hints && IsHuman(Board.ToMove);
            Board3D.ShowHints(show ? Board.LegalMovesBits(Board.ToMove) : 0, show);
        }

        public void SetHints(bool on) { Config.hints = on; GameSettings.ShowHints = on; RefreshHints(); }

        public bool CanUndo => InMatch && !GameOver && !Busy && ThinkingColor == 0 && Config.mode == GameMode.HumanVsAI && undo.Count > 0;

        public void Undo()
        {
            if (!CanUndo) return;
            var u = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            Board = u.board;
            Moves.RemoveRange(u.moves, Moves.Count - u.moves);
            Undos++;
            Board3D.ClearOverlays();
            Board3D.ShowBoard(Board);
            if (Moves.Count > 0 && Moves[Moves.Count - 1] >= 0) Board3D.ShowLastMove(Moves[Moves.Count - 1]);
            Message = "Move taken back.";
            Characters.Play(1, Reaction.Idle);
            RefreshHints();
            OnBoardChanged?.Invoke();
        }

        public void TogglePause()
        {
            if (!InMatch || GameOver) return;
            Paused = !Paused;
            Message = Paused ? "Paused" : "";
            if (Config.mode == GameMode.HumanVsAI) UI.Show(Paused ? UIScreenId.Pause : UIScreenId.Playing);
        }

        public void Restart()
        {
            if (Config.mode == GameMode.Replay) return;
            Paused = false;
            StartMatch(Config);
        }

        public void QuitToMenu()
        {
            gameId++;
            StopAllCoroutines();
            InMatch = false; Paused = false; Busy = false; ThinkingColor = 0;
            Characters.Clear();
            Board = Board.Initial;
            Board3D.ClearOverlays();
            Board3D.ShowBoard(Board);
            Config.mode = Config.mode == GameMode.Replay ? GameMode.HumanVsAI : Config.mode;
            ReplayRecord = null;
            UI.Show(UIScreenId.MainMenu);
        }

        // ------------------------------------------------------------------ game over
        void FinishGame()
        {
            GameOver = true;
            InMatch = true;
            int b = Board.BlackCount, w = Board.WhiteCount;
            int win = Board.Winner;
            var info = new GameOverInfo { winnerColor = win, blackDiscs = b, whiteDiscs = w };
            int moves = 0; foreach (int m in Moves) if (m >= 0) moves++;
            if (Config.mode == GameMode.HumanVsAI)
            {
                int hc = IsHuman(Rules.Black) ? Rules.Black : Rules.White, ac = Rules.Opponent(hc);
                info.title = win == hc ? "Victory!" : win == ac ? "Defeat" : "Draw";
                info.detail = $"{Config.playerName} {(hc == Rules.Black ? b : w)}  –  {(ac == Rules.Black ? b : w)} {ProfileOf(ac).DisplayName}";
                string result = win == hc ? "Human win" : win == ac ? "AI win" : "Draw";
                var names = new List<string>();
                foreach (int m in Moves) names.Add(m < 0 ? "pass" : Rules.SquareName(m));
                try
                {
                    info.csvPath = MatchHistory.AppendHumanCsv(Config.playerName, AgentOf(ac), Config.depth, Rules.ColorName(hc),
                        hc == Rules.Black ? b : w, hc == Rules.Black ? w : b, result, Moves.Count, Undos, Stats[ac].AvgMs, string.Join(" ", names));
                }
                catch (Exception e) { Debug.LogWarning("CSV write failed: " + e.Message); }
            }
            else
            {
                info.title = win == 0 ? "Draw" : NameOf(win) + " wins";
                info.detail = $"Black {b}  –  {w} White";
            }
            info.winnerSeat = win == 0 ? -1 : SeatOf(win);
            if (info.winnerSeat >= 0) SeriesWins[info.winnerSeat]++; else SeriesWins[2]++;
            var rec = new MatchRecord
            {
                timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                mode = Config.mode == GameMode.HumanVsAI ? "Human vs AI" : "AI vs AI",
                blackName = NameOf(Rules.Black), whiteName = NameOf(Rules.White),
                blackAgent = IsHuman(Rules.Black) ? "Human" : AgentOf(Rules.Black),
                whiteAgent = IsHuman(Rules.White) ? "Human" : AgentOf(Rules.White),
                depth = Config.depth, moves = new List<int>(Moves), blackDiscs = b, whiteDiscs = w,
                result = info.title, seconds = GameTime, undos = Undos,
                engine = MergeEngine(Stats[1].Engine, Stats[2].Engine),
                blackAvgMs = Stats[1].AvgMs, whiteAvgMs = Stats[2].AvgMs, blackNodes = Stats[1].nodes, whiteNodes = Stats[2].nodes,
            };
            MatchHistory.Add(rec);
            info.record = rec;
            LastResult = info;
            // reactions
            for (int seat = 0; seat < 2; seat++)
            {
                if (info.winnerSeat < 0) Characters.React(seat, Reaction.Happy);
                else Characters.React(seat, seat == info.winnerSeat ? Reaction.Victory : Reaction.Defeat);
            }
            bool humanWon = Config.mode == GameMode.HumanVsAI && win != 0 && IsHuman(win);
            bool humanLost = Config.mode == GameMode.HumanVsAI && win != 0 && !IsHuman(win);
            AudioManager.Instance?.Play(win == 0 ? Sfx.Draw : humanLost ? Sfx.Lose : Sfx.Win);
            Board3D.ShowHints(0, false);
            StartCoroutine(Board3D.Celebrate(win));
            OnBoardChanged?.Invoke();
            StartCoroutine(ShowResultsSoon(gameId));
        }

        static string MergeEngine(string a, string b)
        {
            if (a == "-") return b; if (b == "-") return a;
            return a == b ? a : "mixed";
        }

        IEnumerator ShowResultsSoon(int id)
        {
            UI.Director.SetPose(CamPose.Results, true);
            yield return new WaitForSeconds(1.8f);
            if (id != gameId) yield break;
            OnGameOver?.Invoke();
            UI.Show(UIScreenId.Results);
        }

        // ------------------------------------------------------------------ replay
        public void StartReplay(MatchRecord r)
        {
            gameId++;
            StopAllCoroutines();
            Config = new MatchConfig { mode = GameMode.Replay, depth = r.depth };
            ReplayRecord = r;
            ReplayPos = 0; ReplayAuto = false;
            InMatch = false; GameOver = false; Busy = false; ThinkingColor = 0; Paused = false;
            Characters.Clear();
            var pa = r.blackAgent == "Human" ? Roster.Human(GameSettings.AvatarGender) : Roster.ForHeuristic(r.blackAgent);
            var pb = r.whiteAgent == "Human" ? Roster.Human(GameSettings.AvatarGender) : Roster.ForHeuristic(r.whiteAgent);
            Config.profileA = pa; Config.profileB = pb; Config.agentA = r.blackAgent; Config.agentB = r.whiteAgent;
            seatOfBlack = 0;
            Characters.Setup(pa, r.blackAgent == "Human", pb, r.whiteAgent == "Human", false);
            Board = Board.Initial;
            Board3D.ClearOverlays();
            Board3D.ShowBoard(Board);
            UI.Director.SetPose(CamPose.Gameplay, false);
            UI.Show(UIScreenId.Replay);
            OnBoardChanged?.Invoke();
        }

        /// <summary>Step the replay forward (+1, animated) or back (-1, instant). Returns false at the end.</summary>
        public bool ReplayStep(int dir)
        {
            if (ReplayRecord == null || Busy) return false;
            if (dir > 0)
            {
                if (ReplayPos >= ReplayRecord.moves.Count) return false;
                int m = ReplayRecord.moves[ReplayPos++];
                if (m < 0 || !Board.IsLegal(m)) { Board = Board.PassTurn(); OnBoardChanged?.Invoke(); return true; }
                StartCoroutine(PlayMove(m, gameId));
                return true;
            }
            ReplayJump(Mathf.Max(0, ReplayPos - 1));
            return true;
        }

        public void ReplayJump(int pos)
        {
            if (ReplayRecord == null) return;
            gameId++;
            StopAllCoroutines();
            Busy = false;
            var b = Board.Initial;
            pos = Mathf.Clamp(pos, 0, ReplayRecord.moves.Count);
            int last = -1;
            for (int i = 0; i < pos; i++)
            {
                int m = ReplayRecord.moves[i];
                if (m < 0 || !b.IsLegal(m)) b = b.PassTurn(); else { b = b.Play(m); last = m; }
            }
            Board = b; ReplayPos = pos;
            Board3D.ClearOverlays();
            Board3D.ShowBoard(b);
            if (last >= 0) Board3D.ShowLastMove(last);
            OnBoardChanged?.Invoke();
        }

        // ------------------------------------------------------------------ automatic screenshots (build check)
        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, name + ".png"));
            Debug.Log("ARENA_SHOT " + name);
            yield return new WaitForSeconds(0.4f);
        }

        IEnumerator AutoShots()
        {
            Directory.CreateDirectory(shotDir);
            yield return new WaitForSeconds(3f);
            yield return Shot("01_main_menu");
            UI.Show(UIScreenId.HumanSelect); yield return new WaitForSeconds(1.5f);
            yield return Shot("02_human_select");
            UI.Show(UIScreenId.AISelect); yield return new WaitForSeconds(1.5f);
            yield return Shot("03_ai_select");
            UI.Show(UIScreenId.AIvAIConfig); yield return new WaitForSeconds(1.2f);
            yield return Shot("04_aivai_config");
            UI.Show(UIScreenId.Stats); yield return new WaitForSeconds(1.2f);
            yield return Shot("05_statistics");
            UI.Show(UIScreenId.Settings); yield return new WaitForSeconds(0.8f);
            yield return Shot("06_settings");
            UI.Show(UIScreenId.HowTo); yield return new WaitForSeconds(0.8f);
            yield return Shot("07_how_to_play");

            // Human vs AI: two human moves through the same code path as a mouse click
            var cfg = new MatchConfig
            {
                mode = GameMode.HumanVsAI, agentA = "Human", agentB = "H4", profileA = Roster.Human(Gender.Female),
                profileB = Roster.ForHeuristic("H4"), aIsBlack = true, depth = 4, playerName = "Tester", hints = true,
            };
            StartMatch(cfg);
            float t0;
            int clicksOk = 0, clicksBad = 0;
            for (int turn = 0; turn < 3; turn++)
            {
                t0 = Time.time;
                while (!IsHumanTurn && Time.time - t0 < 30f) yield return null;
                yield return new WaitForSeconds(0.5f);
                var legal = Board.LegalMoves();
                foreach (int sq in legal)
                {
                    var sp = Cam.WorldToScreenPoint(Board3D.CellWorld(sq));
                    if (Board3D.SquareAt(Cam, sp) == sq) clicksOk++; else clicksBad++;
                }
                if (turn == 2)
                {
                    Human.ForcedHover = legal[0];
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot("08_human_vs_ai_turn");
                    Human.ForcedHover = -1;
                }
                HumanMove(legal[legal.Count / 2]);
                yield return new WaitForSeconds(0.2f);
                if (turn == 0) { while (ThinkingColor == 0 && Time.time - t0 < 30f) yield return null; yield return Shot("09_ai_thinking"); }
            }
            t0 = Time.time;
            while ((Busy || ThinkingColor != 0) && Time.time - t0 < 30f) yield return null;
            Debug.Log($"ARENA_SHOT human clicks_ok={clicksOk} clicks_bad={clicksBad} moves={Moves.Count} engine_white={Stats[Rules.White].Engine} backend={APIClient.Instance.StatusLabel}");
            UI.Show(UIScreenId.Pause); Paused = true; yield return new WaitForSeconds(0.6f);
            yield return Shot("10_pause");
            Paused = false; UI.Show(UIScreenId.Playing);

            // AI vs AI spectator, fast
            var ai = new MatchConfig
            {
                mode = GameMode.AIVsAI, agentA = "H4", agentB = "H2", profileA = Roster.ForHeuristic("H4"), profileB = Roster.ForHeuristic("H2"),
                aIsBlack = true, depth = 3, seriesGames = 1, speed = 2,
            };
            StartMatch(ai);
            t0 = Time.time;
            while (Moves.Count < 24 && Time.time - t0 < 120f) yield return null;
            Config.speed = 1;
            while (ThinkingColor == 0 && Time.time - t0 < 130f) yield return null;
            yield return Shot("11_ai_vs_ai_midgame");
            Config.speed = 2;
            while (!GameOver && Time.time - t0 < 300f) yield return null;
            yield return new WaitForSeconds(3.2f);
            yield return Shot("12_results");
            Debug.Log($"ARENA_SHOT aivai over={GameOver} moves={Moves.Count} black={Board.BlackCount} white={Board.WhiteCount} title={LastResult?.title} engine={LastResult?.record.engine}");
            UI.Show(UIScreenId.History); yield return new WaitForSeconds(1f);
            yield return Shot("13_history");
            if (LastResult != null) { StartReplay(LastResult.record); ReplayJump(30); yield return new WaitForSeconds(1f); yield return Shot("14_replay"); }
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }
}
