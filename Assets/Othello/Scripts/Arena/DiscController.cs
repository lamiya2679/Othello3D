// DiscController.cs - one Othello disc: a black half and an ivory half stacked together.
// Showing black = black half on top; a flip turns the disc 180 degrees (DiscFlipAnimator).
using System.Collections;
using OthelloCore;
using UnityEngine;

namespace OthelloArena
{
    public class DiscController : MonoBehaviour
    {
        public const float Radius = 0.049f, HalfHeight = 0.009f;
        public int Color { get; private set; }
        Transform body;
        Renderer[] renderers;

        public static DiscController Create(Transform parent, Material black, Material white, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var d = go.AddComponent<DiscController>();
            d.body = MeshKit.Empty("Body", go.transform, Vector3.zero).transform;
            var top = MeshKit.Prim(PrimitiveType.Cylinder, "Half_Black", d.body, new Vector3(0, HalfHeight / 2, 0), new Vector3(Radius * 2, HalfHeight / 2, Radius * 2), black);
            var bot = MeshKit.Prim(PrimitiveType.Cylinder, "Half_White", d.body, new Vector3(0, -HalfHeight / 2, 0), new Vector3(Radius * 2, HalfHeight / 2, Radius * 2), white);
            // thin bevel ring so the two halves read as one premium disc
            d.renderers = new Renderer[] { top.GetComponent<Renderer>(), bot.GetComponent<Renderer>() };
            go.AddComponent<DiscFlipAnimator>();
            return d;
        }

        public void SetColorInstant(int color)
        {
            Color = color;
            body.localRotation = color == Rules.Black ? Quaternion.identity : Quaternion.Euler(180f, 0, 0);
            body.localPosition = Vector3.zero;
        }

        public void SetGhost(bool on)
        {
            foreach (var r in renderers)
            {
                r.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                if (on)
                {
                    var m = new Material(r.sharedMaterial);
                    r.sharedMaterial = m;
                }
            }
            if (on) transform.localScale = Vector3.one * 0.92f;
        }

        public IEnumerator DropIn(float duration)
        {
            float t = 0;
            Vector3 end = transform.localPosition;
            Vector3 start = end + Vector3.up * 0.16f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                transform.localPosition = Vector3.LerpUnclamped(start, end, k * k);
                yield return null;
            }
            transform.localPosition = end;
            AudioManager.Instance?.Play(Sfx.Place);
        }

        public IEnumerator Flip(int toColor, float duration)
        {
            Color = toColor;
            yield return GetComponent<DiscFlipAnimator>().FlipTo(body, toColor == Rules.Black, duration);
        }

        public IEnumerator Hop(float duration)
        {
            float t = 0;
            Vector3 p0 = body.localPosition;
            while (t < duration)
            {
                t += Time.deltaTime;
                body.localPosition = p0 + Vector3.up * Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI) * 0.04f;
                yield return null;
            }
            body.localPosition = p0;
        }
    }
}
