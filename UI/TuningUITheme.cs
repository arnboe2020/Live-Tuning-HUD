using UnityEngine;

namespace LiveTuningHUD.UI
{
    /// <summary>
    /// Signature Crimson Red & Obsidian Black IMGUI theme for Live Tuning HUD.
    /// Caches all Texture2D and GUIStyle instances once to prevent GC allocations per frame.
    /// </summary>
    public static class TuningUITheme
    {
        private static bool initialized;

        // Core Palette: Obsidian Black + Crimson Red (#DC143C)
        public static readonly Color BlackBg = new Color(0.055f, 0.055f, 0.075f, 0.96f);
        public static readonly Color PanelBg = new Color(0.090f, 0.090f, 0.115f, 0.95f);
        public static readonly Color SubPanelBg = new Color(0.125f, 0.105f, 0.125f, 0.95f);
        public static readonly Color CrimsonPrimary = new Color(0.863f, 0.078f, 0.235f, 1.0f);   // #DC143C
        public static readonly Color CrimsonDark = new Color(0.450f, 0.045f, 0.120f, 0.96f);
        public static readonly Color CrimsonHover = new Color(0.680f, 0.070f, 0.190f, 0.98f);
        public static readonly Color CrimsonMuted = new Color(0.260f, 0.050f, 0.090f, 0.95f);
        public static readonly Color BorderCrimson = new Color(0.750f, 0.100f, 0.220f, 0.90f);

        public static readonly Color TextPrimary = new Color(0.95f, 0.95f, 0.97f, 1.0f);
        public static readonly Color TextMuted = new Color(0.66f, 0.66f, 0.72f, 1.0f);
        public static readonly Color TextGood = new Color(0.30f, 0.88f, 0.48f, 1.0f);   // Bright green for in-target
        public static readonly Color TextWarn = new Color(1.00f, 0.32f, 0.38f, 1.0f);   // Crimson alert for out-of-spec

        // Textures
        private static Texture2D texWindowBg;
        private static Texture2D texPanelBg;
        private static Texture2D texButtonNormal;
        private static Texture2D texButtonHover;
        private static Texture2D texButtonActive;
        private static Texture2D texButtonAccent;
        private static Texture2D texDivider;

        // Styles
        public static GUIStyle HudWindowStyle { get; private set; }
        public static GUIStyle PanelStyle { get; private set; }
        public static GUIStyle HeaderStyle { get; private set; }
        public static GUIStyle SubHeaderStyle { get; private set; }
        public static GUIStyle LabelStyle { get; private set; }
        public static GUIStyle MutedLabelStyle { get; private set; }
        public static GUIStyle ValueStyle { get; private set; }
        public static GUIStyle ValueGoodStyle { get; private set; }
        public static GUIStyle ValueWarnStyle { get; private set; }
        public static GUIStyle ButtonStyle { get; private set; }
        public static GUIStyle ActiveButtonStyle { get; private set; }
        public static GUIStyle DividerStyle { get; private set; }

