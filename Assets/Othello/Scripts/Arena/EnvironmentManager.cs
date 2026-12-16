// EnvironmentManager.cs - builds the Emerald Strategy Arena: a palace hall with emerald walls,
// columns with gold capitals, arched green-glass windows, chandeliers, banners, lanterns,
// a marble floor, floating particles, light shafts, the gaming table and the post-processing volume.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OthelloArena
{
    public class EnvironmentManager : MonoBehaviour
    {
        public ArenaMaterials mats;
        public Transform tableTop;            // the board is placed on this
        public const float TableHeight = 0.80f;
        public Light keyLight, tableSpot;
        public Volume volume;
        ReflectionProbe probe;
        ParticleSystem dust;

        const float HallHalfWidth = 11f, HallFront = -14f, HallBack = 20f, HallHeight = 11f;

        public void Build(ArenaMaterials m)
        {
            mats = m;
            var root = transform;
            Material floorMat = mats.Lit(Color.white, 0.86f, 0f, ProceduralTextures.Marble, new Vector2(6, 9));
            Material wallMat = mats.Lit(Palette.Hex(0x0E4A31), 0.35f, 0f, ProceduralTextures.MarbleDark, new Vector2(8, 3));
            Material columnMat = mats.Lit(Color.white, 0.7f, 0f, ProceduralTextures.MarbleDark, new Vector2(1, 3));
            Material gold = mats.Gold();
            Material ceilingMat = mats.Lit(Palette.Hex(0x05261A), 0.2f);
            Material glassMat = mats.Emissive(Palette.Hex(0x0F4D33), Palette.Hex(0x2FA66A) * 1.6f, 0.9f);
            Material bannerRed = mats.Lit(Palette.Red, 0.25f);
            Material bannerBlack = mats.Lit(Palette.Black, 0.3f);
            Material discBlackMat = mats.Lit(Palette.Black, 0.8f);
            Material discWhiteMat = mats.Lit(Palette.Ivory, 0.6f);
            Material candle = mats.Emissive(Palette.Hex(0xFFE2A0), Palette.Hex(0xFFC56B) * 3.2f, 0.2f);

            // ---------------- floor, walls, ceiling ----------------
            float depth = HallBack - HallFront, midZ = (HallBack + HallFront) / 2f;
            MeshKit.Prim(PrimitiveType.Cube, "Floor", root, new Vector3(0, -0.05f, midZ), new Vector3(HallHalfWidth * 2, 0.1f, depth), floorMat);
            MeshKit.Prim(PrimitiveType.Cube, "Ceiling", root, new Vector3(0, HallHeight, midZ), new Vector3(HallHalfWidth * 2, 0.2f, depth), ceilingMat, null, false);
            MeshKit.Prim(PrimitiveType.Cube, "WallBack", root, new Vector3(0, HallHeight / 2, HallBack), new Vector3(HallHalfWidth * 2, HallHeight, 0.4f), wallMat);
            MeshKit.Prim(PrimitiveType.Cube, "WallFront", root, new Vector3(0, HallHeight / 2, HallFront), new Vector3(HallHalfWidth * 2, HallHeight, 0.4f), wallMat, null, false);
            MeshKit.Prim(PrimitiveType.Cube, "WallLeft", root, new Vector3(-HallHalfWidth, HallHeight / 2, midZ), new Vector3(0.4f, HallHeight, depth), wallMat);
            MeshKit.Prim(PrimitiveType.Cube, "WallRight", root, new Vector3(HallHalfWidth, HallHeight / 2, midZ), new Vector3(0.4f, HallHeight, depth), wallMat);
            // gold trims: skirting and cornice on every wall
            foreach (float y in new[] { 0.18f, 0.32f, HallHeight - 0.45f, HallHeight - 0.25f })
            {
                float h = y < 1 ? 0.08f : 0.12f;
                MeshKit.Prim(PrimitiveType.Cube, "TrimBack", root, new Vector3(0, y, HallBack - 0.22f), new Vector3(HallHalfWidth * 2, h, 0.06f), gold, null, false);
                MeshKit.Prim(PrimitiveType.Cube, "TrimL", root, new Vector3(-HallHalfWidth + 0.22f, y, midZ), new Vector3(0.06f, h, depth), gold, null, false);
                MeshKit.Prim(PrimitiveType.Cube, "TrimR", root, new Vector3(HallHalfWidth - 0.22f, y, midZ), new Vector3(0.06f, h, depth), gold, null, false);
            }
            // gold inlay lines in the floor (a long carpet-like path to the table)
            Material runner = mats.Lit(Palette.Hex(0x0A3A27), 0.55f);
            MeshKit.Prim(PrimitiveType.Cube, "Runner", root, new Vector3(0, 0.002f, midZ), new Vector3(3.4f, 0.006f, depth - 1), runner, null, false);
            MeshKit.Prim(PrimitiveType.Cube, "RunnerGoldL", root, new Vector3(-1.75f, 0.004f, midZ), new Vector3(0.08f, 0.008f, depth - 1), gold, null, false);
            MeshKit.Prim(PrimitiveType.Cube, "RunnerGoldR", root, new Vector3(1.75f, 0.004f, midZ), new Vector3(0.08f, 0.008f, depth - 1), gold, null, false);
            var ring = MeshKit.MeshObj(MeshKit.Torus(0.012f, 64, 6), "FloorMedallion", root, new Vector3(0, 0.01f, 0), new Vector3(5.2f, 1, 5.2f), gold, null, false);
            MeshKit.MeshObj(MeshKit.Torus(0.01f, 64, 6), "FloorMedallion2", root, new Vector3(0, 0.01f, 0), new Vector3(4.6f, 1, 4.6f), gold, null, false);

            // ---------------- columns ----------------
            for (int side = -1; side <= 1; side += 2)
                for (float z = -9f; z <= 18f; z += 4.5f)
                    Column(root, new Vector3(side * 6.6f, 0, z), columnMat, gold);

            // ---------------- arched windows ----------------
            for (int i = -2; i <= 2; i++)
                ArchWindow(root, new Vector3(i * 4.2f, 2.0f, HallBack - 0.21f), 0f, glassMat, gold);
            for (int side = -1; side <= 1; side += 2)
                for (float z = -6.75f; z <= 16f; z += 4.5f)
                    ArchWindow(root, new Vector3(side * (HallHalfWidth - 0.21f), 2.2f, z), side * 90f, glassMat, gold);

            // ---------------- banners ----------------
            for (int i = -1; i <= 1; i += 2)
                for (int k = 0; k < 2; k++)
                    Banner(root, new Vector3(i * (2.1f + k * 4.2f), 7.4f, HallBack - 0.3f), bannerRed, bannerBlack, gold, discBlackMat, discWhiteMat);

            // ---------------- chandeliers ----------------
            Chandelier(root, new Vector3(0, 7.2f, 0.4f), 1.4f, gold, candle, 1.0f);
            Chandelier(root, new Vector3(0, 7.8f, 8.5f), 1.2f, gold, candle, 0.8f);
            Chandelier(root, new Vector3(0, 7.8f, -7f), 1.1f, gold, candle, 0.6f);

            // ---------------- lanterns on the columns ----------------
            for (int side = -1; side <= 1; side += 2)
                for (float z = -9f; z <= 18f; z += 9f)
                    Lantern(root, new Vector3(side * 6.1f, 3.1f, z), gold, candle);

            // ---------------- light shafts from the back windows (fake volumetrics) ----------------
            Material shaft = mats.Additive(new Color(0.55f, 1f, 0.75f, 0.06f), ProceduralTextures.Shaft);
            for (int i = -2; i <= 2; i++)
            {
                var s = MeshKit.Prim(PrimitiveType.Quad, "LightShaft", root, new Vector3(i * 4.2f, 3.6f, HallBack - 4.5f), new Vector3(2.4f, 9f, 1), shaft,
                    new Vector3(-28f, 0, 0), false);
                s.GetComponent<MeshRenderer>().receiveShadows = false;
            }

            // ---------------- the gaming table ----------------
            BuildTable(root, gold);

            // ---------------- lights, sky, fog, reflections, post ----------------
            BuildLighting(root);
            BuildParticles(root);
            BuildVolume(root);
        }

        void Column(Transform root, Vector3 pos, Material shaft, Material gold)
        {
            var c = MeshKit.Empty("Column", root, pos).transform;
            MeshKit.Prim(PrimitiveType.Cube, "Plinth", c, new Vector3(0, 0.25f, 0), new Vector3(1.25f, 0.5f, 1.25f), shaft);
            MeshKit.Prim(PrimitiveType.Cylinder, "BaseRing", c, new Vector3(0, 0.6f, 0), new Vector3(1.05f, 0.1f, 1.05f), gold);
            MeshKit.Prim(PrimitiveType.Cylinder, "Shaft", c, new Vector3(0, 0.6f + 4.2f, 0), new Vector3(0.82f, 4.2f, 0.82f), shaft);
            for (int i = 0; i < 3; i++)
                MeshKit.Prim(PrimitiveType.Cylinder, "Band", c, new Vector3(0, 2.6f + i * 2.4f, 0), new Vector3(0.86f, 0.03f, 0.86f), gold, null, false);
            MeshKit.Prim(PrimitiveType.Cylinder, "CapRing", c, new Vector3(0, 9.05f, 0), new Vector3(1.02f, 0.12f, 1.02f), gold);
            MeshKit.MeshObj(MeshKit.Frustum(0.42f, 0.78f, 24), "Capital", c, new Vector3(0, 9.15f, 0), new Vector3(1, 0.85f, 1), gold);
            MeshKit.Prim(PrimitiveType.Cube, "Abacus", c, new Vector3(0, 10.2f, 0), new Vector3(1.6f, 0.4f, 1.6f), shaft);
        }

        void ArchWindow(Transform root, Vector3 basePos, float yaw, Material glass, Material gold)
        {
            var w = MeshKit.Empty("ArchWindow", root, basePos, new Vector3(0, yaw, 0)).transform;
            const float width = 1.9f, height = 4.2f;
            MeshKit.Prim(PrimitiveType.Quad, "Glass", w, new Vector3(0, height / 2, -0.02f), new Vector3(width, height, 1), glass, new Vector3(0, 180, 0), false);
            MeshKit.MeshObj(MeshKit.HalfDisc(), "GlassArch", w, new Vector3(0, height, -0.02f), new Vector3(width, width, 1), glass, null, false);
            // gold frame and mullions
            MeshKit.Prim(PrimitiveType.Cube, "FrameL", w, new Vector3(-width / 2, height / 2, -0.05f), new Vector3(0.09f, height, 0.08f), gold, null, false);
            MeshKit.Prim(PrimitiveType.Cube, "FrameR", w, new Vector3(width / 2, height / 2, -0.05f), new Vector3(0.09f, height, 0.08f), gold, null, false);
            MeshKit.Prim(PrimitiveType.Cube, "Sill", w, new Vector3(0, 0, -0.08f), new Vector3(width + 0.3f, 0.12f, 0.18f), gold, null, false);
            MeshKit.Prim(PrimitiveType.Cube, "Mullion", w, new Vector3(0, height / 2 + 0.4f, -0.05f), new Vector3(0.04f, height + 0.8f, 0.05f), gold, null, false);
            for (int i = 1; i < 4; i++)
                MeshKit.Prim(PrimitiveType.Cube, "Transom", w, new Vector3(0, i * height / 4, -0.05f), new Vector3(width, 0.035f, 0.05f), gold, null, false);
            var arch = MeshKit.MeshObj(MeshKit.Torus(0.05f, 48, 6), "ArchFrame", w, new Vector3(0, height, -0.05f), new Vector3(width, 1, width), gold, new Vector3(90, 0, 0), false);
        }

        void Banner(Transform root, Vector3 pos, Material red, Material black, Material gold, Material discB, Material discW)
        {
            var b = MeshKit.Empty("Banner", root, pos).transform;
            MeshKit.Prim(PrimitiveType.Cylinder, "Rod", b, new Vector3(0, 1.75f, 0), new Vector3(0.06f, 0.8f, 0.06f), gold, new Vector3(0, 0, 90), false);
            MeshKit.Prim(PrimitiveType.Cube, "Cloth", b, new Vector3(0, 0, 0), new Vector3(1.3f, 3.4f, 0.03f), red, null, false);
            MeshKit.Prim(PrimitiveType.Cube, "Border", b, new Vector3(0, 0, 0.01f), new Vector3(1.42f, 3.5f, 0.02f), black, null, false);
            MeshKit.Prim(PrimitiveType.Cube, "GoldStripe", b, new Vector3(0, -1.2f, -0.02f), new Vector3(1.3f, 0.06f, 0.01f), gold, null, false);
            MeshKit.Prim(PrimitiveType.Cube, "GoldStripe2", b, new Vector3(0, 1.2f, -0.02f), new Vector3(1.3f, 0.06f, 0.01f), gold, null, false);
            // Othello emblem: four discs in the starting square
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -0.2f : 0.2f), y = (i < 2 ? 0.2f : -0.2f);
                MeshKit.Prim(PrimitiveType.Cylinder, "EmblemDisc", b, new Vector3(x, y, -0.03f), new Vector3(0.34f, 0.01f, 0.34f),
                    (i == 0 || i == 3) ? discW : discB, new Vector3(90, 0, 0), false);
            }
            MeshKit.MeshObj(MeshKit.Torus(0.04f, 40, 6), "EmblemRing", b, new Vector3(0, 0, -0.03f), new Vector3(1.05f, 1, 1.05f), gold, new Vector3(90, 0, 0), false);
            // pointed bottom
            MeshKit.Prim(PrimitiveType.Cube, "Tail", b, new Vector3(0, -1.85f, 0), new Vector3(0.92f, 0.92f, 0.03f), red, new Vector3(0, 0, 45), false);
        }

        void Chandelier(Transform root, Vector3 pos, float size, Material gold, Material candle, float lightScale)
        {
            var c = MeshKit.Empty("Chandelier", root, pos).transform;
            MeshKit.Prim(PrimitiveType.Cylinder, "Chain", c, new Vector3(0, (HallHeight - pos.y) / 2, 0), new Vector3(0.04f, (HallHeight - pos.y) / 2, 0.04f), gold, null, false);
            MeshKit.MeshObj(MeshKit.Torus(0.035f, 48, 8), "Ring", c, Vector3.zero, new Vector3(size * 2, 1, size * 2), gold, null, false);
            MeshKit.MeshObj(MeshKit.Torus(0.05f, 40, 8), "RingInner", c, new Vector3(0, 0.45f, 0), new Vector3(size * 1.1f, 1, size * 1.1f), gold, null, false);
            MeshKit.Prim(PrimitiveType.Sphere, "Hub", c, new Vector3(0, 0.1f, 0), new Vector3(0.35f, 0.5f, 0.35f), gold, null, false);
            int n = 12;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                var p = new Vector3(Mathf.Cos(a) * size, 0.08f, Mathf.Sin(a) * size);
                MeshKit.Prim(PrimitiveType.Cylinder, "Candle", c, p, new Vector3(0.05f, 0.09f, 0.05f), candle, null, false);
                MeshKit.Prim(PrimitiveType.Sphere, "Flame", c, p + Vector3.up * 0.13f, new Vector3(0.06f, 0.1f, 0.06f), candle, null, false);
            }
            var lg = MeshKit.Empty("ChandelierLight", c, new Vector3(0, -0.3f, 0));
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Palette.Hex(0xFFC98A);
            l.range = 14f;
            l.intensity = 9f * lightScale;
            l.shadows = LightShadows.None;
        }

        void Lantern(Transform root, Vector3 pos, Material gold, Material candle)
        {
            var c = MeshKit.Empty("Lantern", root, pos).transform;
            MeshKit.Prim(PrimitiveType.Cube, "Arm", c, new Vector3(pos.x > 0 ? 0.25f : -0.25f, 0.3f, 0), new Vector3(0.5f, 0.04f, 0.04f), gold, null, false);
            MeshKit.Prim(PrimitiveType.Cube, "Cage", c, Vector3.zero, new Vector3(0.26f, 0.42f, 0.26f), mats.Transparent(new Color(1f, 0.85f, 0.5f, 0.25f)), null, false);
            MeshKit.Prim(PrimitiveType.Cube, "Top", c, new Vector3(0, 0.25f, 0), new Vector3(0.32f, 0.06f, 0.32f), gold, null, false);
            MeshKit.Prim(PrimitiveType.Cube, "Bottom", c, new Vector3(0, -0.23f, 0), new Vector3(0.3f, 0.05f, 0.3f), gold, null, false);
            MeshKit.Prim(PrimitiveType.Sphere, "Flame", c, Vector3.zero, new Vector3(0.1f, 0.16f, 0.1f), candle, null, false);
            var l = c.gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Palette.Hex(0xFFB867);
            l.range = 6f;
            l.intensity = 3.2f;
            l.shadows = LightShadows.None;
        }

        void BuildTable(Transform root, Material gold)
        {
            Material wood = mats.Lit(Color.white, 0.55f, 0f, ProceduralTextures.Wood, new Vector2(1, 1));
            Material woodDark = mats.Lit(Palette.WoodDark, 0.45f);
            var t = MeshKit.Empty("GameTable", root, Vector3.zero).transform;
            // dais under the table
            MeshKit.Prim(PrimitiveType.Cylinder, "Dais", t, new Vector3(0, 0.04f, 0), new Vector3(4.4f, 0.04f, 4.4f), mats.Lit(Palette.Hex(0x0B3324), 0.8f, 0f, ProceduralTextures.MarbleDark));
            MeshKit.MeshObj(MeshKit.Torus(0.012f, 64, 6), "DaisGold", t, new Vector3(0, 0.08f, 0), new Vector3(4.4f, 1, 4.4f), gold, null, false);
            var top = MeshKit.Prim(PrimitiveType.Cube, "TableTop", t, new Vector3(0, TableHeight - 0.04f, 0), new Vector3(2.3f, 0.08f, 1.7f), wood);
            MeshKit.Prim(PrimitiveType.Cube, "Apron", t, new Vector3(0, TableHeight - 0.14f, 0), new Vector3(2.1f, 0.14f, 1.5f), woodDark);
            // gold edge trim
            MeshKit.Prim(PrimitiveType.Cube, "TrimF", t, new Vector3(0, TableHeight - 0.04f, -0.86f), new Vector3(2.34f, 0.03f, 0.02f), gold, null, false);
            MeshKit.Prim(PrimitiveType.Cube, "TrimB", t, new Vector3(0, TableHeight - 0.04f, 0.86f), new Vector3(2.34f, 0.03f, 0.02f), gold, null, false);
            MeshKit.Prim(PrimitiveType.Cube, "TrimL", t, new Vector3(-1.16f, TableHeight - 0.04f, 0), new Vector3(0.02f, 0.03f, 1.74f), gold, null, false);
            MeshKit.Prim(PrimitiveType.Cube, "TrimR", t, new Vector3(1.16f, TableHeight - 0.04f, 0), new Vector3(0.02f, 0.03f, 1.74f), gold, null, false);
            // carved legs
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * 0.95f, z = (i < 2 ? -1 : 1) * 0.65f;
                MeshKit.MeshObj(MeshKit.Frustum(0.07f, 0.045f, 16), "Leg", t, new Vector3(x, 0.08f, z), new Vector3(1, TableHeight - 0.25f, 1), woodDark);
                MeshKit.Prim(PrimitiveType.Sphere, "LegKnob", t, new Vector3(x, 0.14f, z), new Vector3(0.16f, 0.12f, 0.16f), gold, null, false);
            }
            tableTop = MeshKit.Empty("BoardAnchor", t, new Vector3(0, TableHeight, 0)).transform;
        }

        void BuildLighting(Transform root)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.Hex(0x3B5E4C);
            RenderSettings.ambientEquatorColor = Palette.Hex(0x234A37);
            RenderSettings.ambientGroundColor = Palette.Hex(0x120F0A);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = Palette.Hex(0x0A2419);
            RenderSettings.fogDensity = 0.018f;
            RenderSettings.skybox = null;

            var kl = MeshKit.Empty("KeyLight", root, new Vector3(0, 10, 0), new Vector3(52f, -28f, 0));
            keyLight = kl.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = Palette.Hex(0xFFE1B0);
            keyLight.intensity = 0.55f;
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = 0.75f;
            RenderSettings.sun = keyLight;

            // warm cinematic spot over the table: the board is always the brightest thing
            var sp = MeshKit.Empty("TableSpot", root, new Vector3(0, 6.2f, -1.4f));
            sp.transform.LookAt(new Vector3(0, TableHeight, 0.05f));
            tableSpot = sp.AddComponent<Light>();
            tableSpot.type = LightType.Spot;
            tableSpot.color = Palette.Hex(0xFFE4B8);
            tableSpot.intensity = 38f;
            tableSpot.range = 14f;
            tableSpot.spotAngle = 34f;
            tableSpot.innerSpotAngle = 18f;
            tableSpot.shadows = LightShadows.Soft;

            // cool emerald rim from the back windows
            var rim = MeshKit.Empty("RimLight", root, new Vector3(0, 4.5f, 6f));
            rim.transform.LookAt(new Vector3(0, 1.0f, 0));
            var rl = rim.AddComponent<Light>();
            rl.type = LightType.Spot;
            rl.color = Palette.Hex(0x7CFFB8);
            rl.intensity = 14f;
            rl.range = 12f;
            rl.spotAngle = 60f;
            rl.shadows = LightShadows.None;

            var pg = MeshKit.Empty("ReflectionProbe", root, new Vector3(0, 2.2f, 1f));
            probe = pg.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.size = new Vector3(HallHalfWidth * 2, HallHeight, HallBack - HallFront);
            probe.center = new Vector3(0, HallHeight / 2 - 2.2f, (HallBack + HallFront) / 2 - 1f);
            probe.resolution = 256;
            probe.hdr = true;
            probe.boxProjection = true;
            probe.intensity = 1f;
        }

        public void RefreshReflections()
        {
            if (probe != null) probe.RenderProbe();
        }

        void BuildParticles(Transform root)
        {
            var go = MeshKit.Empty("FloatingDust", root, new Vector3(0, 3.5f, 3f));
            dust = go.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = dust.main;
            main.loop = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 14f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.45f, 0.7f), new Color(0.6f, 1f, 0.75f, 0.5f));
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;
            var em = dust.emission;
            em.rateOverTime = 45f;
            var sh = dust.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(18f, 6f, 26f);
            var vel = dust.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.y = new ParticleSystem.MinMaxCurve(0.03f, 0.1f);
            vel.x = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);
            var col = dust.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var pm = new Material(mats.particles);
            pm.SetTexture("_BaseMap", ProceduralTextures.SoftCircle);
            r.sharedMaterial = pm;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            dust.Play();
        }

        void BuildVolume(Transform root)
        {
            var vgo = MeshKit.Empty("PostProcessVolume", root, Vector3.zero);
            volume = vgo.AddComponent<Volume>();
            volume.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.55f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.65f);
            bloom.tint.Override(Palette.Hex(0xFFE7B5));
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.32f);
            vig.smoothness.Override(0.45f);
            vig.color.Override(Palette.Hex(0x02100A));
            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.25f);
            ca.contrast.Override(12f);
            ca.saturation.Override(8f);
            var wb = profile.Add<WhiteBalance>(true);
            wb.temperature.Override(6f);
            volume.sharedProfile = profile;
        }

        public void SetQuality(int level)
        {
            // 0 low, 1 medium, 2 high
            if (volume != null) volume.enabled = level > 0;
            if (dust != null) { var em = dust.emission; em.rateOverTime = level == 0 ? 10f : 45f; }
            if (keyLight != null) keyLight.shadows = level == 0 ? LightShadows.Hard : LightShadows.Soft;
            if (tableSpot != null) tableSpot.shadows = level == 0 ? LightShadows.None : LightShadows.Soft;
        }
    }
}
