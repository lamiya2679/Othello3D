// DiscFlipAnimator.cs - smooth 180-degree flip: the disc lifts, turns over around its own axis
// and settles back down. Used for every captured disc.
using System.Collections;
using UnityEngine;

namespace OthelloArena
{
    public class DiscFlipAnimator : MonoBehaviour
    {
        public float liftHeight = 0.045f;

        public IEnumerator FlipTo(Transform body, bool blackUp, float duration)
        {
            Quaternion from = body.localRotation;
            Quaternion to = blackUp ? Quaternion.identity : Quaternion.Euler(180f, 0, 0);
            // turn around an axis that varies a little per disc, so a wave of flips looks natural
            float axisAngle = (transform.position.x * 37f + transform.position.z * 53f) % 60f - 30f;
            Vector3 axis = Quaternion.Euler(0, axisAngle, 0) * Vector3.right;
            float t = 0f;
            bool clicked = false;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                float e = k < 0.5f ? 2 * k * k : 1 - Mathf.Pow(-2 * k + 2, 2) / 2;   // ease in-out
                body.localRotation = Quaternion.AngleAxis(180f * e, axis) * from;
                body.localPosition = Vector3.up * Mathf.Sin(k * Mathf.PI) * liftHeight;
                if (!clicked && k > 0.85f) { clicked = true; AudioManager.Instance?.Play(Sfx.Flip); }
                yield return null;
            }
            body.localRotation = to;
            body.localPosition = Vector3.zero;
        }
    }
}
