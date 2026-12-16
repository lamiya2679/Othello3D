// OthelloGame.cs - playable Othello on top of the 3D environment.
// Human vs AI and AI vs AI (watch), legal-move hints, hover preview, flip animation,
// pass handling, undo, score/turn display, game-over panel and a CSV log of finished
// Human vs AI games (same columns as the Python gui.py).
// The AI search runs on a background thread so the 3D view never freezes.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using OthelloCore;
using UnityEngine;

[DisallowMultipleComponent]
public class OthelloGame : MonoBehaviour
{
    enum UiState { Menu, Game }

    struct UndoEntry
    {
        public Board board;
        public int lastMove;
        public int historyLength;
    }

    // ---------------------------------------------------------------- settings (menu)
    [Header("Defaults (can be changed in the in-game menu)")]
    public bool humanVsAi = true;
    public string aiHeuristic = "H4";      // AI in Human vs AI, Black AI in AI vs AI
    public string aiHeuristic2 = "H1";     // White AI in AI vs AI
    public bool humanPlaysBlack = true;
    [Range(1, 6)] public int depth = 4;
    public int speed = 1;
    public string playerName = "Player";
    public bool showHints = true;

    static readonly string[] SpeedNames = { "Slow", "Normal", "Fast" };
    static readonly float[] SpeedPause = { 0.9f, 0.35f, 0.06f };   // AI vs AI pause per move
    const float FlipTime = 0.32f;
    const float DropTime = 0.18f;
    const float DiscHalfThickness = 0.04f;
    const float DiscDiameterRatio = 0.82f;

    // ---------------------------------------------------------------- game state
    UiState state = UiState.Menu;
    Board board = Board.Initial;
    readonly List<string> history = new List<string>();
    readonly List<UndoEntry> undoStack = new List<UndoEntry>();
    Dictionary<int, MinimaxAgent> agents = new Dictionary<int, MinimaxAgent>();
    int undos;
    int lastMove = -1;
    string message = "";
    bool saved;
    string resultTitle = "";
    string resultDetail = "";
    int job;
    int aiJob;
    Task<int> aiTask;
    float nextAiAt;
    float animUntil;
    int animGen;

    // ---------------------------------------------------------------- visuals
    OthelloEnvironmentBuilder builder;
    Camera cam;
    Transform runtimeRoot;
    readonly GameObject[] discs = new GameObject[64];
    readonly GameObject[] hintMarkers = new GameObject[64];
    GameObject ghostDisc;
    GameObject lastMoveMarker;
    Material blackMat, whiteMat, hintMat, lastMoveMat;
    int boardMask;
    int hoverSquare = -1;
    int forcedHover = -1;      // only used by the automatic screenshot run

    // ---------------------------------------------------------------- GUI
    bool stylesReady;
    GUIStyle panelStyle, titleStyle, subtitleStyle, labelStyle, smallStyle, headerStyle;
    GUIStyle buttonStyle, selectedStyle, disabledStyle, bigButtonStyle, fieldStyle, resultStyle;
    GUIStyle depthStyle, scoreStyle, detailStyle;
    Texture2D blackSwatch, whiteSwatch;
    float uiScale = 1f;
    Rect hudRect, menuRect, overRect;

    string shotDir;   // set by -othelloShots <dir> (automatic screenshots, then quit)

    // ================================================================ setup
    void Start()
    {
        builder = GetComponent<OthelloEnvironmentBuilder>();
        if (builder == null) builder = FindAnyObjectByType<OthelloEnvironmentBuilder>();
        if (builder == null)
        {
            Debug.LogError("OthelloGame: no OthelloEnvironmentBuilder in the scene.");
            enabled = false;
            return;
        }
        Transform generated = builder.transform.Find("OthelloGeneratedEnvironment");
        if (generated == null)
        {
            builder.BuildEnvironment();
            generated = builder.transform.Find("OthelloGeneratedEnvironment");
        }
        cam = Camera.main;

        // Re-use the disc materials of the four decorative start discs, then remove them.
        blackMat = FindMaterial(generated, "Half_Black");
        whiteMat = FindMaterial(generated, "Half_White");
        if (blackMat == null) blackMat = MakeColorMaterial(null, new Color(0.025f, 0.03f, 0.04f));
        if (whiteMat == null) whiteMat = MakeColorMaterial(null, new Color(0.92f, 0.89f, 0.78f));
        hintMat = MakeColorMaterial(blackMat, new Color(0.95f, 0.76f, 0.28f));
        lastMoveMat = MakeColorMaterial(blackMat, new Color(0.85f, 0.16f, 0.10f));
        for (int i = generated.childCount - 1; i >= 0; i--)
        {
            Transform child = generated.GetChild(i);
            if (child.name.StartsWith("Disc_"))
                Destroy(child.gameObject);
        }

        runtimeRoot = new GameObject("Othello_Runtime").transform;
        runtimeRoot.SetParent(builder.transform, false);

        int boardLayer = LayerMask.NameToLayer(builder.boardLayerName);
        boardMask = boardLayer >= 0 ? 1 << boardLayer : Physics.DefaultRaycastLayers;

        CreateMarkers();
        board = Board.Initial;
        SyncDiscs();

        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-othelloShots")
                shotDir = args[i + 1];
        if (!string.IsNullOrEmpty(shotDir))
            StartCoroutine(AutoScreenshots());
    }

