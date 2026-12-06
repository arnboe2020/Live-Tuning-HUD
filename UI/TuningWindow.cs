using System;
using System.Globalization;
using LiveTuningHUD.Features;
using LiveTuningHUD.Models;
using UnityEngine;

namespace LiveTuningHUD.UI
{
    /// <summary>
    /// Read-only F9 Live Tuning Monitor HUD for My Summer Car.
    /// Provides live Satsuma telemetry, individual valve lash OK indicators,
    /// carburetor AFR targets, distributor spark angle guidance (NA vs NOS),
    /// battery voltage/dead warning, final drive top speed estimates,
    /// direct mode switching, 1-click Strut Guide access, and cursor unlock for menu moving.
    /// </summary>
    public class TuningWindow
    {
        public bool IsOpen;
        public Rect WindowRect = new Rect(Screen.width - 480, 20, 460, 780);
        private bool initializedPos;
        private Vector2 hudScroll;

        private GUIStyle mutedRightStyle;
        private GUIStyle wrappedLabelStyle;
        private GUIStyle wrappedMutedStyle;

        public void Draw(VehicleTuningManager tuning, StrutGuideWindow strutGuide = null, bool isCursorUnlocked = false, Action onToggleMoveMenu = null)
        {
            if (!IsOpen) return;
            TuningUITheme.EnsureInitialized();
            EnsureLocalStyles();

            if (!initializedPos)
            {
                WindowRect.height = Mathf.Clamp(Screen.height - 40f, 540f, 800f);
                WindowRect.x = Mathf.Max(20f, Screen.width - WindowRect.width - 20f);
                WindowRect.y = 20f;
                initializedPos = true;
            }

            WindowRect.height = Mathf.Clamp(WindowRect.height, 440f, Mathf.Max(440f, Screen.height - 24f));
            WindowRect.x = Mathf.Clamp(WindowRect.x, 0, Mathf.Max(0, Screen.width - WindowRect.width));
            WindowRect.y = Mathf.Clamp(WindowRect.y, 0, Mathf.Max(0, Screen.height - WindowRect.height));

            string title = isCursorUnlocked
                ? "Live Tuning Monitor [F9] - MOVE MODE (Drag to Reposition)"
                : "Live Tuning Monitor [F9] (Read-Only)";

            WindowRect = GUI.Window(
                9412,
                WindowRect,
                delegate(int id) { DrawReadOnlyHud(tuning, strutGuide, isCursorUnlocked, onToggleMoveMenu); },
                title,
                TuningUITheme.HudWindowStyle
            );
        }

        private void EnsureLocalStyles()
        {
            if (mutedRightStyle == null || mutedRightStyle.normal.textColor != TuningUITheme.MutedLabelStyle.normal.textColor)
            {
                mutedRightStyle = new GUIStyle(TuningUITheme.MutedLabelStyle);
                mutedRightStyle.alignment = TextAnchor.MiddleRight;

                wrappedLabelStyle = new GUIStyle(TuningUITheme.LabelStyle);
                wrappedLabelStyle.wordWrap = true;

                wrappedMutedStyle = new GUIStyle(TuningUITheme.MutedLabelStyle);
                wrappedMutedStyle.wordWrap = true;
            }
        }

