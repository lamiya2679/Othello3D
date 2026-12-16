// OthelloBoard3D.cs - the 3D 8x8 board: wooden frame, gold border, emerald playing surface,
// 64 identifiable cells (BoardCellController) and the disc objects (DiscController).
// It only SHOWS a position; the rules live in OthelloCore.Board.
using System.Collections;
using System.Collections.Generic;
using OthelloCore;
using UnityEngine;

namespace OthelloArena
{
    public class OthelloBoard3D : MonoBehaviour
    {
        public const float Cell = 0.12f;
        public const float SurfaceY = 0.045f;     // local height of the playing surface
        public readonly BoardCellController[] cells = new BoardCellController[64];
        readonly DiscController[] discs = new DiscController[64];
        ArenaMaterials mats;
        Material discBlack, discWhite, glowMat, hoverMat, lastMat, cornerMat;
        Transform discRoot;
        DiscController ghost;
        public int BoardLayer { get; private set; }
        public float flipDuration = 0.32f;

        public static Vector3 CellLocal(int sq, float y = SurfaceY)
        {
            int row = sq / 8, col = sq % 8;
            return new Vector3((col - 3.5f) * Cell, y, (3.5f - row) * Cell);
        }

        public Vector3 CellWorld(int sq, float y = SurfaceY) => transform.TransformPoint(CellLocal(sq, y));

