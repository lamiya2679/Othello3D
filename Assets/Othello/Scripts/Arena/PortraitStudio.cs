// PortraitStudio.cs - live character portraits for the UI cards.
// Each requested character gets its own copy in a hidden "studio" below the arena, a small
// camera that only sees the Portrait layer, and a RenderTexture shown by a RawImage.
// The copies play their Idle animation, so portraits are alive (and can preview reactions).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace OthelloArena
{
    public class PortraitStudio : MonoBehaviour
    {
        public static PortraitStudio Instance { get; private set; }
        class Slot { public GameObject character; public Camera cam; public RenderTexture rt; public CharacterAnimationController anim; }
        readonly Dictionary<string, Slot> slots = new Dictionary<string, Slot>();
        ArenaMaterials mats;
        RuntimeAnimatorController controller;
        int layer;
        int next;

        public void Init(ArenaMaterials m, RuntimeAnimatorController c, int portraitLayer)
        {
            Instance = this;
            mats = m; controller = c; layer = portraitLayer;
            transform.position = new Vector3(0, -200f, 0);
            // studio lighting (key + fill + rim), only meaningful down here
            AddLight(new Vector3(40, -30, 0), Palette.Hex(0xFFE6C4), 1.25f);
            AddLight(new Vector3(20, 150, 0), Palette.Hex(0x9FE8C0), 0.45f);
            AddLight(new Vector3(10, 180, 0), Palette.Hex(0xFFD58A), 0.6f);
        }

        void AddLight(Vector3 euler, Color c, float intensity)
        {
            var go = MeshKit.Empty("StudioLight", transform, Vector3.zero, euler);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            go.transform.localPosition = Quaternion.Euler(euler) * Vector3.back * 6f + new Vector3(0, 1.2f, 0);
            l.range = 30f; l.spotAngle = 170f; l.intensity = intensity * 30f; l.color = c; l.shadows = LightShadows.None;
            l.cullingMask = 1 << layer;
            // keep studio lights following each slot is unnecessary: slots sit close together below
        }

        public static string Key(CharacterProfile p, bool fullBody) => p.id + "_" + p.outfitIndex + (fullBody ? "_full" : "_half");

        /// <summary>Disable every portrait camera (call when a screen opens, then Get() what it needs).</summary>
        public void BeginScreen()
        {
            foreach (var s in slots.Values) s.cam.enabled = false;
        }

        public RenderTexture Get(CharacterProfile p, bool fullBody, out CharacterAnimationController anim)
        {
            string key = Key(p, fullBody);
            if (!slots.TryGetValue(key, out var s))
            {
                s = new Slot();
                int idx = next++;
                // a small row of booths; all near x = 0 so the studio lights cover them
                var booth = MeshKit.Empty("Booth_" + key, transform, new Vector3((idx % 6 - 2.5f) * 3f, 0, (idx / 6) * 3f));
                s.character = CharacterSpawner.Spawn(p, mats, controller, booth.transform, Vector3.zero, 180f, layer);
                s.anim = s.character.GetComponent<CharacterAnimationController>();
                var cg = MeshKit.Empty("Cam", booth.transform, Vector3.zero);
                s.cam = cg.AddComponent<Camera>();
                s.cam.cullingMask = 1 << layer;
                s.cam.clearFlags = CameraClearFlags.SolidColor;
                s.cam.backgroundColor = new Color(0, 0, 0, 0);
                s.cam.fieldOfView = fullBody ? 26f : 22f;
                s.cam.nearClipPlane = 0.1f; s.cam.farClipPlane = 12f;
                // characters face -Z here (yaw 180), so the camera looks from -Z towards +Z
                if (fullBody)
                {
                    cg.transform.localPosition = new Vector3(0, 0.85f, -3.6f);
                    cg.transform.LookAt(booth.transform.position + new Vector3(0, 0.78f, 0));
                }
                else
                {
                    cg.transform.localPosition = new Vector3(0, 1.22f, -2.1f);
                    cg.transform.LookAt(booth.transform.position + new Vector3(0, 1.12f, 0));
                }
                s.rt = new RenderTexture(fullBody ? 420 : 400, fullBody ? 720 : 520, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Portrait_" + key };
                s.cam.targetTexture = s.rt;
                var data = s.cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = false;
                data.renderShadows = false;
                slots[key] = s;
            }
            s.cam.enabled = true;
            anim = s.anim;
            return s.rt;
        }

        public RenderTexture Get(CharacterProfile p, bool fullBody) => Get(p, fullBody, out _);

        /// <summary>Rebuild one character (after an outfit change).</summary>
        public void Forget(CharacterProfile p, bool fullBody)
        {
            string key = Key(p, fullBody);
            if (slots.TryGetValue(key, out var s))
            {
                Destroy(s.character.transform.parent.gameObject);
                s.rt.Release();
                slots.Remove(key);
            }
        }
    }
}
