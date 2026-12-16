// ProceduralTextures.cs - textures generated in code (marble, wood, felt, glow, gradients),
// so the arena needs no downloaded texture files.
using UnityEngine;

namespace OthelloArena
{
    public static class ProceduralTextures
    {
        static Texture2D marble, marbleDark, wood, felt, glow, shaft, softCircle;

        static float Fbm(float x, float y, int oct = 5)
        {
            float v = 0, a = 0.5f, f = 1;
            for (int i = 0; i < oct; i++) { v += a * Mathf.PerlinNoise(x * f + 31.7f * i, y * f + 17.3f * i); f *= 2; a *= 0.5f; }
            return v;
        }

        static Texture2D Make(int size, System.Func<float, float, Color> fn, bool mip = true, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, mip) { wrapMode = wrap, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = fn((float)x / size, (float)y / size);
            t.SetPixels(px);
            t.Apply(mip);
            return t;
        }

        /// <summary>Green marble with ivory/gold veins (tileable enough for a floor).</summary>
        public static Texture2D Marble => marble ??= Make(512, (u, v) =>
        {
            float n = Fbm(u * 4f, v * 4f);
            float vein = Mathf.Abs(Mathf.Sin((u * 6f + v * 3f + n * 5f) * Mathf.PI));
            vein = Mathf.Pow(1f - vein, 14f);
            Color baseC = Color.Lerp(Palette.Hex(0x0C3F2B), Palette.Hex(0x1A6545), n);
            return Color.Lerp(baseC, Palette.Hex(0xD9D2B0), vein * 0.75f);
        });

        public static Texture2D MarbleDark => marbleDark ??= Make(256, (u, v) =>
        {
            float n = Fbm(u * 3f, v * 6f);
            float vein = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin((v * 5f + n * 4f) * Mathf.PI)), 18f);
            return Color.Lerp(Color.Lerp(Palette.Hex(0x06261A), Palette.Hex(0x0F4A33), n), Palette.Hex(0xBFA76A), vein * 0.6f);
        });

        public static Texture2D Wood => wood ??= Make(512, (u, v) =>
        {
            float n = Fbm(u * 2f, v * 18f, 4);
            float ring = Mathf.Sin((v * 40f + n * 6f) * Mathf.PI) * 0.5f + 0.5f;
            return Color.Lerp(Palette.Hex(0x23140C), Palette.Hex(0x4A2C1A), ring * 0.6f + n * 0.4f);
        });

        public static Texture2D Felt => felt ??= Make(256, (u, v) =>
        {
            float n = Fbm(u * 30f, v * 30f, 3);
            return Color.Lerp(Palette.Hex(0x0E6142), Palette.Hex(0x15784F), n);
        });

        /// <summary>Soft radial glow (white centre to transparent).</summary>
        public static Texture2D Glow => glow ??= Make(128, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            float a = Mathf.Clamp01(1f - d);
            return new Color(1, 1, 1, a * a);
        }, false, TextureWrapMode.Clamp);

        public static Texture2D SoftCircle => softCircle ??= Make(64, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            return new Color(1, 1, 1, Mathf.Clamp01((1f - d) * 3f));
        }, false, TextureWrapMode.Clamp);

        /// <summary>Vertical light-shaft gradient (bright top, fading bottom and sides).</summary>
        public static Texture2D Shaft => shaft ??= Make(128, (u, v) =>
        {
            float side = Mathf.Sin(u * Mathf.PI);
            float a = side * side * Mathf.SmoothStep(0f, 1f, v);
            return new Color(1, 1, 1, a);
        }, false, TextureWrapMode.Clamp);
    }
}