        public void Build(ArenaMaterials m, int boardLayer)
        {
            mats = m;
            BoardLayer = boardLayer;
            Material frameWood = mats.Lit(Color.white, 0.6f, 0f, ProceduralTextures.Wood, new Vector2(0.5f, 2f));
            Material gold = mats.Gold(0.7f);
            Material felt = mats.Lit(Color.white, 0.22f, 0f, ProceduralTextures.Felt, new Vector2(2, 2));
            Material line = mats.Lit(Palette.Hex(0x05261A), 0.3f);
            discBlack = mats.Lit(Palette.Hex(0x0D0D10), 0.86f, 0.05f);
            discWhite = mats.Lit(Palette.Ivory, 0.7f, 0f);
            glowMat = mats.Additive(new Color(1f, 0.82f, 0.35f, 0.75f), ProceduralTextures.Glow);
            hoverMat = mats.Additive(new Color(0.6f, 1f, 0.75f, 0.6f), ProceduralTextures.Glow);
            lastMat = mats.Emissive(Palette.RedBright, Palette.RedBright * 2.2f);
            cornerMat = mats.Additive(new Color(1f, 0.9f, 0.5f, 1f), ProceduralTextures.Glow);

            float half = 4 * Cell;
            var t = transform;
            MeshKit.Prim(PrimitiveType.Cube, "Frame", t, new Vector3(0, 0.02f, 0), new Vector3(half * 2 + 0.16f, 0.04f, half * 2 + 0.16f), frameWood);
            MeshKit.Prim(PrimitiveType.Cube, "GoldBorder", t, new Vector3(0, 0.035f, 0), new Vector3(half * 2 + 0.05f, 0.018f, half * 2 + 0.05f), gold);
            MeshKit.Prim(PrimitiveType.Cube, "Surface", t, new Vector3(0, SurfaceY - 0.005f, 0), new Vector3(half * 2, 0.01f, half * 2), felt);
            for (int i = 0; i <= 8; i++)
            {
                float p = -half + i * Cell;
                MeshKit.Prim(PrimitiveType.Cube, "LineX", t, new Vector3(0, SurfaceY + 0.0006f, p), new Vector3(half * 2, 0.001f, 0.004f), line, null, false);
                MeshKit.Prim(PrimitiveType.Cube, "LineZ", t, new Vector3(p, SurfaceY + 0.0006f, 0), new Vector3(0.004f, 0.001f, half * 2), line, null, false);
            }
            foreach (var sp in new[] { new Vector2(-2, -2), new Vector2(2, -2), new Vector2(-2, 2), new Vector2(2, 2) })
                MeshKit.Prim(PrimitiveType.Cylinder, "StarPoint", t, new Vector3(sp.x * Cell, SurfaceY + 0.001f, sp.y * Cell), new Vector3(0.016f, 0.001f, 0.016f), gold, null, false);
            // gold corner ornaments on the frame
            foreach (var c in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
                MeshKit.Prim(PrimitiveType.Sphere, "CornerGem", t, new Vector3(c.x * (half + 0.05f), 0.045f, c.y * (half + 0.05f)), new Vector3(0.035f, 0.02f, 0.035f),
                    mats.Emissive(Palette.EmeraldBright, Palette.EmeraldBright * 1.2f, 0.95f), null, false);
            // coordinates a-h / 1-8 in gold along the frame
            for (int i = 0; i < 8; i++)
            {
                Label3D(t, "abcdefgh"[i].ToString(), new Vector3((i - 3.5f) * Cell, 0.041f, -half - 0.045f));
                Label3D(t, (i + 1).ToString(), new Vector3(-half - 0.045f, 0.041f, (3.5f - i) * Cell));
            }

            var cellRoot = MeshKit.Empty("Cells", t, Vector3.zero).transform;
            for (int sq = 0; sq < 64; sq++)
            {
                var go = new GameObject("Cell_" + Rules.SquareName(sq));
                go.layer = boardLayer;
                go.transform.SetParent(cellRoot, false);
                go.transform.localPosition = CellLocal(sq);
                var bc = go.AddComponent<BoxCollider>();
                bc.size = new Vector3(Cell, 0.02f, Cell);
                var cell = go.AddComponent<BoardCellController>();
                cell.Init(sq, glowMat, hoverMat, lastMat, cornerMat);
                cells[sq] = cell;
            }
            discRoot = MeshKit.Empty("Discs", t, Vector3.zero).transform;
            ghost = DiscController.Create(discRoot, discBlack, discWhite, "GhostDisc");
            ghost.SetGhost(true);
            ghost.gameObject.SetActive(false);
        }

        void Label3D(Transform parent, string text, Vector3 pos)
        {
            var go = new GameObject("Coord_" + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = new Vector3(90, 0, 0);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = UIFactory.DisplayFont;
            tm.fontSize = 64;
            tm.characterSize = 0.0042f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Palette.GoldLight;
            go.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
        }

        /// <summary>Show a position instantly (start, undo, replay).</summary>
        public void ShowBoard(Board b)
        {
            for (int sq = 0; sq < 64; sq++)
            {
                int c = b.Cell(sq);
                if (c == Rules.Empty)
                {
                    if (discs[sq] != null) { Destroy(discs[sq].gameObject); discs[sq] = null; }
                    continue;
                }
                if (discs[sq] == null) discs[sq] = NewDisc(sq);
                discs[sq].SetColorInstant(c);
            }
        }

        DiscController NewDisc(int sq)
        {
            var d = DiscController.Create(discRoot, discBlack, discWhite, "Disc_" + Rules.SquareName(sq));
            d.transform.localPosition = CellLocal(sq, SurfaceY + DiscController.HalfHeight);
            return d;
        }

        /// <summary>Animate a move: drop the new disc, then flip the captured ones in a wave.</summary>
        public IEnumerator AnimateMove(int square, int color, ulong flips, float speed = 1f)
        {
            if (discs[square] == null) discs[square] = NewDisc(square);
            var placed = discs[square];
            placed.SetColorInstant(color);
            yield return placed.DropIn(0.2f / speed);
            var list = Rules.BitList(flips);
            int r0 = square / 8, c0 = square % 8;
            list.Sort((a, b) => Dist(a, r0, c0).CompareTo(Dist(b, r0, c0)));
            float wave = 0.045f / speed;
            var running = new List<Coroutine>();
            for (int i = 0; i < list.Count; i++)
            {
                int sq = list[i];
                if (discs[sq] == null) { discs[sq] = NewDisc(sq); discs[sq].SetColorInstant(Rules.Opponent(color)); }
                running.Add(StartCoroutine(discs[sq].Flip(color, flipDuration / speed)));
                yield return new WaitForSeconds(wave);
            }
            foreach (var c in running) yield return c;
        }

        static int Dist(int sq, int r0, int c0) => Mathf.Max(Mathf.Abs(sq / 8 - r0), Mathf.Abs(sq % 8 - c0));

        public void ShowHints(ulong legal, bool on)
        {
            for (int sq = 0; sq < 64; sq++) cells[sq].SetLegal(on && (legal >> sq & 1UL) != 0);
        }

        public void ShowLastMove(int sq)
        {
            for (int i = 0; i < 64; i++) cells[i].SetLast(i == sq);
        }

        public void FlashCorner(int sq) => cells[sq].FlashCorner();

        public void ShowGhost(int sq, int color)
        {
            if (sq < 0) { ghost.gameObject.SetActive(false); return; }
            ghost.gameObject.SetActive(true);
            ghost.SetColorInstant(color);
            ghost.transform.localPosition = CellLocal(sq, SurfaceY + DiscController.HalfHeight + 0.012f);
            for (int i = 0; i < 64; i++) cells[i].SetHover(i == sq);
        }

        public void ClearOverlays()
        {
            for (int i = 0; i < 64; i++) { cells[i].SetLegal(false); cells[i].SetHover(false); cells[i].SetLast(false); }
            ghost.gameObject.SetActive(false);
        }

        /// <summary>Square under a screen point (Board layer raycast), or -1.</summary>
        public int SquareAt(Camera cam, Vector2 screenPos)
        {
            if (cam == null) return -1;
            var ray = cam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out var hit, 50f, 1 << BoardLayer))
            {
                var cell = hit.collider.GetComponent<BoardCellController>();
                if (cell != null) return cell.Square;
            }
            return -1;
        }

        /// <summary>Victory sweep: discs of the winner glow one after another.</summary>
        public IEnumerator Celebrate(int winnerColor)
        {
            for (int sq = 0; sq < 64; sq++)
            {
                if (discs[sq] != null && (winnerColor == 0 || discs[sq].Color == winnerColor))
                {
                    StartCoroutine(discs[sq].Hop(0.35f));
                    yield return new WaitForSeconds(0.012f);
                }
            }
        }
    }
}
