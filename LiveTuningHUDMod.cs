using System;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using LiveTuningHUD.Features;
using LiveTuningHUD.Models;
using LiveTuningHUD.UI;
using MSCLoader;
using UnityEngine;

namespace LiveTuningHUD
{
    /// <summary>
    /// Standalone Live Tuning HUD mod for My Summer Car targeting MSCLoader and .NET 3.5.
    /// Provides real-time read-only Satsuma diagnostic HUD (F9) and Rally Strut Guide (F10).
    /// Version is kept right here in the main .cs file without requiring a version.txt file.
    /// </summary>
    public class LiveTuningHUDMod : Mod
    {
        // MSCLoader Mod Metadata - Single source of truth for mod version
        public override string ID => "LiveTuningHUD";
        public override string Name => "Live Tuning HUD";
        public override string Author => "arnboe2020";
        public override string Version => "1.0.1";

        // MSCLoader SettingsKeybind instances (configurable in MSCLoader Mod Settings menu)
        private SettingsKeybind tuningHudBind;
        private SettingsKeybind strutGuideBind;
        private SettingsKeybind switchModeBind;
        private SettingsKeybind lockScreenBind;

        // User Settings & Direct Actions
        private SettingsCheckBox checkUpdatesSetting;
        private SettingsCheckBox startInPowerModeSetting;
        private SettingsSlider sizePresetSlider;

        // Core Managers and GUI Windows
        private readonly VehicleTuningManager tuningManager = new VehicleTuningManager();
        private readonly TuningWindow tuningWindow = new TuningWindow();
        private readonly StrutGuideWindow strutGuideWindow = new StrutGuideWindow();

        // Character locking and cursor unlock state for moving menus
        private bool isCursorUnlocked;
        private FsmBool playerInMenu;
        private GetMouseButtonDown leftAction;
        private GetMouseButtonDown rightAction;

        public override void ModSetup()
        {
            SetupFunction(Setup.OnMenuLoad, Mod_OnMenuLoad);
            SetupFunction(Setup.OnLoad, Mod_OnLoad);
            SetupFunction(Setup.OnGUI, Mod_OnGUI);
            SetupFunction(Setup.Update, Mod_Update);
            SetupFunction(Setup.ModSettings, Mod_Settings);
            SetupFunction(Setup.ModSettingsLoaded, Mod_SettingsLoaded);
        }

        private void Mod_Settings()
        {
            // 1. Keybinds in MSCLoader settings
            tuningHudBind = Keybind.Add("ToggleTuningHUD", "Toggle Live Tuning HUD", KeyCode.F9, KeyCode.None);
            strutGuideBind = Keybind.Add("ToggleStrutGuide", "Toggle Rally Strut Guide", KeyCode.F10, KeyCode.None);
            switchModeBind = Keybind.Add("SwitchModeKey", "Switch Tuning Mode Keybind (Inspection/Race)", KeyCode.F8, KeyCode.None);
            lockScreenBind = Keybind.Add("LockScreenKey", "Lock Screen & Move Menu Keybind (Unlock Cursor)", KeyCode.LeftAlt, KeyCode.None);

            // 2. Direct action buttons in MSCLoader settings
            Settings.AddButton("Switch Tuning Mode: Inspection / Race", new Action(OnSwitchModeClicked));
            Settings.AddButton("Toggle Screen Lock & Move Menu", new Action(OnLockScreenClicked));

            // 3. HUD Size Preset Slider / Dropdown or Slider (0 = Compact, 1 = Normal, 2 = Large)
            sizePresetSlider = Settings.AddSlider("HudSizePreset", "HUD Size (0: Compact, 1: Normal, 2: Large)", 0f, 2f, 0f, OnSizePresetChanged);

            // 4. Mod Preferences
            checkUpdatesSetting = Settings.AddCheckBox(
                "CheckUpdates",
                "Check for updates on launch (Non-intrusive)",
                true,
                OnUpdateSettingChanged);

            startInPowerModeSetting = Settings.AddCheckBox(
                "StartInPowerMode",
                "Start in Race/Power mode instead of Lindell Inspection",
                false,
                OnPowerModeSettingChanged);
        }

        private void Mod_SettingsLoaded()
        {
            OnPowerModeSettingChanged();
            OnSizePresetChanged();
        }

        private void OnUpdateSettingChanged()
        {
            // Settings hook called when player toggles checkbox in MSCLoader menu
        }

        private void OnSwitchModeClicked()
        {
            tuningManager.ToggleGoalMode();
        }

        private void OnLockScreenClicked()
        {
            ToggleMoveMenu();
        }

        private void OnSizePresetChanged()
        {
            if (sizePresetSlider != null && tuningWindow != null)
            {
                int val = Mathf.RoundToInt(sizePresetSlider.GetValue());
                HudSizePreset preset = HudSizePreset.Compact;
                if (val == 1) preset = HudSizePreset.Normal;
                else if (val >= 2) preset = HudSizePreset.Large;
                tuningWindow.SetSizePreset(preset);
            }
        }

