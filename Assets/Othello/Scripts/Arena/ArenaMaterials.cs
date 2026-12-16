// ArenaMaterials.cs - template materials created once in the editor (Tools > Othello > Setup Emerald Arena).
// Runtime code copies these instead of calling Shader.Find, so the Windows build always contains
// the exact URP shader variants it needs.
using UnityEngine;

namespace OthelloArena
{
    [CreateAssetMenu(menuName = "Othello/Arena Materials")]
    public class ArenaMaterials : ScriptableObject
    {
        public Material lit;              // URP Lit, opaque
        public Material litEmissive;      // URP Lit, opaque, _EMISSION on
        public Material litTransparent;   // URP Lit, transparent (alpha blend)
        public Material unlit;            // URP Unlit, opaque
        public Material unlitTransparent; // URP Unlit, transparent
        public Material unlitAdditive;    // URP Unlit, transparent additive (light shafts, glows)
        public Material particles;        // URP Particles/Unlit additive

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        static readonly int Metallic = Shader.PropertyToID("_Metallic");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        public Material Lit(Color c, float smooth = 0.4f, float metal = 0f, Texture tex = null, Vector2? tiling = null)
        {
            var m = new Material(lit);
            m.SetColor(BaseColor, c);
            m.SetFloat(Smoothness, smooth);
            m.SetFloat(Metallic, metal);
            if (tex != null)
            {
                m.SetTexture(BaseMap, tex);
                if (tiling.HasValue) m.SetTextureScale(BaseMap, tiling.Value);
            }
            return m;
        }

        public Material Gold(float smooth = 0.62f) => Lit(Palette.Gold, smooth, 0.9f);

        public Material Emissive(Color baseColor, Color emission, float smooth = 0.5f)
        {
            var m = new Material(litEmissive);
            m.SetColor(BaseColor, baseColor);
            m.SetFloat(Smoothness, smooth);
            m.SetColor(EmissionColor, emission);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return m;
        }

        public Material Transparent(Color c, float smooth = 0.9f)
        {
            var m = new Material(litTransparent);
            m.SetColor(BaseColor, c);
            m.SetFloat(Smoothness, smooth);
            return m;
        }

        public Material Unlit(Color c, Texture tex = null)
        {
            var m = new Material(unlit);
            m.SetColor(BaseColor, c);
            if (tex != null) m.SetTexture(BaseMap, tex);
            return m;
        }

        public Material UnlitFade(Color c, Texture tex = null)
        {
            var m = new Material(unlitTransparent);
            m.SetColor(BaseColor, c);
            if (tex != null) m.SetTexture(BaseMap, tex);
            return m;
        }

        public Material Additive(Color c, Texture tex = null)
        {
            var m = new Material(unlitAdditive);
            m.SetColor(BaseColor, c);
            if (tex != null) m.SetTexture(BaseMap, tex);
            return m;
        }
    }

    /// <summary>The Emerald Strategy Arena colour palette (used by 3D and UI).</summary>
    public static class Palette
    {
        public static readonly Color Emerald = Hex(0x0F5A3C);
        public static readonly Color EmeraldBright = Hex(0x1E8A5A);
        public static readonly Color EmeraldDark = Hex(0x07291D);
        public static readonly Color EmeraldDeep = Hex(0x041A12);
        public static readonly Color Black = Hex(0x0B0B0D);
        public static readonly Color Red = Hex(0x9B1B30);
        public static readonly Color RedBright = Hex(0xC4243F);
        public static readonly Color Navy = Hex(0x1B2A57);
        public static readonly Color Blue = Hex(0x3A6FD8);
        public static readonly Color Ivory = Hex(0xF3EAD3);
        public static readonly Color Gold = Hex(0xC9A54C);
        public static readonly Color GoldLight = Hex(0xE8CF8A);
        public static readonly Color GoldDark = Hex(0x8A6A24);
        public static readonly Color Wood = Hex(0x3A2216);
        public static readonly Color WoodDark = Hex(0x1E110B);
        public static readonly Color Panel = new Color(0.02f, 0.09f, 0.06f, 0.88f);
        public static readonly Color PanelSolid = Hex(0x06231A);
        public static readonly Color Muted = Hex(0xA9BDB2);

        public static Color Hex(int rgb, float a = 1f) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

        public static Color WithAlpha(this Color c, float a) { c.a = a; return c; }
    }
}
