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
    /// direct mode switching, 1-click Strut Guide access, cursor unlock for menu moving,
    /// and adjustable size presets (Compact, Normal, Large).
    /// </summary>
    public class TuningWindow
    {
        public bool IsOpen;
        public Rect WindowRect = new Rect(Screen.width - 440, 20, 380, 700);
        private bool initializedPos;
        private Vector2 hudScroll;

        private GUIStyle mutedRightStyle;
        private GUIStyle wrappedLabelStyle;
        private GUIStyle wrappedMutedStyle;

        private HudSizePreset currentPreset = HudSizePreset.Compact;

        public void SetSizePreset(HudSizePreset preset)
        {
            currentPreset = preset;
            ApplySizePreset();
        }

        private void ApplySizePreset()
        {
            float targetWidth;
            switch (currentPreset)
            {
                case HudSizePreset.Compact:
                    targetWidth = 320f;
                    break;
                case HudSizePreset.Large:
                    targetWidth = 460f;
                    break;
                case HudSizePreset.Normal:
                default:
                    targetWidth = 390f;
                    break;
            }
            WindowRect.width = targetWidth;
            WindowRect.x = Mathf.Clamp(WindowRect.x, 0, Mathf.Max(0, Screen.width - WindowRect.width));
        }

        public void Draw(VehicleTuningManager tuning, StrutGuideWindow strutGuide = null, bool isCursorUnlocked = false, Action onToggleMoveMenu = null)
        {
            if (!IsOpen) return;
            TuningUITheme.EnsureInitialized();
            EnsureLocalStyles();

            if (!initializedPos)
            {
                ApplySizePreset();
                WindowRect.height = Mathf.Clamp(Screen.height - 40f, 480f, 750f);
                WindowRect.x = Mathf.Max(20f, Screen.width - WindowRect.width - 20f);
                WindowRect.y = 20f;
                initializedPos = true;
            }

            WindowRect.height = Mathf.Clamp(WindowRect.height, 400f, Mathf.Max(400f, Screen.height - 24f));
            WindowRect.x = Mathf.Clamp(WindowRect.x, 0, Mathf.Max(0, Screen.width - WindowRect.width));
            WindowRect.y = Mathf.Clamp(WindowRect.y, 0, Mathf.Max(0, Screen.height - WindowRect.height));

            string title = isCursorUnlocked
                ? "Live Tuning [F9] - MOVE MODE"
                : "Live Tuning Monitor [F9]";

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
            string modeLabel = isInspection ? "<color=#4CE07B>Inspection</color>" : "<color=#FF5260>Race / Power</color>";
            if (GUILayout.Button(modeLabel, TuningUITheme.ButtonStyle, GUILayout.Height(22)))
            {
                tuning.ToggleGoalMode();
            }

            if (strutGuide != null)
            {
                string strutBtnText = strutGuide.IsOpen ? "<color=#FF7082>Hide Guide</color>" : "Strut Guide [F10]";
                if (GUILayout.Button(strutBtnText, strutGuide.IsOpen ? TuningUITheme.ActiveButtonStyle : TuningUITheme.ButtonStyle, GUILayout.Height(22)))
                {
                    strutGuide.IsOpen = !strutGuide.IsOpen;
                }
            }
            GUILayout.EndHorizontal();

            // MOVE MENU BUTTON BAR
            GUILayout.BeginHorizontal(TuningUITheme.PanelStyle);
            string moveBtnText = isCursorUnlocked ? "<color=#4CE07B><b>Move Mode ON</b></color>" : "Move Menu [LeftAlt]";
            if (GUILayout.Button(moveBtnText, isCursorUnlocked ? TuningUITheme.ActiveButtonStyle : TuningUITheme.ButtonStyle, GUILayout.Height(20)))
            {
                if (onToggleMoveMenu != null)
                    onToggleMoveMenu();
            }
            GUILayout.EndHorizontal();

            hudScroll = GUILayout.BeginScrollView(hudScroll, GUILayout.ExpandHeight(true));

            // Drivetrain & Telemetry
            GUILayout.BeginVertical(TuningUITheme.PanelStyle);
            GUILayout.Label("Live Telemetry", TuningUITheme.HeaderStyle);
            TuningUITheme.DrawReadoutRow("Speed / Gear", string.Format(inv, "{0:F0} km/h  |  Gear {1}", r.SpeedKmh, r.Gear));
            TuningUITheme.DrawReadoutRow("Engine RPM", string.Format(inv, "{0:F0} RPM", r.Rpm));
            TuningUITheme.DrawReadoutRow("Final Drive", r.FinalDriveRatio > 0.01f ? string.Format(inv, "{0:F3}:1", r.FinalDriveRatio) : "N/A");

            string topSpeedText = "N/A";
            if (r.FinalDriveRatio > 0.01f)
            {
                float kmhPer1000Rpm = 109.2f / r.FinalDriveRatio;
                float minTop = kmhPer1000Rpm * 6.7f;
                float maxTop = kmhPer1000Rpm * 7.1f;
                topSpeedText = string.Format(inv, "~{0:F0}-{1:F0} km/h", minTop, maxTop);
            }
            TuningUITheme.DrawReadoutRow("Top Speed (4th)", topSpeedText);

            // Engine Temp
            bool tempGood = r.EngineTemp >= 75f && r.EngineTemp <= 105f;
            bool tempHot = r.EngineTemp > 105f;
            GUIStyle tempStyle = tempGood ? TuningUITheme.ValueGoodStyle : (tempHot ? TuningUITheme.ValueWarnStyle : TuningUITheme.ValueStyle);
            string tempText = tempGood ? string.Format(inv, "{0:F0} C (OK)", r.EngineTemp) : (tempHot ? string.Format(inv, "{0:F0} C (HOT!)", r.EngineTemp) : string.Format(inv, "{0:F0} C", r.EngineTemp));
            TuningUITheme.DrawReadoutRow("Engine Temp", tempText, tempStyle);

            // Oil Pressure
            bool oilGood = r.OilPressure >= 2.0f && r.OilPressure <= 6.0f;
            bool oilWarn = (r.Rpm > 300f && r.OilPressure < 1.5f) || r.OilPressure > 6.5f;
            GUIStyle oilStyle = oilGood ? TuningUITheme.ValueGoodStyle : (oilWarn ? TuningUITheme.ValueWarnStyle : TuningUITheme.ValueStyle);
            string oilText = oilGood ? string.Format(inv, "{0:F1} bar (OK)", r.OilPressure) : (oilWarn ? string.Format(inv, "{0:F1} bar (LOW!)", r.OilPressure) : string.Format(inv, "{0:F1} bar", r.OilPressure));
            TuningUITheme.DrawReadoutRow("Oil Pressure", oilText, oilStyle);

            // Battery
            if (!r.HasBatteryData)
            {
                TuningUITheme.DrawReadoutRow("Battery", "N/A", TuningUITheme.MutedLabelStyle);
            }
            else if (float.IsNaN(r.BatteryCharge) || r.BatteryDeadFlag || r.BatteryCharge <= 0.1f)
            {
                TuningUITheme.DrawReadoutRow("Battery", "DEAD", TuningUITheme.ValueWarnStyle);
            }
            else
            {
                bool battOk = r.BatteryCharge >= 11.5f;
                TuningUITheme.DrawReadoutRow("Battery", string.Format(inv, "{0:F1} V", r.BatteryCharge), battOk ? TuningUITheme.ValueGoodStyle : TuningUITheme.ValueWarnStyle);
            }
            GUILayout.EndVertical();

            // Engine Timing & Fueling
            GUILayout.BeginVertical(TuningUITheme.PanelStyle);
            GUILayout.Label("Timing & Fueling", TuningUITheme.HeaderStyle);

            if (r.HasCamshaftData)
            {
                bool camOk = Mathf.Abs(r.CamshaftAngleDeg) <= 0.6f;
                TuningUITheme.DrawReadoutRow("Camshaft", camOk ? "OK" : "MISALIGNED", camOk ? TuningUITheme.ValueGoodStyle : TuningUITheme.ValueWarnStyle);
            }
            else
            {
                TuningUITheme.DrawReadoutRow("Camshaft", "N/A", TuningUITheme.MutedLabelStyle);
            }

            if (r.HasDistributorData)
            {
                bool inBaseRange = r.DistributorAngleDeg >= 13.0f && r.DistributorAngleDeg <= 15.0f;
                bool inNosRange = !isInspection && r.DistributorAngleDeg >= 11.0f && r.DistributorAngleDeg <= 13.0f;
                bool distGood = inBaseRange || inNosRange;
                TuningUITheme.DrawReadoutRow("Distributor", string.Format(inv, "{0:F1} deg", r.DistributorAngleDeg), distGood ? TuningUITheme.ValueGoodStyle : TuningUITheme.ValueWarnStyle);
            }
            else
            {
                TuningUITheme.DrawReadoutRow("Distributor", "N/A", TuningUITheme.MutedLabelStyle);
            }

            if (r.HasCarburetorData)
            {
                bool afrGood = isInspection ? (r.CarburetorAfr >= 14.1f && r.CarburetorAfr <= 15.8f) : (r.CarburetorAfr >= 12.9f && r.CarburetorAfr <= 13.4f);
                TuningUITheme.DrawReadoutRow("Carb AFR", string.Format(inv, "{0:F2}:1", r.CarburetorAfr), afrGood ? TuningUITheme.ValueGoodStyle : TuningUITheme.ValueWarnStyle);
            }
            else
            {
                TuningUITheme.DrawReadoutRow("Carb AFR", "N/A", TuningUITheme.MutedLabelStyle);
            }

            if (r.HasAlternatorBeltData)
            {
                bool beltGood = r.AlternatorBeltTension >= 6.5f && r.AlternatorBeltTension <= 7.5f;
                TuningUITheme.DrawReadoutRow("Alt Belt", string.Format(inv, "{0:F1}", r.AlternatorBeltTension), beltGood ? TuningUITheme.ValueGoodStyle : TuningUITheme.ValueWarnStyle);
            }
            else
            {
                TuningUITheme.DrawReadoutRow("Alt Belt", "N/A", TuningUITheme.MutedLabelStyle);
            }
            GUILayout.EndVertical();

            // Rocker Shaft Valves (Intake & Exhaust)
            GUILayout.BeginVertical(TuningUITheme.PanelStyle);
            GUILayout.Label("Valves (Intake / Exhaust)", TuningUITheme.HeaderStyle);
            if (r.HasRockerData)
            {
                DrawValveRow("Intake (1-4)", r.IntakeValves, 7.0f, 8.5f, inv);
                DrawValveRow("Exhaust (1-4)", r.ExhaustValves, 6.5f, 7.5f, inv);
            }
            else
            {
                TuningUITheme.DrawReadoutRow("Valves", "N/A", TuningUITheme.MutedLabelStyle);
            }
            GUILayout.EndVertical();

            if (isInspection)
            {
                GUILayout.BeginVertical(TuningUITheme.PanelStyle);
                GUILayout.Label("Inspection Target Notes", TuningUITheme.HeaderStyle);
                GUILayout.Label("• Tires: Standard or Gommer Gobra only.", wrappedLabelStyle);
                GUILayout.Label("• Safety: Warning triangle in car.", wrappedLabelStyle);
                GUILayout.Label("• Parts: Stock/Twin carb + stock exhaust (No racing/NOS).", wrappedMutedStyle);
                GUILayout.Label("• Body: All panels, windshield & lights attached.", wrappedLabelStyle);
                GUILayout.EndVertical();
            }
            else
            {
                GUILayout.BeginVertical(TuningUITheme.PanelStyle);
                GUILayout.Label("Suspension & Dampers", TuningUITheme.HeaderStyle);
                if (r.HasSuspensionData)
                {
                    TuningUITheme.DrawReadoutRow("Front Spring/ARB", string.Format(inv, "{0:F0} N/m | {1:F0}", r.FrontSpringRate, r.FrontAntiRoll));
                    TuningUITheme.DrawReadoutRow("Front Bump/Reb", string.Format(inv, "{0:F0} / {1:F0}", r.FrontBump, r.FrontRebound));
                    TuningUITheme.DrawReadoutRow("Rear Spring/ARB", string.Format(inv, "{0:F0} N/m | {1:F0}", r.RearSpringRate, r.RearAntiRoll));
                    TuningUITheme.DrawReadoutRow("Rear Bump/Reb", string.Format(inv, "{0:F0} / {1:F0}", r.RearBump, r.RearRebound));
                }
                else
                {
                    TuningUITheme.DrawReadoutRow("Suspension", "N/A", TuningUITheme.MutedLabelStyle);
                }
                GUILayout.EndVertical();
            }

            GUILayout.EndScrollView();

            // Footer action bar
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Close HUD [F9]", TuningUITheme.ButtonStyle, GUILayout.Height(22)))
            {
                IsOpen = false;
            }
            GUILayout.EndHorizontal();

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
                    GUILayout.Width(36));
            }
            GUILayout.EndHorizontal();
        }
    }
}