        private void DrawReadOnlyHud(VehicleTuningManager tuning, StrutGuideWindow strutGuide, bool isCursorUnlocked, Action onToggleMoveMenu)
        {
            LiveTuningReadout r = tuning.Readout;
            CultureInfo inv = CultureInfo.InvariantCulture;

            if (!r.VehicleFound)
            {
                GUILayout.BeginVertical(TuningUITheme.PanelStyle);
                GUILayout.Label("Target vehicle not bound: " + r.VehicleName, TuningUITheme.ValueWarnStyle);
                GUILayout.Label("Waiting to detect Satsuma in scene...", wrappedMutedStyle);
                if (GUILayout.Button("Force Re-Bind Satsuma", TuningUITheme.ButtonStyle))
                {
                    tuning.Initialize();
                }
                GUILayout.EndVertical();
                GUI.DragWindow(new Rect(0, 0, 10000, 24));
                return;
            }

            bool isInspection = tuning.GoalMode == TuningGoalMode.Inspection;

            // TOP ACTION BAR: Mode Switcher + Strut Guide Button
            GUILayout.BeginHorizontal(TuningUITheme.PanelStyle);

            // 1. Switch Mode Button (Inspection vs Race/Power)
            string modeLabel = isInspection ? "<color=#4CE07B>Mode: Inspection</color>" : "<color=#FF5260>Mode: Race / Power</color>";
            if (GUILayout.Button(modeLabel, TuningUITheme.ButtonStyle, GUILayout.Height(24)))
            {
                tuning.ToggleGoalMode();
            }

            // 2. Open Strut Guide Button (always accessible)
            if (strutGuide != null)
            {
                string strutBtnText = strutGuide.IsOpen ? "<color=#FF7082>Hide Strut Guide</color>" : "Open Strut Guide [F10]";
                if (GUILayout.Button(strutBtnText, strutGuide.IsOpen ? TuningUITheme.ActiveButtonStyle : TuningUITheme.ButtonStyle, GUILayout.Height(24)))
                {
                    strutGuide.IsOpen = !strutGuide.IsOpen;
                }
            }

            GUILayout.EndHorizontal();

            // MOVE MENU / CURSOR UNLOCK BUTTON BAR
            GUILayout.BeginHorizontal(TuningUITheme.PanelStyle);
            string moveBtnText = isCursorUnlocked
                ? "<color=#4CE07B><b>Move Mode Active</b> (Drag Title Bar)</color>"
                : "Move Menu [LeftAlt] (Unlock Cursor)";
            if (GUILayout.Button(moveBtnText, isCursorUnlocked ? TuningUITheme.ActiveButtonStyle : TuningUITheme.ButtonStyle))
            {
                if (onToggleMoveMenu != null)
                    onToggleMoveMenu();
            }
            GUILayout.EndHorizontal();

            hudScroll = GUILayout.BeginScrollView(hudScroll, GUILayout.ExpandHeight(true));

            // Drivetrain & Telemetry
            GUILayout.BeginVertical(TuningUITheme.PanelStyle);
            GUILayout.Label(r.VehicleName.Split('(')[0] + " - Live Telemetry", TuningUITheme.HeaderStyle);
            TuningUITheme.DrawReadoutRow("Speed / Gear", string.Format(inv, "{0:F0} km/h  |  Gear {1}", r.SpeedKmh, r.Gear));
            TuningUITheme.DrawReadoutRow("Engine RPM", string.Format(inv, "{0:F0} RPM", r.Rpm));
            TuningUITheme.DrawReadoutRow("Final Drive Ratio", r.FinalDriveRatio > 0.01f ? string.Format(inv, "{0:F3}:1", r.FinalDriveRatio) : "N/A");

            string topSpeedText = "N/A";
            if (r.FinalDriveRatio > 0.01f)
            {
                float kmhPer1000Rpm = 109.2f / r.FinalDriveRatio;
                float minTop = kmhPer1000Rpm * 6.7f;
                float maxTop = kmhPer1000Rpm * 7.1f;
                topSpeedText = string.Format(inv, "~{0:F0} - {1:F0} km/h", minTop, maxTop);
            }
            TuningUITheme.DrawReadoutRow("Est. Top Speed (4th)", topSpeedText);

            // Engine Temp (Green when 75-105 C)
            bool tempGood = r.EngineTemp >= 75f && r.EngineTemp <= 105f;
            bool tempHot = r.EngineTemp > 105f;
            GUIStyle tempStyle = tempGood ? TuningUITheme.ValueGoodStyle : (tempHot ? TuningUITheme.ValueWarnStyle : TuningUITheme.ValueStyle);
            string tempText = tempGood
                ? string.Format(inv, "{0:F0} C (OK 75-105)", r.EngineTemp)
                : (tempHot ? string.Format(inv, "{0:F0} C (HOT!)", r.EngineTemp) : string.Format(inv, "{0:F0} C (Target 75-105)", r.EngineTemp));
            TuningUITheme.DrawReadoutRow("Engine Temp", tempText, tempStyle);

            // Oil Pressure (Green when 2.0-6.0 bar)
            bool oilGood = r.OilPressure >= 2.0f && r.OilPressure <= 6.0f;
            bool oilWarn = (r.Rpm > 300f && r.OilPressure < 1.5f) || r.OilPressure > 6.5f;
            GUIStyle oilStyle = oilGood ? TuningUITheme.ValueGoodStyle : (oilWarn ? TuningUITheme.ValueWarnStyle : TuningUITheme.ValueStyle);
            string oilText = oilGood
                ? string.Format(inv, "{0:F1} bar (OK 2.0-6.0)", r.OilPressure)
                : (oilWarn ? string.Format(inv, "{0:F1} bar (CHECK!)", r.OilPressure) : string.Format(inv, "{0:F1} bar (Target 2-6)", r.OilPressure));
            TuningUITheme.DrawReadoutRow("Oil Pressure", oilText, oilStyle);

            // Battery: strictly Volts or DEAD
            if (!r.HasBatteryData)
            {
                TuningUITheme.DrawReadoutRow("Battery", "Not detected", TuningUITheme.MutedLabelStyle);
            }
            else if (float.IsNaN(r.BatteryCharge) || r.BatteryDeadFlag || r.BatteryCharge <= 0.1f)
            {
                TuningUITheme.DrawReadoutRow("Battery", "DEAD", TuningUITheme.ValueWarnStyle);
            }
            else
            {
                bool battOk = r.BatteryCharge >= 11.5f;
                TuningUITheme.DrawReadoutRow(
                    "Battery",
                    string.Format(inv, "{0:F1} V", r.BatteryCharge),
                    battOk ? TuningUITheme.ValueGoodStyle : TuningUITheme.ValueWarnStyle);
            }
            GUILayout.EndVertical();

            // Engine Timing & Fueling
            GUILayout.BeginVertical(TuningUITheme.PanelStyle);
            GUILayout.Label("Engine Timing & Fueling", TuningUITheme.HeaderStyle);

            if (r.HasCamshaftData)
            {
                bool camOk = Mathf.Abs(r.CamshaftAngleDeg) <= 0.6f;
                TuningUITheme.DrawReadoutRow(
                    "Camshaft Gear",
                    camOk ? "ALIGNED (OK)" : "MISALIGNED (Align)",
                    camOk ? TuningUITheme.ValueGoodStyle : TuningUITheme.ValueWarnStyle);
            }
            else
            {
                TuningUITheme.DrawReadoutRow("Camshaft Gear", "Not detected", TuningUITheme.MutedLabelStyle);
            }

            if (r.HasDistributorData)
            {
                bool inBaseRange = r.DistributorAngleDeg >= 13.0f && r.DistributorAngleDeg <= 15.0f;
                bool inNosRange = !isInspection && r.DistributorAngleDeg >= 11.0f && r.DistributorAngleDeg <= 13.0f;
                bool distGood = inBaseRange || inNosRange;
                string distTarget;
                if (isInspection)
                {
                    distTarget = "Target 13-15 deg";
                }
                else if (r.DistributorAngleDeg >= 11.0f && r.DistributorAngleDeg <= 11.9f)
                {
                    distTarget = "NOS 1000+ PSI";
                }
                else if (r.DistributorAngleDeg > 11.9f && r.DistributorAngleDeg <= 13.0f)
                {
                    distTarget = "NOS ~750 PSI";
                }
                else
                {
                    distTarget = "NA 14.8-15 / NOS 11-13";
                }
                TuningUITheme.DrawReadoutRow(
                    "Distributor Timing",
                    string.Format(inv, "{0:F1} deg ({1})", r.DistributorAngleDeg, distTarget),
                    distGood ? TuningUITheme.ValueGoodStyle : TuningUITheme.ValueWarnStyle);
            }
            else
            {
                TuningUITheme.DrawReadoutRow("Distributor Timing", "Not detected", TuningUITheme.MutedLabelStyle);
            }

            if (r.HasCarburetorData)
            {
                bool afrGood = isInspection
                    ? (r.CarburetorAfr >= 14.1f && r.CarburetorAfr <= 15.8f)
                    : (r.CarburetorAfr >= 12.9f && r.CarburetorAfr <= 13.4f);
                string afrTarget = isInspection ? "Target 14.7-15.0" : "Target 13.1";
                TuningUITheme.DrawReadoutRow(
                    "Carburetor AFR",
                    string.Format(inv, "{0:F2}:1 ({1})", r.CarburetorAfr, afrTarget),
                    afrGood ? TuningUITheme.ValueGoodStyle : TuningUITheme.ValueWarnStyle);
            }
            else
            {
                TuningUITheme.DrawReadoutRow("Carburetor AFR", "Not detected", TuningUITheme.MutedLabelStyle);
            }

            if (r.HasAlternatorBeltData)
            {
                bool beltGood = r.AlternatorBeltTension >= 6.5f && r.AlternatorBeltTension <= 7.5f;
                string beltState = beltGood
                    ? "OK (2 ticks loose)"
                    : (r.AlternatorBeltTension < 6.5f ? "Too Loose" : "Too Tight (2 back)");
                TuningUITheme.DrawReadoutRow(
                    "Alternator Belt",
                    string.Format(inv, "{0:F1} ({1})", r.AlternatorBeltTension, beltState),
                    beltGood ? TuningUITheme.ValueGoodStyle : TuningUITheme.ValueWarnStyle);
            }
            else
            {
                TuningUITheme.DrawReadoutRow("Alternator Belt", "Not detected", TuningUITheme.MutedLabelStyle);
            }
            GUILayout.EndVertical();

            // Rocker Shaft Valves (Intake & Exhaust)
            GUILayout.BeginVertical(TuningUITheme.PanelStyle);
            GUILayout.Label("Rocker Shaft Valves (Intake / Exhaust)", TuningUITheme.HeaderStyle);
            if (r.HasRockerData)
            {
                DrawValveRow("Intake 1 - 4", r.IntakeValves, 7.0f, 8.5f, inv);
                DrawValvePerfectRow("  Target (Intake)", "8.00");
                DrawValveRow("Exhaust 1 - 4", r.ExhaustValves, 6.5f, 7.5f, inv);
                DrawValvePerfectRow("  Target (Exhaust)", "7.00");
            }
            else
            {
                TuningUITheme.DrawReadoutRow("Valves", "Not detected", TuningUITheme.MutedLabelStyle);
            }
            GUILayout.EndVertical();

            if (isInspection)
            {
                GUILayout.BeginVertical(TuningUITheme.PanelStyle);
                GUILayout.Label("Target Guide: Lindell Inspection Pass", TuningUITheme.HeaderStyle);
                GUILayout.Label("Tires: Standard or Gommer Gobra ONLY (NO Rally/Slicks/Old Mansion).", wrappedLabelStyle);
                GUILayout.Label("Safety: Warning triangle MUST be placed inside the vehicle.", wrappedLabelStyle);
                GUILayout.Label("Parts: Stock/Twin Carb + Stock or Dual-Tip Exhaust (NO Racing Carb, Steel Headers, Racing Muffler, or N2O).", wrappedMutedStyle);
                GUILayout.Label("Body & Lights: All panels, bumpers, windshield, mirrors & headlights installed and intact.", wrappedLabelStyle);
                GUILayout.Label("Checks: All bolts tight, handbrake working, and choke pushed IN.", wrappedMutedStyle);
                GUILayout.EndVertical();
            }
            else
            {
                // Suspension & Dampers (Power mode)
                GUILayout.BeginVertical(TuningUITheme.PanelStyle);
                GUILayout.Label("Suspension & Dampers (Live Readout)", TuningUITheme.HeaderStyle);
                if (r.HasSuspensionData)
                {
                    TuningUITheme.DrawReadoutRow("Front Spring / ARB", string.Format(inv, "{0:F0} N/m | {1:F0}", r.FrontSpringRate, r.FrontAntiRoll));
                    TuningUITheme.DrawReadoutRow("Front Bump / Reb", string.Format(inv, "{0:F0} / {1:F0}", r.FrontBump, r.FrontRebound));
                    TuningUITheme.DrawReadoutRow("Rear Spring / ARB", string.Format(inv, "{0:F0} N/m | {1:F0}", r.RearSpringRate, r.RearAntiRoll));
                    TuningUITheme.DrawReadoutRow("Rear Bump / Reb", string.Format(inv, "{0:F0} / {1:F0}", r.RearBump, r.RearRebound));
                }
                else
                {
                    TuningUITheme.DrawReadoutRow("Suspension", "Not detected", TuningUITheme.MutedLabelStyle);
                }
                GUILayout.EndVertical();

                GUILayout.BeginVertical(TuningUITheme.PanelStyle);
                GUILayout.Label("Target Guide: Race / Power & NOS", TuningUITheme.HeaderStyle);
                GUILayout.Label("AFR: 13.1:1 (Safe max power: 13.0 - 13.3) | Cam: ALIGNED", wrappedLabelStyle);
                GUILayout.Label("Valves: Intake 8.0 | Exhaust 7.0 (Oil 2-6 bar | Temp 75-105C)", wrappedLabelStyle);
                GUILayout.Space(2);
                GUILayout.Label("Best Without NOS (N/A Racing): 14.8 - 15.0 deg", TuningUITheme.SubHeaderStyle);
                GUILayout.Label("15.0 deg is the ceiling for peak naturally aspirated power. If you hear metallic chirping/pinging at high RPM, retard slightly to 14.5 - 14.7 deg.", wrappedMutedStyle);
                GUILayout.Label("Best With NOS (~750 PSI / 3/4 Valve): 12.5 - 13.0 deg", TuningUITheme.SubHeaderStyle);
                GUILayout.Label("Sweet spot for mixed highway & boost use. Gives strong nitrous pull without feeling sluggish off-bottle.", wrappedMutedStyle);
                GUILayout.Label("Best With NOS (~1000+ PSI / Full Valve): 11.0 - 11.8 deg", TuningUITheme.SubHeaderStyle);
                GUILayout.Label("Always activate N2O under load and retard until ticking stops; full pressure costs ~15-20 HP off-NOS to protect pistons & head gasket.", wrappedMutedStyle);
                GUILayout.EndVertical();
            }

            GUILayout.EndScrollView();

            // Footer action bar
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Close HUD [F9]", TuningUITheme.ButtonStyle))
            {
                IsOpen = false;
            }
            GUILayout.EndHorizontal();

            // Drag window anywhere on screen
            GUI.DragWindow(new Rect(0, 0, 10000, 24));
        }

        private static void DrawValveRow(string label, float[] vals, float minOk, float maxOk, CultureInfo inv)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, TuningUITheme.LabelStyle, GUILayout.ExpandWidth(true));
            for (int i = 0; i < 4; i++)
            {
                float v = vals[i];
                bool ok = v >= minOk && v <= maxOk;
                GUILayout.Label(
                    string.Format(inv, "{0:F2}", v),
                    ok ? TuningUITheme.ValueGoodStyle : TuningUITheme.ValueWarnStyle,
                    GUILayout.Width(50));
            }
            GUILayout.EndHorizontal();
        }

        private void DrawValvePerfectRow(string label, string perfectVal)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, TuningUITheme.MutedLabelStyle, GUILayout.ExpandWidth(true));
            for (int i = 0; i < 4; i++)
            {
                GUILayout.Label(perfectVal, mutedRightStyle, GUILayout.Width(50));
            }
            GUILayout.EndHorizontal();
        }
    }
}