    static Material FindMaterial(Transform root, string childName)
    {
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            if (r.name == childName && r.sharedMaterial != null)
                return r.sharedMaterial;
        return null;
    }

    static Material MakeColorMaterial(Material template, Color color)
    {
        Material m = template != null ? new Material(template) : new Material(Shader.Find("Standard"));
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.3f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.6f);
        return m;
    }

    Vector3 CellPos(int sq, float y) => builder.CellToWorld(sq / 8, sq % 8, y);
    float DiscCentreY => OthelloEnvironmentBuilder.TileTopY + DiscHalfThickness;

    static GameObject MakeCylinder(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        Collider c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    GameObject BuildDisc(string name, float sizeFactor)
    {
        GameObject disc = new GameObject(name);
        disc.transform.SetParent(runtimeRoot, false);
        float d = builder.cellSize * DiscDiameterRatio * sizeFactor;
        Vector3 halfScale = new Vector3(d, DiscHalfThickness * 0.5f, d);
        MakeCylinder("Half_Black", disc.transform, new Vector3(0f, DiscHalfThickness * 0.5f, 0f), halfScale, blackMat);
        MakeCylinder("Half_White", disc.transform, new Vector3(0f, -DiscHalfThickness * 0.5f, 0f), halfScale, whiteMat);
        return disc;
    }

    static Quaternion FaceUp(int color) => color == Rules.Black ? Quaternion.identity : Quaternion.Euler(180f, 0f, 0f);

    void CreateMarkers()
    {
        float s = builder.cellSize;
        for (int sq = 0; sq < 64; sq++)
        {
            GameObject m = MakeCylinder("Hint_" + Rules.SquareName(sq), runtimeRoot,
                CellPos(sq, OthelloEnvironmentBuilder.TileTopY + 0.004f),
                new Vector3(0.2f * s, 0.004f, 0.2f * s), hintMat);
            m.SetActive(false);
            hintMarkers[sq] = m;
        }
        ghostDisc = BuildDisc("Hover_Preview", 0.9f);
        ghostDisc.SetActive(false);
        lastMoveMarker = MakeCylinder("Last_Move_Marker", runtimeRoot, Vector3.zero,
            new Vector3(0.14f * s, 0.003f, 0.14f * s), lastMoveMat);
        lastMoveMarker.SetActive(false);
    }

    /// <summary>Make the disc objects match `board` exactly (no animation).</summary>
    void SyncDiscs()
    {
        for (int sq = 0; sq < 64; sq++)
        {
            int cell = board.Cell(sq);
            if (cell == Rules.Empty)
            {
                if (discs[sq] != null) { Destroy(discs[sq]); discs[sq] = null; }
                continue;
            }
            if (discs[sq] == null)
                discs[sq] = BuildDisc("Disc_" + Rules.SquareName(sq), 1f);
            discs[sq].transform.localPosition = CellPos(sq, DiscCentreY);
            discs[sq].transform.localRotation = FaceUp(cell);
        }
    }

    // ================================================================ game flow
    void StartGame()
    {
        board = Board.Initial;
        history.Clear();
        undoStack.Clear();
        undos = 0;
        lastMove = -1;
        message = "";
        saved = false;
        resultTitle = resultDetail = "";
        job++;
        aiTask = null;
        animGen++;
        animUntil = 0f;
        nextAiAt = Time.time + 0.4f;
        agents = new Dictionary<int, MinimaxAgent>();
        if (humanVsAi)
            agents[humanPlaysBlack ? Rules.White : Rules.Black] = new MinimaxAgent(aiHeuristic, depth);
        else
        {
            agents[Rules.Black] = new MinimaxAgent(aiHeuristic, depth);
            agents[Rules.White] = new MinimaxAgent(aiHeuristic2, depth);
        }
        SyncDiscs();
        state = UiState.Game;
    }

    int HumanColor => humanPlaysBlack ? Rules.Black : Rules.White;
    bool IsHumanTurn => !agents.ContainsKey(board.ToMove);
    bool Thinking => aiTask != null;
    bool Animating => Time.time < animUntil;
    bool Busy => Thinking || Animating;

    void ApplyMove(int sq)
    {
        undoStack.Add(new UndoEntry { board = board, lastMove = lastMove, historyLength = history.Count });
        int mover = board.ToMove;
        if (sq < 0)
        {
            history.Add("pass");
            message = Rules.ColorName(mover) + " has no legal move and passes.";
            board = board.PassTurn();
        }
        else
        {
            ulong flipped = board.FlipsFor(sq);
            board = board.Play(sq);
            history.Add(Rules.SquareName(sq));
            lastMove = sq;
            message = "";
            AnimateMove(sq, mover, flipped);
        }
        float pause = humanVsAi ? 0.15f : SpeedPause[Mathf.Clamp(speed, 0, 2)];
        nextAiAt = Time.time + FlipTime + pause;
        if (board.IsGameOver)
            FinishGame();
    }

    void AnimateMove(int sq, int mover, ulong flipped)
    {
        int gen = ++animGen;
        if (discs[sq] != null) Destroy(discs[sq]);
        GameObject placed = BuildDisc("Disc_" + Rules.SquareName(sq), 1f);
        placed.transform.localRotation = FaceUp(mover);
        discs[sq] = placed;
        StartCoroutine(DropDisc(placed, sq, gen));

        float maxDelay = 0f;
        foreach (int f in Rules.BitList(flipped))
        {
            int dist = Mathf.Max(Mathf.Abs(f / 8 - sq / 8), Mathf.Abs(f % 8 - sq % 8));
            float delay = DropTime * 0.6f + Mathf.Min(0.05f * (dist - 1), 0.2f);
            maxDelay = Mathf.Max(maxDelay, delay);
            if (discs[f] == null) discs[f] = BuildDisc("Disc_" + Rules.SquareName(f), 1f);
            StartCoroutine(FlipDisc(discs[f], f, mover, delay, gen));
        }
        animUntil = Time.time + Mathf.Max(DropTime, maxDelay + FlipTime) + 0.02f;
    }

    IEnumerator DropDisc(GameObject disc, int sq, int gen)
    {
        Vector3 end = CellPos(sq, DiscCentreY);
        Vector3 start = end + Vector3.up * 0.6f * builder.cellSize;
        float t = 0f;
        while (t < 1f)
        {
            if (gen != animGen || disc == null) yield break;
            t += Time.deltaTime / DropTime;
            float e = 1f - (1f - Mathf.Clamp01(t)) * (1f - Mathf.Clamp01(t));
            disc.transform.localPosition = Vector3.Lerp(start, end, e);
            yield return null;
        }
        if (disc != null) disc.transform.localPosition = end;
    }

    IEnumerator FlipDisc(GameObject disc, int sq, int toColor, float delay, int gen)
    {
        float wait = 0f;
        while (wait < delay)
        {
            if (gen != animGen || disc == null) yield break;
            wait += Time.deltaTime;
            yield return null;
        }
        Vector3 rest = CellPos(sq, DiscCentreY);
        float startAngle = toColor == Rules.White ? 0f : 180f;
        float t = 0f;
        while (t < 1f)
        {
            if (gen != animGen || disc == null) yield break;
            t += Time.deltaTime / FlipTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            disc.transform.localRotation = Quaternion.Euler(startAngle + 180f * k, 0f, 0f);
            disc.transform.localPosition = rest + Vector3.up * Mathf.Sin(Mathf.PI * k) * 0.35f * builder.cellSize;
            yield return null;
        }
        if (disc != null)
        {
            disc.transform.localRotation = FaceUp(toColor);
            disc.transform.localPosition = rest;
        }
    }

    /// <summary>Take back moves until it is the human's turn again (Human vs AI only).</summary>
    void Undo()
    {
        // no undo after the game ended: the saved result must stay honest
        if (!humanVsAi || Thinking || undoStack.Count == 0 || board.IsGameOver)
            return;
        while (undoStack.Count > 0)
        {
            UndoEntry e = undoStack[undoStack.Count - 1];
            undoStack.RemoveAt(undoStack.Count - 1);
            board = e.board;
            lastMove = e.lastMove;
            history.RemoveRange(e.historyLength, history.Count - e.historyLength);
            if (IsHumanTurn && board.HasMoves(board.ToMove))
                break;
        }
        job++;
        animGen++;
        animUntil = 0f;
        SyncDiscs();
        undos++;
        message = "Move taken back.";
    }

    void GoToMenu()
    {
        job++;
        aiTask = null;
        state = UiState.Menu;
    }

    void Update()
    {
        UpdateBoardMarkers();
        if (state != UiState.Game || board.IsGameOver || Animating)
            return;

        if (!board.HasMoves(board.ToMove))                   // forced pass
        {
            if (!Thinking && Time.time >= nextAiAt)
                ApplyMove(-1);
            return;
        }
        if (IsHumanTurn)
            return;

        if (!Thinking && Time.time >= nextAiAt)
        {
            Board snapshot = board;
            MinimaxAgent agent = agents[board.ToMove];
            aiJob = job;
            aiTask = Task.Run(() => agent.ChooseMove(snapshot));
        }
        else if (Thinking && aiTask.IsCompleted)
        {
            Task<int> done = aiTask;
            aiTask = null;
            if (done.IsFaulted)
            {
                Debug.LogException(done.Exception);
                message = "AI error - see the Console.";
                return;
            }
            if (aiJob == job)
                ApplyMove(done.Result);
        }
    }

    void UpdateBoardMarkers()
    {
        bool inGame = state == UiState.Game;
        bool showMoves = inGame && showHints && !board.IsGameOver && IsHumanTurn && !Busy;
        ulong legal = showMoves ? board.LegalMovesBits(board.ToMove) : 0UL;
        for (int sq = 0; sq < 64; sq++)
        {
            bool on = (legal >> sq & 1UL) != 0 && sq != hoverSquare;
            if (hintMarkers[sq].activeSelf != on) hintMarkers[sq].SetActive(on);
        }

        bool ghost = inGame && !board.IsGameOver && IsHumanTurn && !Busy && hoverSquare >= 0 && board.IsLegal(hoverSquare);
        ghostDisc.SetActive(ghost);
        if (ghost)
        {
            ghostDisc.transform.localPosition = CellPos(hoverSquare, DiscCentreY + 0.12f + 0.03f * Mathf.Sin(Time.time * 6f));
            ghostDisc.transform.localRotation = FaceUp(board.ToMove);
        }

        bool marker = inGame && lastMove >= 0 && !Animating && discs[lastMove] != null;
        lastMoveMarker.SetActive(marker);
        if (marker)
            lastMoveMarker.transform.localPosition = CellPos(lastMove, OthelloEnvironmentBuilder.TileTopY + 2f * DiscHalfThickness + 0.004f);
    }

    void FinishGame()
    {
        int b = board.BlackCount, w = board.WhiteCount;
        int win = board.Winner;
        if (!humanVsAi)
        {
            string bn = "Black (" + aiHeuristic + ")", wn = "White (" + aiHeuristic2 + ")";
            resultTitle = win == Rules.Black ? bn + " wins" : win == Rules.White ? wn + " wins" : "Draw";
            resultDetail = "Black " + b + "  -  White " + w;
            return;
        }
        int hum = HumanColor;
        int aiColor = Rules.Opponent(hum);
        int hd = hum == Rules.Black ? b : w;
        int ad = hum == Rules.Black ? w : b;
        string result = win == hum ? "Human win" : win == aiColor ? "AI win" : "Draw";
        resultTitle = result == "Human win" ? "You win!" : result == "AI win" ? "AI wins" : "Draw";
        resultDetail = "You " + hd + "  -  AI " + ad;
        if (!saved)
        {
            SaveHumanResult(hd, ad, result);
            saved = true;
        }
    }

    public static string ResultsFolder()
    {
        string root = Application.isEditor
            ? Path.GetDirectoryName(Application.dataPath)
            : Application.persistentDataPath;
        return Path.Combine(root, "Results");
    }

    static string Csv(string field)
    {
        if (field.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0) return field;
        return "\"" + field.Replace("\"", "\"\"") + "\"";
    }

    void SaveHumanResult(int humanDiscs, int aiDiscs, string result)
    {
        try
        {
            string folder = ResultsFolder();
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "human_vs_ai.csv");
            bool isNew = !File.Exists(path);
            MinimaxAgent agent = agents[Rules.Opponent(HumanColor)];
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            if (isNew)
                sb.Append("timestamp,player,ai_heuristic,depth,human_color,human_discs,ai_discs,result,total_moves,undos,ai_avg_move_ms,moves\r\n");
            string[] row =
            {
                System.DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", ci),
                playerName,
                aiHeuristic,
                depth.ToString(ci),
                humanPlaysBlack ? "Black" : "White",
                humanDiscs.ToString(ci),
                aiDiscs.ToString(ci),
                result,
                history.Count.ToString(ci),
                undos.ToString(ci),
                System.Math.Round(agent.AvgTime * 1000.0, 1).ToString("0.0", ci),
                string.Join(" ", history),
            };
            for (int i = 0; i < row.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(Csv(row[i]));
            }
            sb.Append("\r\n");
            File.AppendAllText(path, sb.ToString());
            message = "Result saved to " + path;
        }
        catch (System.Exception ex)
        {
            Debug.LogException(ex);
            message = "Could not save the result: " + ex.Message;
        }
    }

    void TakeScreenshot()
    {
        string folder = Path.Combine(ResultsFolder(), "Screenshots");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "othello_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
        ScreenCapture.CaptureScreenshot(path);
        message = "Screenshot saved to " + path;
    }

    // ================================================================ input (via IMGUI events)
    int SquareUnderPointer(Vector2 guiPos)
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return -1;
        Ray ray = cam.ScreenPointToRay(new Vector3(guiPos.x, Screen.height - guiPos.y, 0f));
        if (!Physics.Raycast(ray, out RaycastHit hit, 300f, boardMask))
            return -1;
        string n = hit.collider.name;          // "Tile_d4"
        if (!n.StartsWith("Tile_") || n.Length < 7) return -1;
        int col = n[5] - 'a';
        if (!int.TryParse(n.Substring(6), out int row)) return -1;
        row -= 1;
        if (col < 0 || col > 7 || row < 0 || row > 7) return -1;
        return row * 8 + col;
    }

    bool PointerOverPanel(Vector2 guiPos)
    {
        Vector2 v = guiPos / uiScale;
        if (state == UiState.Menu) return true;
        if (hudRect.Contains(v)) return true;
        return board.IsGameOver && overRect.Contains(v);
    }

    void HandleInput()
    {
        Event e = Event.current;
        if (forcedHover >= 0)
            hoverSquare = forcedHover;
        else if (e.type == EventType.Repaint || e.type == EventType.MouseMove || e.type == EventType.MouseDrag)
            hoverSquare = (state == UiState.Game && !PointerOverPanel(e.mousePosition)) ? SquareUnderPointer(e.mousePosition) : -1;

        if (state != UiState.Game) return;

        if (e.type == EventType.MouseDown && e.button == 0 && !PointerOverPanel(e.mousePosition))
        {
            int sq = SquareUnderPointer(e.mousePosition);
            if (sq >= 0 && !board.IsGameOver && IsHumanTurn && !Busy)
            {
                if (board.IsLegal(sq)) ApplyMove(sq);
                else message = "That square is not a legal move.";
                e.Use();
            }
        }
        else if (e.type == EventType.KeyDown && GUIUtility.keyboardControl == 0)
        {
            switch (e.keyCode)
            {
                case KeyCode.U: Undo(); e.Use(); break;
                case KeyCode.H: showHints = !showHints; e.Use(); break;
                case KeyCode.R: if (!Thinking) StartGame(); e.Use(); break;
                case KeyCode.S: TakeScreenshot(); e.Use(); break;
                case KeyCode.Escape: GoToMenu(); e.Use(); break;
            }
        }
    }

    // ================================================================ GUI drawing
    static Texture2D Tex(Color c)
    {
        var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    void InitStyles()
    {
        if (stylesReady) return;
        stylesReady = true;
        Color ink = new Color(0.93f, 0.91f, 0.84f);
        Color gold = new Color(0.86f, 0.66f, 0.28f);

        panelStyle = new GUIStyle { padding = new RectOffset(22, 22, 18, 18) };
        panelStyle.normal.background = Tex(new Color(0.03f, 0.07f, 0.06f, 0.9f));

        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold };
        titleStyle.normal.textColor = gold;
        subtitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 15 };
        subtitleStyle.normal.textColor = new Color(0.62f, 0.72f, 0.68f);
        headerStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold };
        headerStyle.normal.textColor = gold;
        labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
        labelStyle.normal.textColor = ink;
        smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
        smallStyle.normal.textColor = new Color(0.72f, 0.78f, 0.75f);
        resultStyle = new GUIStyle(titleStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 44 };
        depthStyle = new GUIStyle(labelStyle) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter };
        scoreStyle = new GUIStyle(labelStyle) { fontSize = 22, fontStyle = FontStyle.Bold };
        detailStyle = new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };

        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold };
        buttonStyle.normal.background = Tex(new Color(0.10f, 0.24f, 0.19f));
        buttonStyle.hover.background = Tex(new Color(0.16f, 0.36f, 0.28f));
        buttonStyle.active.background = Tex(new Color(0.22f, 0.45f, 0.35f));
        buttonStyle.normal.textColor = buttonStyle.hover.textColor = buttonStyle.active.textColor = ink;
        selectedStyle = new GUIStyle(buttonStyle);
        selectedStyle.normal.background = selectedStyle.hover.background = selectedStyle.active.background = Tex(gold);
        selectedStyle.normal.textColor = selectedStyle.hover.textColor = selectedStyle.active.textColor = new Color(0.08f, 0.06f, 0.03f);
        disabledStyle = new GUIStyle(buttonStyle);
        disabledStyle.normal.background = disabledStyle.hover.background = disabledStyle.active.background = Tex(new Color(0.12f, 0.15f, 0.14f));
        disabledStyle.normal.textColor = disabledStyle.hover.textColor = disabledStyle.active.textColor = new Color(0.4f, 0.45f, 0.43f);
        bigButtonStyle = new GUIStyle(selectedStyle) { fontSize = 22 };

        fieldStyle = new GUIStyle(GUI.skin.textField) { fontSize = 18, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(10, 10, 4, 4) };
        fieldStyle.normal.background = fieldStyle.focused.background = fieldStyle.hover.background = Tex(new Color(0.12f, 0.17f, 0.16f));
        fieldStyle.normal.textColor = fieldStyle.focused.textColor = fieldStyle.hover.textColor = ink;

        blackSwatch = Tex(new Color(0.05f, 0.05f, 0.06f));
        whiteSwatch = Tex(new Color(0.94f, 0.91f, 0.80f));
    }

    bool Choice(Rect r, string text, bool selected) => GUI.Button(r, text, selected ? selectedStyle : buttonStyle);

    void OnGUI()
    {
        if (builder == null) return;
        HandleInput();
        InitStyles();
        uiScale = Mathf.Max(0.5f, Screen.height / 900f);
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));
        float vw = Screen.width / uiScale;

        if (state == UiState.Menu) DrawMenu(vw);
        else
        {
            DrawHud();
            if (board.IsGameOver) DrawGameOver(vw);
        }
    }

    void DrawMenu(float vw)
    {
        float w = 640f, h = 700f;
        menuRect = new Rect((vw - w) * 0.5f, (900f - h) * 0.5f, w, h);
        GUI.Box(menuRect, GUIContent.none, panelStyle);
        float x = menuRect.x + 32f, y = menuRect.y + 24f, cw = w - 64f;

        GUI.Label(new Rect(x, y, cw, 50f), "Othello 3D", titleStyle); y += 52f;
        GUI.Label(new Rect(x, y, cw, 24f), "Minimax + Alpha-Beta pruning  |  4 heuristics  |  CSE 4383", subtitleStyle); y += 42f;

        GUI.Label(new Rect(x, y, cw, 24f), "Game mode", headerStyle); y += 28f;
        float half = (cw - 12f) * 0.5f;
        if (Choice(new Rect(x, y, half, 44f), "Human vs AI", humanVsAi)) humanVsAi = true;
        if (Choice(new Rect(x + half + 12f, y, half, 44f), "AI vs AI (watch)", !humanVsAi)) humanVsAi = false;
        y += 62f;

        float qw = (cw - 3 * 10f) / 4f;
        GUI.Label(new Rect(x, y, cw, 24f), humanVsAi ? "AI heuristic" : "Black AI heuristic", headerStyle); y += 28f;
        for (int i = 0; i < 4; i++)
            if (Choice(new Rect(x + i * (qw + 10f), y, qw, 40f), Heuristics.Ids[i], aiHeuristic == Heuristics.Ids[i]))
                aiHeuristic = Heuristics.Ids[i];
        y += 44f;
        GUI.Label(new Rect(x, y, cw, 22f), Heuristics.Describe(aiHeuristic), smallStyle); y += 34f;

        if (humanVsAi)
        {
            GUI.Label(new Rect(x, y, cw, 24f), "Your colour", headerStyle); y += 28f;
            if (Choice(new Rect(x, y, half, 40f), "Black (moves first)", humanPlaysBlack)) humanPlaysBlack = true;
            if (Choice(new Rect(x + half + 12f, y, half, 40f), "White", !humanPlaysBlack)) humanPlaysBlack = false;
            y += 66f;
        }
        else
        {
            GUI.Label(new Rect(x, y, cw, 24f), "White AI heuristic", headerStyle); y += 28f;
            for (int i = 0; i < 4; i++)
                if (Choice(new Rect(x + i * (qw + 10f), y, qw, 40f), Heuristics.Ids[i], aiHeuristic2 == Heuristics.Ids[i]))
                    aiHeuristic2 = Heuristics.Ids[i];
            y += 44f;
            GUI.Label(new Rect(x, y, cw, 22f), Heuristics.Describe(aiHeuristic2), smallStyle); y += 22f;
        }

        GUI.Label(new Rect(x, y, 200f, 24f), "Search depth", headerStyle);
        GUI.Label(new Rect(x + half + 12f, y, half, 24f), humanVsAi ? "Player name" : "Playback speed", headerStyle);
        y += 28f;
        if (GUI.Button(new Rect(x, y, 44f, 44f), "-", buttonStyle)) depth = Mathf.Max(1, depth - 1);
        GUI.Label(new Rect(x + 56f, y + 6f, 60f, 34f), depth.ToString(), depthStyle);
        if (GUI.Button(new Rect(x + 128f, y, 44f, 44f), "+", buttonStyle)) depth = Mathf.Min(6, depth + 1);
        if (humanVsAi)
        {
            GUI.SetNextControlName("PlayerName");
            string n = GUI.TextField(new Rect(x + half + 12f, y, half, 44f), playerName, 20, fieldStyle);
            playerName = n;
        }
        else
        {
            float sw = (half - 16f) / 3f;
            for (int i = 0; i < 3; i++)
                if (Choice(new Rect(x + half + 12f + i * (sw + 8f), y, sw, 44f), SpeedNames[i], speed == i))
                    speed = i;
        }
        y += 72f;

        if (GUI.Button(new Rect(x, y, cw, 58f), "START GAME", bigButtonStyle))
        {
            GUI.FocusControl(null);
            if (string.IsNullOrWhiteSpace(playerName)) playerName = "Player";
            StartGame();
        }
        y += 72f;
        GUI.Label(new Rect(x, y, cw, 44f),
            "In game: click a gold-marked square to play  |  U undo  |  H hints  |  R restart  |  S screenshot  |  Esc menu",
            smallStyle);
    }

    void DrawHud()
    {
        float w = 340f;
        float h = 630f;
        hudRect = new Rect(16f, 16f, w, h);
        GUI.Box(hudRect, GUIContent.none, panelStyle);
        float x = hudRect.x + 20f, y = hudRect.y + 16f, cw = w - 40f;

        string blackName, whiteName, sub;
        if (humanVsAi)
        {
            blackName = humanPlaysBlack ? playerName : "AI " + aiHeuristic;
            whiteName = humanPlaysBlack ? "AI " + aiHeuristic : playerName;
            sub = Heuristics.Describe(aiHeuristic) + "  |  depth " + depth;
        }
        else
        {
            blackName = "AI " + aiHeuristic;
            whiteName = "AI " + aiHeuristic2;
            sub = "depth " + depth + "  |  speed " + SpeedNames[Mathf.Clamp(speed, 0, 2)].ToLower();
        }
        GUI.Label(new Rect(x, y, cw, 28f), humanVsAi ? "Human vs AI" : "AI vs AI", headerStyle); y += 26f;
        GUI.Label(new Rect(x, y, cw, 22f), sub, smallStyle); y += 32f;

        GUI.DrawTexture(new Rect(x, y + 4f, 22f, 22f), blackSwatch);
        GUI.Label(new Rect(x + 32f, y, cw - 90f, 30f), blackName, labelStyle);
        GUI.Label(new Rect(x + cw - 50f, y, 50f, 30f), board.BlackCount.ToString(), scoreStyle);
        y += 34f;
        GUI.DrawTexture(new Rect(x, y + 4f, 22f, 22f), whiteSwatch);
        GUI.Label(new Rect(x + 32f, y, cw - 90f, 30f), whiteName, labelStyle);
        GUI.Label(new Rect(x + cw - 50f, y, 50f, 30f), board.WhiteCount.ToString(), scoreStyle);
        y += 44f;

        string turn;
        if (board.IsGameOver) turn = "Game over";
        else if (IsHumanTurn) turn = Rules.ColorName(board.ToMove) + " to move - your turn";
        else turn = Rules.ColorName(board.ToMove) + " to move - AI " + (Thinking ? "thinking" + new string('.', 1 + (int)(Time.time * 3f) % 3) : "");
        GUI.Label(new Rect(x, y, cw, 48f), turn, labelStyle); y += 50f;
        if (!string.IsNullOrEmpty(message))
        {
            GUI.Label(new Rect(x, y, cw, 54f), message, smallStyle);
        }
        y += 58f;

        foreach (KeyValuePair<int, MinimaxAgent> kv in agents)
        {
            MinimaxAgent ag = kv.Value;
            string ev = ag.MovesMade > 0 ? "eval " + ag.LastValue.ToString("+0.0;-0.0;0.0") : "no move yet";
            GUI.Label(new Rect(x, y, cw, 22f),
                Rules.ColorName(kv.Key) + " AI " + ag.Name + ": " + (ag.AvgTime * 1000.0).ToString("0.0") + " ms/move, " + ev, smallStyle);
            y += 22f;
        }
        y += 12f;

        GUI.Label(new Rect(x, y, cw, 24f), "Moves (" + history.Count + ")", headerStyle); y += 26f;
        var sb = new StringBuilder();
        int firstPair = Mathf.Max(0, (history.Count + 1) / 2 - 6);
        for (int p = firstPair; p * 2 < history.Count; p++)
        {
            sb.Append((p + 1).ToString().PadLeft(2)).Append(".  ").Append(history[p * 2]);
            if (p * 2 + 1 < history.Count) sb.Append("   ").Append(history[p * 2 + 1]);
            sb.Append('\n');
        }
        GUI.Label(new Rect(x, y, cw, 130f), sb.ToString(), smallStyle);
        y = hudRect.yMax - 120f;

        float bw = (cw - 10f) * 0.5f;
        bool canUndo = humanVsAi && !Thinking && undoStack.Count > 0 && !board.IsGameOver;
        if (GUI.Button(new Rect(x, y, bw, 42f), "Undo (U)", canUndo ? buttonStyle : disabledStyle) && canUndo) Undo();
        if (GUI.Button(new Rect(x + bw + 10f, y, bw, 42f), showHints ? "Hints: on (H)" : "Hints: off (H)", buttonStyle)) showHints = !showHints;
        y += 52f;
        if (GUI.Button(new Rect(x, y, bw, 42f), "Restart (R)", Thinking ? disabledStyle : buttonStyle) && !Thinking) StartGame();
        if (GUI.Button(new Rect(x + bw + 10f, y, bw, 42f), "Menu (Esc)", buttonStyle)) GoToMenu();
    }

    void DrawGameOver(float vw)
    {
        if (Animating) return;
        // sits above the board (over the back wall) so the final position stays visible
        float w = 560f, h = 200f;
        overRect = new Rect((vw - w) * 0.5f, 18f, w, h);
        GUI.Box(overRect, GUIContent.none, panelStyle);
        GUI.Label(new Rect(overRect.x, overRect.y + 12f, w, 56f), resultTitle, resultStyle);
        GUI.Label(new Rect(overRect.x, overRect.y + 70f, w, 34f), resultDetail, detailStyle);
        float bw = (w - 80f) * 0.5f;
        if (GUI.Button(new Rect(overRect.x + 30f, overRect.y + 122f, bw, 52f), "Play again", bigButtonStyle)) StartGame();
        if (GUI.Button(new Rect(overRect.x + 50f + bw, overRect.y + 122f, bw, 52f), "Menu", buttonStyle)) GoToMenu();
    }

    // ================================================================ automatic screenshots (for checking a build)
    IEnumerator AutoScreenshots()
    {
        Directory.CreateDirectory(shotDir);
        yield return new WaitForSeconds(2f);
        ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "1_menu.png"));
        yield return new WaitForSeconds(1f);

        humanVsAi = false;
        aiHeuristic = "H4";
        aiHeuristic2 = "H3";
        depth = 3;
        speed = 1;
        StartGame();
        float t0 = Time.time;
        while (history.Count < 22 && !board.IsGameOver && Time.time - t0 < 60f) yield return null;
        while (Busy && Time.time - t0 < 70f) yield return null;
        yield return new WaitForSeconds(0.2f);
        ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "2_midgame.png"));
        Debug.Log("OTHELLO_SHOT midgame moves=" + history.Count + " black=" + board.BlackCount + " white=" + board.WhiteCount);

        speed = 2;
        t0 = Time.time;
        while (!board.IsGameOver && Time.time - t0 < 120f) yield return null;
        yield return new WaitForSeconds(1.2f);
        ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "3_gameover.png"));
        Debug.Log("OTHELLO_SHOT gameover over=" + board.IsGameOver + " moves=" + history.Count +
                  " black=" + board.BlackCount + " white=" + board.WhiteCount + " title=" + resultTitle);
        yield return new WaitForSeconds(0.5f);

        // Human vs AI: check that a screen click on a tile maps to the right square,
        // then play two human moves through the same code path a mouse click uses.
        humanVsAi = true;
        humanPlaysBlack = true;
        aiHeuristic = "H4";
        depth = 4;
        StartGame();
        int clicksOk = 0, clicksBad = 0;
        for (int turn = 0; turn < 2; turn++)
        {
            t0 = Time.time;
            while ((!IsHumanTurn || Busy) && Time.time - t0 < 20f) yield return null;
            yield return new WaitForSeconds(0.3f);
            List<int> legal = board.LegalMoves();
            foreach (int sq in legal)
            {
                Vector3 sp = cam.WorldToScreenPoint(builder.transform.TransformPoint(CellPos(sq, OthelloEnvironmentBuilder.TileTopY)));
                int hit = SquareUnderPointer(new Vector2(sp.x, Screen.height - sp.y));
                if (hit == sq) clicksOk++; else clicksBad++;
            }
            if (turn == 1)
            {
                Vector3 hp = cam.WorldToScreenPoint(builder.transform.TransformPoint(CellPos(legal[0], OthelloEnvironmentBuilder.TileTopY)));
                forcedHover = SquareUnderPointer(new Vector2(hp.x, Screen.height - hp.y));
                yield return new WaitForSeconds(0.2f);
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "4_human_turn.png"));
                yield return new WaitForSeconds(0.5f);
                forcedHover = -1;
            }
            if (legal.Count > 0) ApplyMove(legal[legal.Count / 2]);
        }
        t0 = Time.time;
        while (Busy && Time.time - t0 < 20f) yield return null;
        Debug.Log("OTHELLO_SHOT human clicks_ok=" + clicksOk + " clicks_bad=" + clicksBad + " moves=" + history.Count +
                  " history=" + string.Join(" ", history));
        yield return new WaitForSeconds(1f);
        Application.Quit();
    }
}