        private void OnPowerModeSettingChanged()
        {
            if (startInPowerModeSetting != null && startInPowerModeSetting.GetValue())
            {
                tuningManager.GoalMode = TuningGoalMode.Power;
            }
            else
            {
                tuningManager.GoalMode = TuningGoalMode.Inspection;
            }
        }

        private void Mod_OnMenuLoad()
        {
            SetCursorUnlocked(false);
            tuningManager.Reset();

            // Run silent background update check if enabled
            bool checkEnabled = checkUpdatesSetting == null || checkUpdatesSetting.GetValue();
            UpdateChecker.CheckInMenu(Version, checkEnabled);
        }

        private void Mod_OnLoad()
        {
            // Find global FSM variable that halts player movement & camera looking
            if (FsmVariables.GlobalVariables != null)
            {
                playerInMenu = FsmVariables.GlobalVariables.FindFsmBool("PlayerInMenu");
            }

            // Bind player hand assemble clicks to prevent accidental punching/screwing while dragging menus
            GameObject handGo = GameObject.Find("PLAYER/Pivot/AnimPivot/Camera/FPSCamera/1Hand_Assemble/Hand");
            if (handGo != null)
            {
                PlayMakerFSM[] fsms = handGo.GetComponents<PlayMakerFSM>();
                if (fsms != null)
                {
                    for (int i = 0; i < fsms.Length; i++)
                    {
                        if (fsms[i] != null && fsms[i].FsmStates != null && fsms[i].FsmStates.Length > 1 &&
                            fsms[i].FsmStates[1].Actions != null && fsms[i].FsmStates[1].Actions.Length > 5)
                        {
                            leftAction = fsms[i].FsmStates[1].Actions[4] as GetMouseButtonDown;
                            rightAction = fsms[i].FsmStates[1].Actions[5] as GetMouseButtonDown;
                            break;
                        }
                    }
                }
            }

            tuningManager.Initialize();
        }

        private void Mod_Update()
        {
            // Toggle HUD on rebindable keybind (F9 default)
            if (tuningHudBind != null && tuningHudBind.GetKeybindDown())
            {
                tuningWindow.IsOpen = !tuningWindow.IsOpen;
                if (!tuningWindow.IsOpen && !strutGuideWindow.IsOpen && isCursorUnlocked)
                {
                    SetCursorUnlocked(false);
                }
            }

            // Toggle Strut Guide on rebindable keybind (F10 default)
            if (strutGuideBind != null && strutGuideBind.GetKeybindDown())
            {
                strutGuideWindow.IsOpen = !strutGuideWindow.IsOpen;
                if (!tuningWindow.IsOpen && !strutGuideWindow.IsOpen && isCursorUnlocked)
                {
                    SetCursorUnlocked(false);
                }
            }

            // Quick toggle mode on rebindable keybind (F8 default)
            if (switchModeBind != null && switchModeBind.GetKeybindDown())
            {
                tuningManager.ToggleGoalMode();
            }

            // Keybind to unlock cursor and lock character to move menus (LeftAlt default)
            if (lockScreenBind != null && lockScreenBind.GetKeybindDown())
            {
                if (tuningWindow.IsOpen || strutGuideWindow.IsOpen)
                {
                    ToggleMoveMenu();
                }
            }

            // Escape key releases move menu mode
            if (Input.GetKeyDown(KeyCode.Escape) && isCursorUnlocked)
            {
                SetCursorUnlocked(false);
            }

            // Poll Satsuma telemetry only when at least one HUD window is actively open
            tuningManager.Update(tuningWindow.IsOpen || strutGuideWindow.IsOpen);
        }

        private void Mod_OnGUI()
        {
            // Non-intrusive update notice: only appears if a new version is detected and not dismissed
            if (UpdateChecker.UpdateAvailable)
            {
                UpdateChecker.DrawNoticeBar();
            }

            // Draw Live Tuning Monitor HUD
            if (tuningWindow.IsOpen)
            {
                tuningWindow.Draw(tuningManager, strutGuideWindow, isCursorUnlocked, ToggleMoveMenu);
            }

            // Draw Rally Strut & Suspension Setup Guide
            if (strutGuideWindow.IsOpen)
            {
                strutGuideWindow.Draw();
            }
        }

        public void ToggleMoveMenu()
        {
            SetCursorUnlocked(!isCursorUnlocked);
        }

        public void SetCursorUnlocked(bool unlocked)
        {
            isCursorUnlocked = unlocked;

            // Lock character turning and movement
            if (playerInMenu != null)
            {
                playerInMenu.Value = unlocked;
            }

            // Unlock and show mouse cursor for window dragging
            Cursor.lockState = unlocked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = unlocked;

            // Block in-game hand clicks while dragging windows
            if (leftAction != null && rightAction != null)
            {
                leftAction.button = !unlocked ? MouseButton.Left : MouseButton.None;
                rightAction.button = !unlocked ? MouseButton.Right : MouseButton.None;
            }
        }
    }
}
