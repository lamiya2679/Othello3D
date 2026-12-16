// CharacterSpawner.cs - builds a character for a CharacterProfile.
// Until real rigged models are imported (e.g. VRoid -> UniVRM), every character is a stylised
// PLACEHOLDER figure made of simple shapes, but with the correct palette, hair style, outfit,
// accessories, big anime eyes and a real Animator rig (see CharacterRig for the bone paths).
using UnityEngine;

namespace OthelloArena
{
    /// <summary>Bone paths of the placeholder rig. The editor builds the animation clips on these paths.</summary>
    public static class CharacterRig
    {
        public const string Rig = "Rig";
        public const string Hips = "Rig/Hips";
        public const string Torso = Hips + "/Torso";
        public const string Head = Torso + "/Head";
        public const string EyeL = Head + "/EyeL", EyeR = Head + "/EyeR", Mouth = Head + "/Mouth";
        public const string ShoulderL = Torso + "/ShoulderL", ShoulderR = Torso + "/ShoulderR";
        public const string ElbowL = ShoulderL + "/ElbowL", ElbowR = ShoulderR + "/ElbowR";
        public const string LegL = Hips + "/LegL", LegR = Hips + "/LegR";
        public static readonly string[] Rotated = { Hips, Torso, Head, ShoulderL, ShoulderR, ElbowL, ElbowR, LegL, LegR };
        public static readonly string[] Scaled = { EyeL, EyeR, Mouth };

        public const float HipHeight = 0.72f;
        public static readonly Vector3 TorsoPos = new Vector3(0, 0.02f, 0);
        public static readonly Vector3 HeadPos = new Vector3(0, 0.47f, 0);
        public static readonly Vector3 ShoulderLPos = new Vector3(-0.19f, 0.40f, 0), ShoulderRPos = new Vector3(0.19f, 0.40f, 0);
        public static readonly Vector3 ElbowPos = new Vector3(0, -0.26f, 0);
        public static readonly Vector3 LegLPos = new Vector3(-0.075f, 0, 0), LegRPos = new Vector3(0.075f, 0, 0);
    }