        public static void EnsureInitialized()
        {
            if (initialized && texWindowBg != null)
                return;

            texWindowBg = MakeBorderedTex(BlackBg, BorderCrimson);
            texPanelBg = MakeBorderedTex(PanelBg, new Color(0.45f, 0.07f, 0.14f, 0.75f));
            texButtonNormal = MakeBorderedTex(SubPanelBg, new Color(0.50f, 0.08f, 0.16f, 0.80f));
            texButtonHover = MakeBorderedTex(CrimsonHover, CrimsonPrimary);
            texButtonActive = MakeBorderedTex(CrimsonPrimary, TextPrimary);
            texButtonAccent = MakeBorderedTex(CrimsonDark, CrimsonPrimary);
            texDivider = MakeSolidTex(CrimsonPrimary);

            // F9 HUD Window Style
            HudWindowStyle = new GUIStyle(GUI.skin.window);
            HudWindowStyle.normal.background = texWindowBg;
            HudWindowStyle.onNormal.background = texWindowBg;
            HudWindowStyle.focused.background = texWindowBg;
            HudWindowStyle.onFocused.background = texWindowBg;
            HudWindowStyle.normal.textColor = CrimsonPrimary;
            HudWindowStyle.onNormal.textColor = CrimsonPrimary;
            HudWindowStyle.fontStyle = FontStyle.Bold;
            HudWindowStyle.fontSize = 13;
            HudWindowStyle.padding = new RectOffset(10, 10, 24, 10);

            // Panel Style
            PanelStyle = new GUIStyle(GUI.skin.box);
            PanelStyle.normal.background = texPanelBg;
            PanelStyle.padding = new RectOffset(8, 8, 6, 6);
            PanelStyle.margin = new RectOffset(2, 2, 4, 4);

            // Headers & Labels
            HeaderStyle = new GUIStyle(GUI.skin.label);
            HeaderStyle.normal.textColor = CrimsonPrimary;
            HeaderStyle.fontStyle = FontStyle.Bold;
            HeaderStyle.fontSize = 13;
            HeaderStyle.margin = new RectOffset(2, 2, 2, 4);

            SubHeaderStyle = new GUIStyle(GUI.skin.label);
            SubHeaderStyle.normal.textColor = new Color(0.95f, 0.45f, 0.52f, 1.0f);
            SubHeaderStyle.fontStyle = FontStyle.Bold;
            SubHeaderStyle.fontSize = 11;

            LabelStyle = new GUIStyle(GUI.skin.label);
            LabelStyle.normal.textColor = TextPrimary;
            LabelStyle.fontSize = 12;

            MutedLabelStyle = new GUIStyle(GUI.skin.label);
            MutedLabelStyle.normal.textColor = TextMuted;
            MutedLabelStyle.fontSize = 11;

            ValueStyle = new GUIStyle(GUI.skin.label);
            ValueStyle.normal.textColor = TextPrimary;
            ValueStyle.alignment = TextAnchor.MiddleRight;
            ValueStyle.fontStyle = FontStyle.Bold;
            ValueStyle.fontSize = 12;

            ValueGoodStyle = new GUIStyle(ValueStyle);
            ValueGoodStyle.normal.textColor = TextGood;

            ValueWarnStyle = new GUIStyle(ValueStyle);
            ValueWarnStyle.normal.textColor = TextWarn;

            // Buttons
            ButtonStyle = new GUIStyle(GUI.skin.button);
            ButtonStyle.normal.background = texButtonNormal;
            ButtonStyle.hover.background = texButtonHover;
            ButtonStyle.active.background = texButtonActive;
            ButtonStyle.normal.textColor = TextPrimary;
            ButtonStyle.hover.textColor = Color.white;
            ButtonStyle.active.textColor = Color.white;
            ButtonStyle.fontStyle = FontStyle.Bold;
            ButtonStyle.richText = true;
            ButtonStyle.alignment = TextAnchor.MiddleCenter;
            ButtonStyle.padding = new RectOffset(6, 6, 5, 5);
            ButtonStyle.margin = new RectOffset(2, 2, 2, 2);

            ActiveButtonStyle = new GUIStyle(ButtonStyle);
            ActiveButtonStyle.normal.background = texButtonAccent;
            ActiveButtonStyle.normal.textColor = Color.white;

            DividerStyle = new GUIStyle(GUI.skin.box);
            DividerStyle.normal.background = texDivider;
            DividerStyle.fixedHeight = 2f;
            DividerStyle.margin = new RectOffset(4, 4, 4, 6);

            initialized = true;
        }

        public static void DrawReadoutRow(string label, string value)
        {
            DrawReadoutRow(label, value, ValueStyle);
        }

        public static void DrawReadoutRow(string label, string value, GUIStyle valueStyle)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, LabelStyle, GUILayout.ExpandWidth(true));
            GUILayout.Label(value, valueStyle ?? ValueStyle);
            GUILayout.EndHorizontal();
        }

        private static Texture2D MakeSolidTex(Color color)
        {
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }

        private static Texture2D MakeBorderedTex(Color fill, Color border)
        {
            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                    pixels[y * size + x] = isBorder ? border : fill;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }
    }
}
