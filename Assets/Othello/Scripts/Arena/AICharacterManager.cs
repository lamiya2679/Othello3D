// AICharacterManager.cs - the two characters standing at the table (seat 0 = left, seat 1 = right).
// Spawns them for a match, walks them in, and turns game events into animations and speech bubbles.
// In Human vs AI the human avatar takes seat 0 and the AI seat 1; in AI vs AI Black is left, White right.
using System.Collections;
using UnityEngine;

namespace OthelloArena
{
    public class AICharacterManager : MonoBehaviour
    {
        public class Seat
        {
            public CharacterProfile profile;
            public GameObject go;
            public CharacterAnimationController anim;
            public Transform head;
            public string bubble;
            public float bubbleUntil;
            public bool isHuman;
        }

        public readonly Seat[] seats = { new Seat(), new Seat() };
        ArenaMaterials mats;
        RuntimeAnimatorController controller;
        readonly System.Random rng = new System.Random();
        static readonly Vector3[] SeatPos = { new Vector3(-1.48f, 0.08f, 0.32f), new Vector3(1.48f, 0.08f, 0.32f) };
        static readonly float[] SeatYaw = { 118f, -118f };
        static readonly Vector3[] Entry = { new Vector3(-4.2f, 0.0f, 2.6f), new Vector3(4.2f, 0.0f, 2.6f) };

        public void Init(ArenaMaterials m, RuntimeAnimatorController c) { mats = m; controller = c; }

        public void Clear()
        {
            StopAllCoroutines();
            foreach (var s in seats)
            {
                if (s.go != null) Destroy(s.go);
                s.go = null; s.anim = null; s.profile = null; s.bubble = null;
            }
        }

        public void Setup(CharacterProfile left, bool leftHuman, CharacterProfile right, bool rightHuman, bool walkIn)
        {
            Clear();
            Spawn(0, left, leftHuman, walkIn);
            Spawn(1, right, rightHuman, walkIn);
        }

        void Spawn(int i, CharacterProfile p, bool human, bool walkIn)
        {
            var s = seats[i];
            s.profile = p; s.isHuman = human;
            s.go = CharacterSpawner.Spawn(p, mats, controller, transform, walkIn ? Entry[i] : SeatPos[i], SeatYaw[i]);
            s.anim = s.go.GetComponent<CharacterAnimationController>();
            s.head = s.go.transform.Find(CharacterRig.Head);
            if (walkIn) StartCoroutine(WalkIn(i));
            else s.anim.Play(Reaction.Idle);
        }

        IEnumerator WalkIn(int i)
        {
            var s = seats[i];
            var t = s.go.transform;
            Vector3 from = Entry[i], to = SeatPos[i];
            t.rotation = Quaternion.LookRotation(to - from);
            yield return null;
            s.anim.Play(Reaction.Walk);
            float dur = 1.7f, e = 0;
            while (e < dur && s.go != null)
            {
                e += Time.deltaTime;
                float k = Mathf.SmoothStep(0, 1, e / dur);
                t.localPosition = Vector3.Lerp(from, to, k);
                yield return null;
            }
            if (s.go == null) yield break;
            s.anim.StopWalking();
            float r = 0;
            Quaternion q0 = t.localRotation, q1 = Quaternion.Euler(0, SeatYaw[i], 0);
            while (r < 0.35f) { r += Time.deltaTime; t.localRotation = Quaternion.Slerp(q0, q1, r / 0.35f); yield return null; }
            t.localRotation = q1;
            s.anim.Play(Reaction.Entrance);
            Say(i, s.profile.Line(s.profile.greetLines, rng), 2.6f);
        }

        public void Play(int seat, Reaction r)
        {
            var s = seats[seat];
            if (s.anim != null) s.anim.Play(r);
        }

        public void StopThinking(int seat) { if (seats[seat].anim != null) seats[seat].anim.StopThinking(); }

        public void Say(int seat, string text, float seconds = 2.4f)
        {
            if (string.IsNullOrEmpty(text) || seats[seat].go == null) return;
            seats[seat].bubble = text;
            seats[seat].bubbleUntil = Time.time + seconds;
        }

        public void React(int seat, Reaction r, float chanceToSpeak = 1f)
        {
            Play(seat, r);
            var p = seats[seat].profile;
            if (p == null || seats[seat].isHuman || rng.NextDouble() > chanceToSpeak) return;
            string[] pool = r switch
            {
                Reaction.Happy => p.happyLines,
                Reaction.Surprised => p.surprisedLines,
                Reaction.Think => p.thinkLines,
                Reaction.Victory => p.victoryLines,
                Reaction.Defeat => p.defeatLines,
                _ => null,
            };
            Say(seat, p.Line(pool, rng));
        }

        /// <summary>Screen position above the character's head (for bubbles), z &lt; 0 when behind the camera.</summary>
        public Vector3 HeadScreen(int seat, Camera cam)
        {
            var s = seats[seat];
            if (s.head == null || cam == null) return new Vector3(0, 0, -1);
            return cam.WorldToScreenPoint(s.head.position + Vector3.up * 0.45f);
        }
    }
}
