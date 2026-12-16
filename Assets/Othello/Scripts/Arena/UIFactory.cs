// UIFactory.cs - builds the uGUI interface in code with one consistent emerald / black / gold style.
// Layout uses a 1920x1080 reference canvas; Place() takes top-left pixel coordinates.
// Fonts are the Windows system fonts Palatino Linotype (display serif, fallback Georgia),
// Segoe UI (body) and Segoe UI Symbol (icons), loaded with Font.CreateDynamicFontFromOSFont,
// so no font files are copied into the project.
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OthelloArena
{
    public static class UIFactory
    {
        static Font display, body, symbol;
        static Sprite rounded, roundedSmall, outline, outlineThin, circle, gradient, glow, diamond, banner;

        public static Font DisplayFont => display ??= Font.CreateDynamicFontFromOSFont(new[] { "Palatino Linotype", "Book Antiqua", "Georgia", "Times New Roman" }, 64);
        public static Font BodyFont => body ??= Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 32);
        public static Font SymbolFont => symbol ??= Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI Symbol", "Segoe UI Emoji", "Arial Unicode MS" }, 48);

        // ------------------------------------------------------------------ sprites
        static Sprite MakeSprite(int w, int h, Func<int, int, Color> fn, Vector4 border, string name)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = name };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = fn(x, y);
            t.SetPixels(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        static float RoundedAlpha(int x, int y, int size, float r, float aa = 1.2f)
        {
            float cx = Mathf.Clamp(x + 0.5f, r, size - r), cy = Mathf.Clamp(y + 0.5f, r, size - r);
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
            return Mathf.Clamp01((r - d) / aa + 0.5f);
        }

        public static Sprite Rounded => rounded ??= MakeSprite(64, 64, (x, y) => new Color(1, 1, 1, RoundedAlpha(x, y, 64, 14)), new Vector4(20, 20, 20, 20), "rounded");
        public static Sprite RoundedSmall => roundedSmall ??= MakeSprite(32, 32, (x, y) => new Color(1, 1, 1, RoundedAlpha(x, y, 32, 6)), new Vector4(10, 10, 10, 10), "roundedSmall");

        public static Sprite OutlineSprite => outline ??= MakeSprite(64, 64, (x, y) =>
        {
            float outer = RoundedAlpha(x, y, 64, 14), inner = 1f - Mathf.Clamp01(RoundedAlpha(x - 0, y - 0, 64, 14) - 0) ;
            float cx = Mathf.Clamp(x + 0.5f, 14, 50), cy = Mathf.Clamp(y + 0.5f, 14, 50);
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
            float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 11.5f) / 1.6f);
            return new Color(1, 1, 1, Mathf.Min(outer, ring));
        }, new Vector4(20, 20, 20, 20), "outline");

        public static Sprite OutlineThin => outlineThin ??= MakeSprite(32, 32, (x, y) =>
        {
            float cx = Mathf.Clamp(x + 0.5f, 6, 26), cy = Mathf.Clamp(y + 0.5f, 6, 26);
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
            return new Color(1, 1, 1, Mathf.Clamp01(1f - Mathf.Abs(d - 5f) / 1.1f));
        }, new Vector4(10, 10, 10, 10), "outlineThin");

        public static Sprite Circle => circle ??= MakeSprite(64, 64, (x, y) =>
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32, 32));
            return new Color(1, 1, 1, Mathf.Clamp01(31f - d));
        }, Vector4.zero, "circle");

        /// <summary>Vertical gradient: white at top to 55% grey at bottom (tint with Image.color).</summary>
        public static Sprite Gradient => gradient ??= MakeSprite(8, 128, (x, y) =>
        {
            float v = Mathf.Lerp(0.55f, 1f, y / 127f);
            return new Color(v, v, v, 1);
        }, Vector4.zero, "gradient");

        public static Sprite Glow => glow ??= MakeSprite(64, 64, (x, y) =>
        {
            float cx = Mathf.Clamp(x + 0.5f, 22, 42), cy = Mathf.Clamp(y + 0.5f, 22, 42);
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
            float a = Mathf.Clamp01(1f - d / 22f);
            return new Color(1, 1, 1, a * a);
        }, new Vector4(24, 24, 24, 24), "glow");

        public static Sprite Diamond => diamond ??= MakeSprite(32, 32, (x, y) =>
        {
            float d = Mathf.Abs(x + 0.5f - 16) + Mathf.Abs(y + 0.5f - 16);
            return new Color(1, 1, 1, Mathf.Clamp01(15f - d));
        }, Vector4.zero, "diamond");

        /// <summary>Scroll banner: a wide rounded shape with notched ends.</summary>
        public static Sprite Banner => banner ??= MakeSprite(128, 64, (x, y) =>
        {
            float a = RoundedAlpha(Mathf.Clamp(x, 0, 63) + (x > 63 ? 0 : 0), y, 64, 10);
            float notch = Mathf.Abs(y + 0.5f - 32) / 32f;
            float edge = Mathf.Min(x + 0.5f, 128 - x - 0.5f);
            float cut = Mathf.Clamp01(edge - (1 - notch) * 10f);
            return new Color(1, 1, 1, Mathf.Clamp01(cut));
        }, new Vector4(30, 4, 30, 4), "banner");

        // ------------------------------------------------------------------ layout
        public static RectTransform Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        // ------------------------------------------------------------------ elements
        public static Canvas MakeCanvas(string name, Transform parent, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static Image Img(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        /// <summary>Dark emerald panel with a thin gold border.</summary>
        public static RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, float alpha = 0.88f, bool gold = true)
        {
            var bg = Img(parent, name, Rounded, new Color(0.02f, 0.09f, 0.06f, alpha), true);
            Place(bg.rectTransform, x, y, w, h);
            var grad = Img(bg.transform, "Shade", Gradient, new Color(0.08f, 0.32f, 0.21f, 0.25f));
            Stretch(grad.rectTransform, 3, 3, 3, 3);
            if (gold)
            {
                var o = Img(bg.transform, "GoldBorder", OutlineSprite, Palette.Gold);
                Stretch(o.rectTransform);
            }
            return bg.rectTransform;
        }

        /// <summary>Double gold frame (outer thin + inner line) like the reference cards.</summary>
        public static void GoldFrame(Transform parent, float inset = 0)
        {
            var o = Img(parent, "FrameOuter", OutlineSprite, Palette.Gold);
            Stretch(o.rectTransform, inset, inset, inset, inset);
            var i = Img(parent, "FrameInner", OutlineThin, Palette.GoldLight.WithAlpha(0.75f));
            Stretch(i.rectTransform, inset + 7, inset + 7, inset + 7, inset + 7);
            foreach (var (ax, ay) in new[] { (0f, 1f), (1f, 1f), (0f, 0f), (1f, 0f) })
            {
                var d = Img(parent, "Filigree", Diamond, Palette.GoldLight);
                var rt = d.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(ax == 0 ? inset + 7 : -inset - 7, ay == 0 ? inset + 7 : -inset - 7);
                rt.sizeDelta = new Vector2(16, 16);
            }
        }

        public static Text Txt(Transform parent, string name, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft,
                                bool displayFont = false, FontStyle style = FontStyle.Normal)
        {
            var rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = displayFont ? DisplayFont : BodyFont;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            return t;
        }

        public static Text Label(Transform parent, string text, float x, float y, float w, float h, int size, Color color,
                                 TextAnchor align = TextAnchor.MiddleLeft, bool displayFont = false, FontStyle style = FontStyle.Normal)
        {
            var t = Txt(parent, "Text", text, size, color, align, displayFont, style);
            Place(t.rectTransform, x, y, w, h);
            return t;
        }

        public static Text Icon(Transform parent, string glyph, int size, Color color)
        {
            var t = Txt(parent, "Icon", glyph, size, color, TextAnchor.MiddleCenter);
            t.font = SymbolFont;
            return t;
        }

        public static void AddShadow(Graphic g, float dist = 2f, float alpha = 0.7f)
        {
            var s = g.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            s.effectColor = new Color(0, 0, 0, alpha);
            s.effectDistance = new Vector2(dist, -dist);
        }

        public enum ButtonStyle { Dark, Green, Gold, Red, Ghost }

        public static Button Btn(Transform parent, string label, float x, float y, float w, float h, UnityAction onClick,
                                    ButtonStyle style = ButtonStyle.Dark, string icon = null, int fontSize = 26)
        {
            Color bgc, txt;
            switch (style)
            {
                case ButtonStyle.Green: bgc = Palette.Hex(0x1C8A55); txt = Color.white; break;
                case ButtonStyle.Gold: bgc = Palette.Gold; txt = Palette.Hex(0x1B1206); break;
                case ButtonStyle.Red: bgc = Palette.Red; txt = Color.white; break;
                case ButtonStyle.Ghost: bgc = new Color(0.02f, 0.09f, 0.06f, 0.55f); txt = Palette.Ivory; break;
                default: bgc = Palette.Hex(0x0A2A1E); txt = Palette.Ivory; break;
            }
            var img = Img(parent, "Button_" + label, Rounded, bgc, true);
            Place(img.rectTransform, x, y, w, h);
            if (style != ButtonStyle.Gold)
            {
                var sh = Img(img.transform, "Shade", Gradient, new Color(1, 1, 1, 0.18f));
                Stretch(sh.rectTransform, 2, 2, 2, 2);
            }
            var border = Img(img.transform, "Border", OutlineSprite, style == ButtonStyle.Gold ? Palette.GoldDark : Palette.Gold);
            Stretch(border.rectTransform);
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.25f, 1.25f, 1.15f, 1f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);
            cb.colorMultiplier = 1.3f;
            cb.fadeDuration = 0.08f;
            b.colors = cb;
            b.targetGraphic = img;
            b.onClick.AddListener(() => AudioManager.Instance?.Play(Sfx.Click));
            if (onClick != null) b.onClick.AddListener(onClick);
            float textLeft = 0;
            if (!string.IsNullOrEmpty(icon))
            {
                var ic = Icon(img.transform, icon, Mathf.RoundToInt(fontSize * 1.1f), style == ButtonStyle.Gold ? txt : Palette.GoldLight);
                var rt = ic.rectTransform;
                rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 0.5f);
                rt.anchoredPosition = new Vector2(14, 0); rt.sizeDelta = new Vector2(h * 0.9f, 0);
                textLeft = h * 0.55f;
            }
            var t = Txt(img.transform, "Label", label, fontSize, txt, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            Stretch(t.rectTransform, 10 + textLeft, 0, 10, 0);
            var trig = img.gameObject.AddComponent<EventTrigger>();
            var e = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            e.callback.AddListener(_ => { if (b.interactable) AudioManager.Instance?.Play(Sfx.Hover); });
            trig.triggers.Add(e);
            return b;
        }

        public static void SetButtonLabel(Button b, string text)
        {
            var t = b.transform.Find("Label")?.GetComponent<Text>();
            if (t != null) t.text = text;
        }

        public static Slider Sld(Transform parent, float x, float y, float w, float value, UnityAction<float> onChange, float min = 0, float max = 1, bool whole = false)
        {
            var root = Node("Slider", parent);
            Place(root, x, y, w, 30);
            var bg = Img(root, "Track", RoundedSmall, Palette.Hex(0x03150E), true);
            Stretch(bg.rectTransform, 0, 11, 0, 11);
            var fillArea = Node("FillArea", root); Stretch(fillArea, 6, 11, 6, 11);
            var fill = Img(fillArea, "Fill", RoundedSmall, Palette.Gold);
            Stretch(fill.rectTransform);
            var handleArea = Node("HandleArea", root); Stretch(handleArea, 10, 0, 10, 0);
            var handle = Img(handleArea, "Handle", Circle, Palette.GoldLight, true);
            handle.rectTransform.sizeDelta = new Vector2(28, 0);
            var s = root.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.minValue = min; s.maxValue = max; s.wholeNumbers = whole;
            s.value = value;
            if (onChange != null) s.onValueChanged.AddListener(onChange);
            return s;
        }

        public static InputField Field(Transform parent, float x, float y, float w, float h, string value, UnityAction<string> onEnd)
        {
            var img = Img(parent, "Input", Rounded, Palette.Hex(0x03150E), true);
            Place(img.rectTransform, x, y, w, h);
            var border = Img(img.transform, "Border", OutlineSprite, Palette.Gold);
            Stretch(border.rectTransform);
            var t = Txt(img.transform, "Text", value, 28, Palette.Ivory, TextAnchor.MiddleLeft, true);
            t.supportRichText = false;
            Stretch(t.rectTransform, 18, 0, 18, 0);
            var ph = Txt(img.transform, "Placeholder", "Enter your name", 26, Palette.Muted, TextAnchor.MiddleLeft, true, FontStyle.Italic);
            Stretch(ph.rectTransform, 18, 0, 18, 0);
            var f = img.gameObject.AddComponent<InputField>();
            f.textComponent = t;
            f.placeholder = ph;
            f.characterLimit = 20;
            f.text = value;
            f.targetGraphic = img;
            if (onEnd != null) f.onEndEdit.AddListener(onEnd);
            return f;
        }

        /// <summary>Vertical scroll list; returns the content transform (children laid out top-down).</summary>
        public static RectTransform ScrollList(Transform parent, float x, float y, float w, float h, float spacing = 6)
        {
            var root = Img(parent, "Scroll", RoundedSmall, new Color(0, 0, 0, 0.25f), true);
            Place(root.rectTransform, x, y, w, h);
            var viewport = Node("Viewport", root.transform);
            Stretch(viewport, 6, 6, 6, 6);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Node("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = spacing; vl.childControlHeight = false; vl.childControlWidth = true; vl.childForceExpandHeight = false;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = root.gameObject.AddComponent<ScrollRect>();
            sr.viewport = viewport; sr.content = content; sr.horizontal = false; sr.scrollSensitivity = 30;
            sr.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }

        /// <summary>A row of exclusive choice buttons; returns a setter that re-highlights the chosen one.</summary>
        public static Action<int> Choice(Transform parent, float x, float y, float w, float h, string[] labels, int selected, Action<int> onPick, int fontSize = 22)
        {
            var buttons = new Button[labels.Length];
            float bw = (w - (labels.Length - 1) * 8) / labels.Length;
            Action<int> highlight = null;
            for (int i = 0; i < labels.Length; i++)
            {
                int k = i;
                buttons[i] = Btn(parent, labels[i], x + i * (bw + 8), y, bw, h, () => { highlight(k); onPick(k); }, ButtonStyle.Dark, null, fontSize);
            }
            highlight = sel =>
            {
                for (int i = 0; i < buttons.Length; i++)
                {
                    var img = buttons[i].GetComponent<Image>();
                    img.color = i == sel ? Palette.Hex(0x1C8A55) : Palette.Hex(0x0A2A1E);
                    var lbl = buttons[i].transform.Find("Label").GetComponent<Text>();
                    lbl.color = i == sel ? Color.white : Palette.Muted;
                }
            };
            highlight(selected);
            return highlight;
        }

        /// <summary>"OTHELLO 3D" logo with ornament line and subtitle (top-left, as in the reference).</summary>
        public static void Logo(Transform parent, float x, float y, float scale = 1f)
        {
            var title = Label(parent, "OTHELLO 3D", x, y, 520 * scale, 90 * scale, Mathf.RoundToInt(74 * scale), Palette.GoldLight, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            AddShadow(title, 3, 0.8f);
            var grad = title.gameObject.AddComponent<UnityEngine.UI.Outline>();
            grad.effectColor = Palette.GoldDark.WithAlpha(0.8f);
            grad.effectDistance = new Vector2(1, -1);
            var line = Img(parent, "Ornament", RoundedSmall, Palette.Gold);
            Place(line.rectTransform, x + 4, y + 92 * scale, 300 * scale, 3);
            var gem = Img(parent, "OrnamentGem", Diamond, Palette.GoldLight);
            Place(gem.rectTransform, x + 4 + 150 * scale - 9, y + 92 * scale - 8, 18, 18);
            Label(parent, "EMERALD STRATEGY ARENA", x + 4, y + 102 * scale, 520 * scale, 34 * scale, Mathf.RoundToInt(22 * scale), Palette.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
        }

        /// <summary>Ornate black-and-gold scroll banner with a title and subtitle.</summary>
        public static void TitleBanner(Transform parent, string title, string subtitle, float cx, float y, float w = 760)
        {
            var b = Img(parent, "TitleBanner", Banner, Palette.Hex(0x0B0B0D, 0.94f));
            Place(b.rectTransform, cx - w / 2, y, w, 126);
            var g = Img(b.transform, "BannerGold", OutlineSprite, Palette.Gold);
            Stretch(g.rectTransform, 26, 6, 26, 6);
            foreach (float side in new[] { 0f, 1f })
            {
                var d = Img(b.transform, "Scroll", Circle, Palette.Gold);
                var rt = d.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(side, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(side == 0 ? 18 : -18, 0);
                rt.sizeDelta = new Vector2(26, 26);
            }
            var t = Txt(b.transform, "Title", title, 50, Color.white, TextAnchor.MiddleCenter, true);
            Stretch(t.rectTransform, 40, 8, 40, 50);
            AddShadow(t);
            var s = Txt(b.transform, "Subtitle", subtitle, 24, Palette.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Italic);
            Stretch(s.rectTransform, 40, 74, 40, 12);
        }

        public static string Esc(string s) => s.Replace("<", "‹").Replace(">", "›");
    }
}