    public static class CharacterSpawner
    {
        public static GameObject Spawn(CharacterProfile p, ArenaMaterials mats, RuntimeAnimatorController controller, Transform parent,
                                       Vector3 pos, float yaw, int layer = 0)
        {
            var root = new GameObject("Character_" + p.id);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localEulerAngles = new Vector3(0, yaw, 0);
            var oc = p.Colors;

            Material skin = mats.Lit(p.skin, 0.35f);
            Material hair = mats.Lit(p.hairColor, 0.55f);
            Material main = mats.Lit(oc.main, 0.45f);
            Material second = mats.Lit(oc.second, 0.4f);
            Material accent = mats.Lit(oc.accent, 0.6f);
            Material trim = mats.Lit(oc.trim, 0.65f, 0.85f);
            Material eyeWhite = mats.Lit(Color.white, 0.8f);
            Material iris = mats.Emissive(p.eyes, p.eyes * 0.25f, 0.9f);
            Material pupil = mats.Lit(Palette.Hex(0x0A0A0E), 0.9f);
            Material mouthM = mats.Lit(Palette.Hex(0x9A3A40), 0.5f);
            Material blush = mats.Transparent(new Color(1f, 0.45f, 0.5f, 0.35f), 0.2f);
            Material shoes = mats.Lit(Palette.Hex(0x1A1412), 0.6f);
            Material gem = mats.Emissive(Palette.EmeraldBright, Palette.EmeraldBright * 1.4f, 0.95f);
            Material redGem = mats.Emissive(Palette.RedBright, Palette.RedBright * 1.2f, 0.95f);

            bool female = p.gender == Gender.Female;
            var rig = MeshKit.Empty("Rig", root.transform, Vector3.zero).transform;
            var hips = MeshKit.Empty("Hips", rig, new Vector3(0, CharacterRig.HipHeight, 0)).transform;
            var torso = MeshKit.Empty("Torso", hips, CharacterRig.TorsoPos).transform;
            var head = MeshKit.Empty("Head", torso, CharacterRig.HeadPos).transform;

            // ---------------- legs ----------------
            foreach (var (name, lp) in new[] { ("LegL", CharacterRig.LegLPos), ("LegR", CharacterRig.LegRPos) })
            {
                var leg = MeshKit.Empty(name, hips, lp).transform;
                Material legMat = female ? skin : second;
                MeshKit.Prim(PrimitiveType.Capsule, "LegVis", leg, new Vector3(0, -0.34f, 0), new Vector3(0.11f, 0.35f, 0.11f), legMat);
                MeshKit.Prim(PrimitiveType.Sphere, "Shoe", leg, new Vector3(0, -0.69f, 0.035f), new Vector3(0.11f, 0.07f, 0.17f), female ? trim : shoes);
            }

            // ---------------- torso & outfit ----------------
            switch (p.outfit)
            {
                case Outfit.RoyalCoat:
                    MeshKit.MeshObj(MeshKit.Frustum(0.14f, 0.17f, 24), "Coat", torso, Vector3.zero, new Vector3(1, 0.43f, 0.72f), main);
                    MeshKit.MeshObj(MeshKit.Frustum(0.2f, 0.145f, 24, 360f, 0.02f), "CoatTails", hips, new Vector3(0, -0.42f, 0), new Vector3(1, 0.46f, 0.8f), main);
                    MeshKit.Prim(PrimitiveType.Cube, "Lapel", torso, new Vector3(0, 0.25f, 0.105f), new Vector3(0.09f, 0.3f, 0.02f), second);
                    for (int i = 0; i < 3; i++)
                        MeshKit.Prim(PrimitiveType.Sphere, "Button", torso, new Vector3(0.06f, 0.1f + i * 0.08f, 0.11f), Vector3.one * 0.022f, trim);
                    MeshKit.Prim(PrimitiveType.Cube, "Epaulette", torso, new Vector3(-0.17f, 0.41f, 0), new Vector3(0.09f, 0.025f, 0.1f), trim);
                    MeshKit.Prim(PrimitiveType.Cube, "Epaulette", torso, new Vector3(0.17f, 0.41f, 0), new Vector3(0.09f, 0.025f, 0.1f), trim);
                    MeshKit.Prim(PrimitiveType.Cylinder, "Belt", torso, new Vector3(0, 0.03f, 0), new Vector3(0.29f, 0.02f, 0.21f), trim);
                    break;
                case Outfit.GuardianCape:
                    MeshKit.MeshObj(MeshKit.Frustum(0.145f, 0.17f, 24), "Tunic", torso, Vector3.zero, new Vector3(1, 0.43f, 0.74f), main);
                    MeshKit.MeshObj(MeshKit.Frustum(0.19f, 0.15f, 24), "TunicSkirt", hips, new Vector3(0, -0.3f, 0), new Vector3(1, 0.34f, 0.8f), main);
                    MeshKit.Prim(PrimitiveType.Cube, "Sash", torso, new Vector3(0, 0.22f, 0.1f), new Vector3(0.06f, 0.44f, 0.02f), second, new Vector3(0, 0, 28f));
                    MeshKit.MeshObj(MeshKit.Frustum(0.36f, 0.19f, 24, 210f, 0.04f), "Cape", torso, new Vector3(0, -0.62f, -0.03f), new Vector3(1, 1.05f, 0.9f), second);
                    MeshKit.Prim(PrimitiveType.Cylinder, "Belt", torso, new Vector3(0, 0.03f, 0), new Vector3(0.3f, 0.025f, 0.22f), trim);
                    MeshKit.Prim(PrimitiveType.Cube, "Pauldron", torso, new Vector3(-0.17f, 0.41f, 0), new Vector3(0.11f, 0.04f, 0.12f), trim);
                    MeshKit.Prim(PrimitiveType.Cube, "Pauldron", torso, new Vector3(0.17f, 0.41f, 0), new Vector3(0.11f, 0.04f, 0.12f), trim);
                    break;
                case Outfit.Dress:
                    MeshKit.MeshObj(MeshKit.Frustum(0.12f, 0.15f, 24), "Bodice", torso, Vector3.zero, new Vector3(1, 0.43f, 0.72f), main);
                    MeshKit.MeshObj(MeshKit.Frustum(0.36f, 0.125f, 32, 360f, 0.03f), "Skirt", hips, new Vector3(0, -0.6f, 0), new Vector3(1, 0.64f, 0.9f), main);
                    MeshKit.MeshObj(MeshKit.Frustum(0.37f, 0.33f, 32), "SkirtHem", hips, new Vector3(0, -0.62f, 0), new Vector3(1, 0.06f, 0.9f), second);
                    MeshKit.Prim(PrimitiveType.Cylinder, "Waist", torso, new Vector3(0, 0.04f, 0), new Vector3(0.26f, 0.03f, 0.19f), second);
                    MeshKit.Prim(PrimitiveType.Cube, "Collar", torso, new Vector3(0, 0.38f, 0.085f), new Vector3(0.16f, 0.06f, 0.03f), second, new Vector3(0, 0, 45));
                    break;
                case Outfit.Gown:
                    MeshKit.MeshObj(MeshKit.Frustum(0.12f, 0.145f, 24), "Bodice", torso, Vector3.zero, new Vector3(1, 0.36f, 0.72f), main);
                    MeshKit.Prim(PrimitiveType.Sphere, "Shoulders", torso, new Vector3(0, 0.40f, 0), new Vector3(0.34f, 0.08f, 0.17f), skin);
                    MeshKit.MeshObj(MeshKit.Torus(0.06f, 32, 8), "OffShoulderTrim", torso, new Vector3(0, 0.355f, 0), new Vector3(0.33f, 1, 0.24f), second);
                    MeshKit.MeshObj(MeshKit.Frustum(0.46f, 0.12f, 36, 360f, 0.06f), "Gown", hips, new Vector3(0, -0.72f, 0), new Vector3(1, 0.76f, 0.92f), main);
                    MeshKit.MeshObj(MeshKit.Frustum(0.48f, 0.36f, 36), "GownHem", hips, new Vector3(0, -0.72f, 0), new Vector3(1, 0.1f, 0.94f), second);
                    MeshKit.MeshObj(MeshKit.Frustum(0.25f, 0.12f, 24, 120f, 0.02f), "GownPanel", hips, new Vector3(0, -0.7f, 0.04f), new Vector3(1, 0.7f, -1f), second);
                    MeshKit.Prim(PrimitiveType.Cylinder, "Waist", torso, new Vector3(0, 0.03f, 0), new Vector3(0.25f, 0.03f, 0.18f), second);
                    MeshKit.Prim(PrimitiveType.Sphere, "WaistGem", torso, new Vector3(0, 0.035f, 0.09f), Vector3.one * 0.03f, gem);
                    break;
                default: // Casual (human avatar)
                    MeshKit.MeshObj(MeshKit.Frustum(0.14f, 0.165f, 24), "Jacket", torso, Vector3.zero, new Vector3(1, 0.43f, 0.72f), main);
                    MeshKit.Prim(PrimitiveType.Cube, "Shirt", torso, new Vector3(0, 0.26f, 0.1f), new Vector3(0.1f, 0.3f, 0.02f), second);
                    MeshKit.MeshObj(MeshKit.Frustum(0.17f, 0.15f, 24), "JacketHem", hips, new Vector3(0, -0.18f, 0), new Vector3(1, 0.2f, 0.78f), main);
                    MeshKit.Prim(PrimitiveType.Cylinder, "Belt", torso, new Vector3(0, 0.03f, 0), new Vector3(0.29f, 0.02f, 0.21f), trim);
                    break;
            }
            MeshKit.Prim(PrimitiveType.Cylinder, "Neck", torso, new Vector3(0, 0.45f, 0), new Vector3(0.075f, 0.04f, 0.075f), skin);

            // ---------------- arms ----------------
            Material sleeve = p.outfit == Outfit.Gown ? skin : main;
            foreach (var (sName, eName, sp) in new[] { ("ShoulderL", "ElbowL", CharacterRig.ShoulderLPos), ("ShoulderR", "ElbowR", CharacterRig.ShoulderRPos) })
            {
                var sh = MeshKit.Empty(sName, torso, sp).transform;
                MeshKit.Prim(PrimitiveType.Capsule, "UpperArm", sh, new Vector3(0, -0.13f, 0), new Vector3(0.078f, 0.14f, 0.078f), sleeve);
                var el = MeshKit.Empty(eName, sh, CharacterRig.ElbowPos).transform;
                MeshKit.Prim(PrimitiveType.Capsule, "Forearm", el, new Vector3(0, -0.12f, 0), new Vector3(0.068f, 0.125f, 0.068f), p.outfit == Outfit.Gown ? skin : sleeve);
                MeshKit.Prim(PrimitiveType.Cylinder, "Cuff", el, new Vector3(0, -0.2f, 0), new Vector3(0.075f, 0.015f, 0.075f), p.outfit == Outfit.Gown ? second : trim);
                MeshKit.Prim(PrimitiveType.Sphere, "Hand", el, new Vector3(0, -0.255f, 0), new Vector3(0.07f, 0.08f, 0.06f), skin);
            }

            // ---------------- head & face ----------------
            MeshKit.Prim(PrimitiveType.Sphere, "Skull", head, new Vector3(0, 0.15f, 0), new Vector3(0.29f, 0.31f, 0.28f), skin);
            MeshKit.Prim(PrimitiveType.Sphere, "Chin", head, new Vector3(0, 0.07f, 0.04f), new Vector3(0.17f, 0.12f, 0.17f), skin);
            foreach (var (eyeName, x) in new[] { ("EyeL", -0.058f), ("EyeR", 0.058f) })
            {
                var eye = MeshKit.Empty(eyeName, head, new Vector3(x, 0.135f, 0.122f)).transform;
                MeshKit.Prim(PrimitiveType.Sphere, "Sclera", eye, Vector3.zero, new Vector3(0.066f, 0.08f, 0.03f), eyeWhite);
                MeshKit.Prim(PrimitiveType.Sphere, "Iris", eye, new Vector3(0, -0.004f, 0.009f), new Vector3(0.05f, 0.066f, 0.02f), iris);
                MeshKit.Prim(PrimitiveType.Sphere, "Pupil", eye, new Vector3(0, -0.006f, 0.016f), new Vector3(0.024f, 0.034f, 0.01f), pupil);
                MeshKit.Prim(PrimitiveType.Sphere, "Shine", eye, new Vector3(x < 0 ? 0.01f : -0.01f, 0.014f, 0.02f), new Vector3(0.014f, 0.014f, 0.006f), eyeWhite, null, false);
                MeshKit.Prim(PrimitiveType.Cube, "Lash", eye, new Vector3(0, 0.041f, 0.006f), new Vector3(female ? 0.072f : 0.064f, female ? 0.012f : 0.008f, 0.012f), pupil,
                    new Vector3(0, 0, x < 0 ? 8f : -8f), false);
                MeshKit.Prim(PrimitiveType.Cube, "Brow", eye, new Vector3(0, 0.07f, 0.0f), new Vector3(0.055f, 0.009f, 0.01f), hair, new Vector3(0, 0, x < 0 ? -6f : 6f), false);
            }
            var mouth = MeshKit.Empty("Mouth", head, new Vector3(0, 0.055f, 0.118f)).transform;
            MeshKit.Prim(PrimitiveType.Sphere, "Lips", mouth, Vector3.zero, new Vector3(0.036f, 0.011f, 0.012f), mouthM, null, false);
            MeshKit.Prim(PrimitiveType.Sphere, "Nose", head, new Vector3(0, 0.095f, 0.135f), new Vector3(0.012f, 0.014f, 0.01f), skin, null, false);
            if (female)
                foreach (float x in new[] { -0.085f, 0.085f })
                    MeshKit.Prim(PrimitiveType.Sphere, "Blush", head, new Vector3(x, 0.09f, 0.105f), new Vector3(0.04f, 0.018f, 0.01f), blush, null, false);

            // ---------------- hair ----------------
            MeshKit.Prim(PrimitiveType.Sphere, "HairCap", head, new Vector3(0, 0.185f, -0.015f), new Vector3(0.315f, 0.29f, 0.3f), hair);
            switch (p.hair)
            {
                case HairStyle.ShortNeat:
                    MeshKit.Prim(PrimitiveType.Sphere, "Fringe", head, new Vector3(0, 0.255f, 0.1f), new Vector3(0.27f, 0.1f, 0.11f), hair, new Vector3(-12, 0, 0));
                    MeshKit.Prim(PrimitiveType.Capsule, "SideL", head, new Vector3(-0.135f, 0.14f, 0.02f), new Vector3(0.05f, 0.08f, 0.07f), hair);
                    MeshKit.Prim(PrimitiveType.Capsule, "SideR", head, new Vector3(0.135f, 0.14f, 0.02f), new Vector3(0.05f, 0.08f, 0.07f), hair);
                    for (int i = -2; i <= 2; i++)
                        MeshKit.Prim(PrimitiveType.Capsule, "Spike", head, new Vector3(i * 0.05f, 0.22f, 0.13f), new Vector3(0.045f, 0.06f, 0.03f), hair, new Vector3(30, 0, i * 12f));
                    break;
                case HairStyle.ShortSwept:
                    MeshKit.Prim(PrimitiveType.Sphere, "Fringe", head, new Vector3(-0.03f, 0.25f, 0.1f), new Vector3(0.28f, 0.11f, 0.11f), hair, new Vector3(-10, 0, -14));
                    MeshKit.Prim(PrimitiveType.Capsule, "Swoop", head, new Vector3(0.06f, 0.27f, 0.08f), new Vector3(0.07f, 0.12f, 0.06f), hair, new Vector3(0, 0, -62));
                    MeshKit.Prim(PrimitiveType.Capsule, "SideL", head, new Vector3(-0.138f, 0.12f, 0.0f), new Vector3(0.05f, 0.1f, 0.08f), hair);
                    MeshKit.Prim(PrimitiveType.Capsule, "SideR", head, new Vector3(0.138f, 0.12f, 0.0f), new Vector3(0.05f, 0.1f, 0.08f), hair);
                    MeshKit.Prim(PrimitiveType.Sphere, "Nape", head, new Vector3(0, 0.08f, -0.1f), new Vector3(0.24f, 0.16f, 0.14f), hair);
                    break;
                case HairStyle.LongStraight:
                    MeshKit.Prim(PrimitiveType.Sphere, "Fringe", head, new Vector3(0, 0.25f, 0.1f), new Vector3(0.28f, 0.11f, 0.11f), hair, new Vector3(-8, 0, 0));
                    MeshKit.Prim(PrimitiveType.Capsule, "Back", head, new Vector3(0, -0.06f, -0.1f), new Vector3(0.3f, 0.36f, 0.1f), hair);
                    MeshKit.Prim(PrimitiveType.Capsule, "LockL", head, new Vector3(-0.14f, 0.0f, 0.05f), new Vector3(0.06f, 0.2f, 0.06f), hair);
                    MeshKit.Prim(PrimitiveType.Capsule, "LockR", head, new Vector3(0.14f, 0.0f, 0.05f), new Vector3(0.06f, 0.2f, 0.06f), hair);
                    break;
                case HairStyle.LongWavy:
                    MeshKit.Prim(PrimitiveType.Sphere, "Fringe", head, new Vector3(0.02f, 0.25f, 0.1f), new Vector3(0.29f, 0.11f, 0.11f), hair, new Vector3(-8, 0, 10));
                    for (int i = 0; i < 6; i++)
                    {
                        float y = 0.08f - i * 0.085f, sway = (i % 2 == 0 ? 0.02f : -0.02f);
                        MeshKit.Prim(PrimitiveType.Sphere, "Wave", head, new Vector3(sway, y, -0.11f), new Vector3(0.32f - i * 0.012f, 0.13f, 0.12f), hair);
                    }
                    for (int s = -1; s <= 1; s += 2)
                        for (int i = 0; i < 4; i++)
                            MeshKit.Prim(PrimitiveType.Sphere, "Curl", head, new Vector3(s * (0.15f + (i % 2) * 0.015f), 0.06f - i * 0.08f, 0.04f - i * 0.02f),
                                new Vector3(0.075f, 0.1f, 0.075f), hair);
                    break;
            }

            // ---------------- accessories ----------------
            switch (p.accessory)
            {
                case "emerald":
                    MeshKit.Prim(PrimitiveType.Sphere, "Brooch", torso, new Vector3(-0.07f, 0.32f, 0.115f), new Vector3(0.04f, 0.05f, 0.025f), gem);
                    MeshKit.MeshObj(MeshKit.Torus(0.1f, 24, 6), "BroochRing", torso, new Vector3(-0.07f, 0.32f, 0.112f), new Vector3(0.05f, 1, 0.06f), trim, new Vector3(90, 0, 0), false);
                    MeshKit.Prim(PrimitiveType.Sphere, "Earring", head, new Vector3(0.145f, 0.08f, 0.0f), Vector3.one * 0.022f, gem, null, false);
                    break;
                case "ribbon":
                    MeshKit.Prim(PrimitiveType.Cube, "RibbonL", head, new Vector3(0.09f, 0.3f, -0.02f), new Vector3(0.09f, 0.06f, 0.02f), accent, new Vector3(0, 30, 25));
                    MeshKit.Prim(PrimitiveType.Cube, "RibbonR", head, new Vector3(0.17f, 0.27f, -0.02f), new Vector3(0.09f, 0.06f, 0.02f), accent, new Vector3(0, 30, -25));
                    MeshKit.Prim(PrimitiveType.Sphere, "RibbonKnot", head, new Vector3(0.13f, 0.285f, -0.01f), Vector3.one * 0.035f, accent);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * Mathf.PI * 2 / 5;
                        MeshKit.Prim(PrimitiveType.Sphere, "Petal", head, new Vector3(-0.12f + Mathf.Cos(a) * 0.022f, 0.27f + Mathf.Sin(a) * 0.022f, 0.06f),
                            Vector3.one * 0.026f, mats.Lit(Color.white, 0.5f), null, false);
                    }
                    MeshKit.Prim(PrimitiveType.Sphere, "FlowerCore", head, new Vector3(-0.12f, 0.27f, 0.07f), Vector3.one * 0.018f, trim, null, false);
                    MeshKit.Prim(PrimitiveType.Sphere, "Pendant", torso, new Vector3(0, 0.33f, 0.11f), Vector3.one * 0.03f, accent);
                    break;
                case "cape":
                    MeshKit.Prim(PrimitiveType.Sphere, "CapeClasp", torso, new Vector3(0, 0.38f, 0.1f), new Vector3(0.05f, 0.05f, 0.03f), gem);
                    MeshKit.MeshObj(MeshKit.Torus(0.12f, 24, 6), "ClaspRing", torso, new Vector3(0, 0.38f, 0.097f), new Vector3(0.065f, 1, 0.065f), trim, new Vector3(90, 0, 0), false);
                    break;
                case "rose":
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * Mathf.PI * 2 / 7;
                        MeshKit.Prim(PrimitiveType.Sphere, "RosePetal", head, new Vector3(-0.15f + Mathf.Cos(a) * 0.022f, 0.24f + Mathf.Sin(a) * 0.022f, 0.03f),
                            new Vector3(0.035f, 0.035f, 0.03f), mats.Lit(Palette.RedBright, 0.55f));
                    }
                    MeshKit.Prim(PrimitiveType.Sphere, "RoseHeart", head, new Vector3(-0.15f, 0.24f, 0.045f), Vector3.one * 0.03f, mats.Lit(Palette.Red, 0.6f));
                    MeshKit.Prim(PrimitiveType.Cube, "RoseLeaf", head, new Vector3(-0.19f, 0.21f, 0.02f), new Vector3(0.04f, 0.015f, 0.02f), mats.Lit(Palette.Emerald, 0.5f), new Vector3(0, 0, -30));
                    MeshKit.MeshObj(MeshKit.Torus(0.06f, 32, 6), "Necklace", torso, new Vector3(0, 0.40f, 0.01f), new Vector3(0.2f, 1, 0.15f), trim, new Vector3(-20, 0, 0), false);
                    MeshKit.Prim(PrimitiveType.Sphere, "NecklaceGem", torso, new Vector3(0, 0.36f, 0.09f), new Vector3(0.03f, 0.04f, 0.02f), redGem);
                    MeshKit.Prim(PrimitiveType.Sphere, "EarringL", head, new Vector3(-0.145f, 0.07f, 0.0f), Vector3.one * 0.02f, gem, null, false);
                    MeshKit.Prim(PrimitiveType.Sphere, "EarringR", head, new Vector3(0.145f, 0.07f, 0.0f), Vector3.one * 0.02f, gem, null, false);
                    MeshKit.MeshObj(MeshKit.Torus(0.12f, 24, 6), "Tiara", head, new Vector3(0, 0.3f, 0.0f), new Vector3(0.2f, 1, 0.19f), trim, new Vector3(-15, 0, 0), false);
                    break;
            }

            if (layer != 0) SetLayer(root, layer);
            var anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var cac = root.AddComponent<CharacterAnimationController>();
            cac.Init(p);
            return root;
        }

        public static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayer(t.gameObject, layer);
        }
    }
}
