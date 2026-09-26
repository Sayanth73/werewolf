using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Werewolf.Multiplayer
{
    public enum UiTextRole { Caption, Body, Section, Title }
    // Shared UGUI presentation: restrained materials and interruptible motion.
    // No role or permission information belongs in this helper.
    public static class UiStyle
    {
        public static readonly Color Charcoal = Hex("171B1E");
        public static readonly Color Slate = Hex("293136");
        public static readonly Color Amber = Hex("E4AD59");
        public static readonly Color Ivory = Hex("F6F0E4");
        public static readonly Color Muted = Hex("CBD3D0");
        public static readonly Color Error = Hex("E48777");
        static Font font;
        static string fontFamily;
        public static string FontFamily { get { _ = Font; return fontFamily; } }
        static Sprite rounded;
        public static Font Font => font != null ? font : (font = ResolveFont());
        static Font ResolveFont()
        {
            try
            {
                var installed = Font.GetOSInstalledFontNames();
                var mac = Application.platform == RuntimePlatform.OSXEditor ||
                    Application.platform == RuntimePlatform.OSXPlayer;
                var preferred = mac ? new[] { "SF Pro Text", "SF Pro", "Helvetica Neue", "Helvetica", "Arial", "Arial Unicode MS" } :
                    new[] { "Segoe UI", "Arial", "Helvetica Neue", "Liberation Sans" };
                var available = new List<string>();
                foreach (var family in preferred)
                    foreach (var actual in installed)
                        if (string.Equals(actual, family, StringComparison.OrdinalIgnoreCase))
                        { available.Add(actual); break; }
                if (available.Count > 0)
                {
                    var selected = Font.CreateDynamicFontFromOSFont(available.ToArray(), 16);
                    if (selected != null)
                    {
                        selected.RequestCharactersInTexture("éèàùçœÉÀ’…", 16);
                        const string french = "éèàùçœÉÀ’…";
                        var complete = true;
                        foreach (var glyph in french) if (!selected.HasCharacter(glyph)) complete = false;
                        if (complete) { fontFamily = available[0]; return selected; }
                        UnityEngine.Object.Destroy(selected);
                    }
                }
            }
            catch (Exception) { /* Keep a readable Unity fallback if system font lookup fails. */ }
            fontFamily = "LegacyRuntime.ttf";
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        static Color Hex(string value)
        { ColorUtility.TryParseHtmlString("#" + value, out var color); return color; }
        public static Color Panel(bool highContrast)
        { var color = Charcoal; color.a = highContrast ? 1f : .97f; return color; }

        public static void Surface(Image image, Color color, bool shadow = false)
        {
            if (image == null) return;
            image.sprite = Rounded; image.type = Image.Type.Sliced; image.color = color;
            if (shadow)
            {
                var depth = image.GetComponent<Shadow>();
                if (depth == null) depth = image.gameObject.AddComponent<Shadow>();
                depth.effectColor = new Color(0, 0, 0, .18f);
                depth.effectDistance = new Vector2(0, -4); depth.useGraphicAlpha = true;
            }
        }

        // Original procedural geometry generated once; no external raster asset.
        static Sprite Rounded
        {
            get
            {
                if (rounded != null) return rounded;
                const int size = 64;
                const float radius = 16;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { name = "UI rounded surface", filterMode = FilterMode.Bilinear,
                  wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var pixels = new Color32[size * size];
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var qx = Mathf.Max(Mathf.Abs(x + .5f - size * .5f) - (size * .5f - radius), 0);
                    var qy = Mathf.Max(Mathf.Abs(y + .5f - size * .5f) - (size * .5f - radius), 0);
                    var alpha = Mathf.Clamp01(radius - Mathf.Sqrt(qx * qx + qy * qy) + .5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255));
                }
                texture.SetPixels32(pixels); texture.Apply(false, true);
                rounded = Sprite.Create(texture, new Rect(0, 0, size, size),
                    new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect,
                    new Vector4(radius, radius, radius, radius));
                rounded.name = "UI rounded surface"; rounded.hideFlags = HideFlags.HideAndDontSave;
                return rounded;
            }
        }

        public static void Text(Text text, int size, bool bold = false,
            TextAnchor align = TextAnchor.MiddleLeft, Color? color = null,
            UiTextRole role = UiTextRole.Body)
        {
            text.font = Font; text.fontSize = size;
            text.fontStyle = bold || role == UiTextRole.Title || role == UiTextRole.Section ?
                FontStyle.Bold : FontStyle.Normal;
            text.alignment = align; text.color = color ?? Ivory;
            text.lineSpacing = role == UiTextRole.Title ? 1.05f : role == UiTextRole.Section ? 1.12f :
                role == UiTextRole.Caption ? 1.4f : 1.3f;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = false; text.raycastTarget = false;
        }

        public static float Motion(float current, float target, ref float velocity,
            bool reduceMotion, float response = .28f)
        {
            if (reduceMotion) { velocity = 0; return target; }
            // Settle exactly so a dismissed canvas can release its render/input lifecycle.
            if (Mathf.Abs(current - target) < .001f && Mathf.Abs(velocity) < .01f)
            { velocity = 0; return target; }
            return Mathf.SmoothDamp(current, target, ref velocity,
                response, Mathf.Infinity, Time.unscaledDeltaTime);
        }
    }
}
