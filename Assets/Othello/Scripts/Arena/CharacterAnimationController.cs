// CharacterAnimationController.cs - drives a character's Animator from game events.
// Animator parameters (see the controller built by Tools > Othello > Setup Emerald Arena):
//   bools:    Think, Focus, Walk, Victory, Defeat
//   triggers: Entrance, Reach, Happy, Surprised
// Blinking is layered on top in LateUpdate.
using UnityEngine;

namespace OthelloArena
{
    public enum Reaction { Idle, Entrance, Think, Focus, Walk, Reach, Happy, Surprised, Victory, Defeat }

    public class CharacterAnimationController : MonoBehaviour
    {
        public CharacterProfile Profile { get; private set; }
        Animator anim;
        Transform eyeL, eyeR;
        Vector3 eyeLBase, eyeRBase;
        float nextBlink, blinkT = -1f;
        static readonly int PThink = Animator.StringToHash("Think"), PFocus = Animator.StringToHash("Focus"),
            PWalk = Animator.StringToHash("Walk"), PVictory = Animator.StringToHash("Victory"), PDefeat = Animator.StringToHash("Defeat"),
            PEntrance = Animator.StringToHash("Entrance"), PReach = Animator.StringToHash("Reach"),
            PHappy = Animator.StringToHash("Happy"), PSurprised = Animator.StringToHash("Surprised");

        public void Init(CharacterProfile p)
        {
            Profile = p;
            anim = GetComponent<Animator>();
            eyeL = transform.Find(CharacterRig.EyeL);
            eyeR = transform.Find(CharacterRig.EyeR);
            if (eyeL != null) { eyeLBase = eyeL.localScale; eyeRBase = eyeR.localScale; }
            nextBlink = Time.time + Random.Range(1.5f, 4f);
        }

        bool Ready => anim != null && anim.runtimeAnimatorController != null && anim.isActiveAndEnabled;

        public void Play(Reaction r)
        {
            if (!Ready) return;
            switch (r)
            {
                case Reaction.Idle: ResetAll(); break;
                case Reaction.Entrance: ResetAll(); anim.SetTrigger(PEntrance); break;
                case Reaction.Think: anim.SetBool(PFocus, false); anim.SetBool(PThink, true); break;
                case Reaction.Focus: anim.SetBool(PThink, false); anim.SetBool(PFocus, true); break;
                case Reaction.Walk: anim.SetBool(PWalk, true); break;
                case Reaction.Reach: anim.SetBool(PThink, false); anim.SetBool(PFocus, false); anim.SetTrigger(PReach); break;
                case Reaction.Happy: anim.SetTrigger(PHappy); break;
                case Reaction.Surprised: anim.SetTrigger(PSurprised); break;
                case Reaction.Victory: ResetAll(); anim.SetBool(PVictory, true); break;
                case Reaction.Defeat: ResetAll(); anim.SetBool(PDefeat, true); break;
            }
        }

        public void StopThinking() { if (Ready) { anim.SetBool(PThink, false); anim.SetBool(PFocus, false); } }
        public void StopWalking() { if (Ready) anim.SetBool(PWalk, false); }

        public void ResetAll()
        {
            if (!Ready) return;
            anim.SetBool(PThink, false); anim.SetBool(PFocus, false); anim.SetBool(PWalk, false);
            anim.SetBool(PVictory, false); anim.SetBool(PDefeat, false);
            anim.ResetTrigger(PReach); anim.ResetTrigger(PHappy); anim.ResetTrigger(PSurprised); anim.ResetTrigger(PEntrance);
        }

        void LateUpdate()
        {
            if (eyeL == null) return;
            if (blinkT < 0f && Time.time >= nextBlink) blinkT = 0f;
            if (blinkT >= 0f)
            {
                blinkT += Time.deltaTime;
                float k = blinkT / 0.14f;
                float s = k < 1f ? Mathf.Abs(1f - 2f * k) : 1f;
                s = Mathf.Max(0.08f, s);
                eyeL.localScale = new Vector3(eyeLBase.x, eyeLBase.y * s, eyeLBase.z);
                eyeR.localScale = new Vector3(eyeRBase.x, eyeRBase.y * s, eyeRBase.z);
                if (k >= 1f) { blinkT = -1f; nextBlink = Time.time + Random.Range(2f, 5f); }
            }
        }
    }
}
