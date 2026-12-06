using UnityEngine;

namespace LiveTuningHUD.UI
{
    /// <summary>
    /// Dedicated Rally Strut & Suspension Setup Guide window for My Summer Car.
    /// Provides concrete screw click presets (36 clicks total range) for Gravel Rally,
    /// Keyboard driving, and Highway tarmac grip, with feel-based handling diagnostics.
    /// </summary>
    public class StrutGuideWindow
    {
        public bool IsOpen;
        public Rect WindowRect = new Rect(20, 20, 440, 620);
        private bool initializedPos;
        private Vector2 scrollPos;

        private GUIStyle wrappedLabel;
        private GUIStyle wrappedMuted;

        public void Draw()
        {
            if (!IsOpen) return;
            TuningUITheme.EnsureInitialized();
            EnsureLocalStyles();

            if (!initializedPos)
            {
                WindowRect.height = Mathf.Clamp(Screen.height - 60f, 480f, 660f);
                WindowRect.x = 20f;
                WindowRect.y = 20f;
                initializedPos = true;
            }

            WindowRect.x = Mathf.Clamp(WindowRect.x, 0, Mathf.Max(0, Screen.width - WindowRect.width));
            WindowRect.y = Mathf.Clamp(WindowRect.y, 0, Mathf.Max(0, Screen.height - WindowRect.height));

            WindowRect = GUI.Window(
                9413,
                WindowRect,
                DrawContent,
                "Rally Strut & Suspension Guide",
                TuningUITheme.HudWindowStyle);
        }

        private void EnsureLocalStyles()
        {
            if (wrappedLabel == null || wrappedLabel.normal.textColor != TuningUITheme.LabelStyle.normal.textColor)
            {
                wrappedLabel = new GUIStyle(TuningUITheme.LabelStyle);
                wrappedLabel.wordWrap = true;

                wrappedMuted = new GUIStyle(TuningUITheme.MutedLabelStyle);
                wrappedMuted.wordWrap = true;
            }
        }

        private void DrawContent(int id)
        {
            scrollPos = GUILayout.BeginScrollView(scrollPos, GUILayout.ExpandHeight(true));

            GUILayout.BeginVertical(TuningUITheme.PanelStyle);
            GUILayout.Label("Screw Basics (36 Clicks Total Range)", TuningUITheme.HeaderStyle);
            GUILayout.Label("Red Screw = Rebound (controls how fast the shock extends back out).", wrappedLabel);
            GUILayout.Label("Blue Screw = Bump (controls how fast the shock compresses on hits).", wrappedLabel);
            GUILayout.Label("Clockwise = Stiffer  |  Counter-clockwise = Softer.", wrappedMuted);
            GUILayout.EndVertical();

            GUILayout.BeginVertical(TuningUITheme.PanelStyle);
            GUILayout.Label("Recommended Setups (From Full Clockwise)", TuningUITheme.HeaderStyle);

            GUILayout.Label("1. Gravel / Rally Speedrun (Balanced & Fast)", TuningUITheme.SubHeaderStyle);
            GUILayout.Label("Front: Red Max (0 back) | Blue Max - 3 clicks", wrappedLabel);
            GUILayout.Label("Rear:  Red Max - 2 clicks | Blue Max - 5 clicks", wrappedLabel);
            GUILayout.Label("Best overall control over jumps and crests without sudden rear snap oversteer.", wrappedMuted);
            GUILayout.Space(4);

            GUILayout.Label("2. Keyboard / Aggressive Driving", TuningUITheme.SubHeaderStyle);
            GUILayout.Label("Front & Rear: Max Red + Blue, then back ALL off 3 to 5 clicks.", wrappedLabel);
            GUILayout.Label("Predictable chassis roll and stability when tapping A/D on dirt.", wrappedMuted);
            GUILayout.Space(4);

            GUILayout.Label("3. Highway / Tarmac Grip", TuningUITheme.SubHeaderStyle);
            GUILayout.Label("Front & Rear: Max Red + Blue, back off 1 to 2 clicks.", wrappedLabel);
            GUILayout.Label("Sharp turn-in and minimal squat/dive on smooth asphalt.", wrappedMuted);
            GUILayout.EndVertical();

            GUILayout.BeginVertical(TuningUITheme.PanelStyle);
            GUILayout.Label("How To Feel If Your Setup Is Good", TuningUITheme.HeaderStyle);

            GUILayout.Label("Car bottoms out or sparks on jump landings:", TuningUITheme.SubHeaderStyle);
            GUILayout.Label("-> Bump (Blue) is too soft. Turn Blue 2-3 clicks clockwise.", wrappedMuted);

            GUILayout.Label("Car bounces repeatedly after landing a jump:", TuningUITheme.SubHeaderStyle);
            GUILayout.Label("-> Rebound (Red) is too soft. Turn Red 2-3 clicks clockwise.", wrappedMuted);

            GUILayout.Label("Tires skip or chatter over washboard dirt bumps:", TuningUITheme.SubHeaderStyle);
            GUILayout.Label("-> Rebound (Red) is too stiff (packing). Back Red off 2-3 clicks.", wrappedMuted);

            GUILayout.Label("Front gets deflected sideways by small rocks/ruts:", TuningUITheme.SubHeaderStyle);
            GUILayout.Label("-> Front Bump (Blue) is too stiff. Back Front Blue off 2-3 clicks.", wrappedMuted);

            GUILayout.Label("Rear snaps out mid-corner or on landing:", TuningUITheme.SubHeaderStyle);
            GUILayout.Label("-> Keep Rear Bump 2-3 clicks softer than Front, and keep Rebound slightly tighter than Bump.", wrappedMuted);
            GUILayout.EndVertical();

            GUILayout.EndScrollView();

            if (GUILayout.Button("Close Guide", TuningUITheme.ButtonStyle))
                IsOpen = false;

            GUI.DragWindow(new Rect(0, 0, 10000, 24));
        }
    }
}
