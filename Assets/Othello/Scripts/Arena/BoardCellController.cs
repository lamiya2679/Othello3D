// BoardCellController.cs - one of the 64 squares: knows its index and draws its overlays
// (legal-move glow, hover glow, last-move marker, corner-capture flash).
using UnityEngine;

namespace OthelloArena
{
    public class BoardCellController : MonoBehaviour
    {
        public int Square { get; private set; }
        GameObject legalGlow, hoverGlow, lastMark, cornerFlash;
        bool legal;
        float phase;
        float cornerT = -1f;
        Material cornerMatInstance;

        public void Init(int square, Material glow, Material hover, Material last, Material corner)
        {
            Square = square;
            phase = (square % 8 + square / 8) * 0.35f;
            float c = OthelloBoard3D.Cell;
            legalGlow = MeshKit.Prim(PrimitiveType.Quad, "LegalGlow", transform, new Vector3(0, 0.002f, 0), new Vector3(c * 0.62f, c * 0.62f, 1), glow, new Vector3(90, 0, 0), false);
            hoverGlow = MeshKit.Prim(PrimitiveType.Quad, "HoverGlow", transform, new Vector3(0, 0.0025f, 0), new Vector3(c * 1.15f, c * 1.15f, 1), hover, new Vector3(90, 0, 0), false);
            lastMark = MeshKit.Prim(PrimitiveType.Sphere, "LastMove", transform, new Vector3(0, 0.03f, 0), new Vector3(0.018f, 0.006f, 0.018f), last, null, false);
            cornerMatInstance = new Material(corner);
            cornerFlash = MeshKit.Prim(PrimitiveType.Quad, "CornerFlash", transform, new Vector3(0, 0.003f, 0), new Vector3(c * 2.4f, c * 2.4f, 1), cornerMatInstance, new Vector3(90, 0, 0), false);
            legalGlow.SetActive(false); hoverGlow.SetActive(false); lastMark.SetActive(false); cornerFlash.SetActive(false);
        }

        public void SetLegal(bool on) { legal = on; legalGlow.SetActive(on); }
        public void SetHover(bool on) => hoverGlow.SetActive(on);
        public void SetLast(bool on) => lastMark.SetActive(on);
        public void FlashCorner() { cornerT = 0f; cornerFlash.SetActive(true); }

        void Update()
        {
            if (legal)
            {
                float s = 0.62f + 0.1f * Mathf.Sin(Time.time * 3.2f + phase);
                legalGlow.transform.localScale = new Vector3(OthelloBoard3D.Cell * s, OthelloBoard3D.Cell * s, 1);
            }
            if (cornerT >= 0f)
            {
                cornerT += Time.deltaTime;
                float k = cornerT / 1.6f;
                float a = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
                cornerMatInstance.SetColor("_BaseColor", new Color(1f, 0.88f, 0.45f, a));
                float sc = OthelloBoard3D.Cell * (1.6f + k * 1.4f);
                cornerFlash.transform.localScale = new Vector3(sc, sc, 1);
                if (k >= 1f) { cornerT = -1f; cornerFlash.SetActive(false); }
            }
        }
    }
}
