using System;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using LiveTuningHUD.Models;
using LiveTuningHUD.Utils;
using UnityEngine;

namespace LiveTuningHUD.Features
{
    /// <summary>
    /// Pure read-only live tuning sensor for My Summer Car.
    /// Safely polls Satsuma's drivetrain, suspension, spring rates, dampers,
    /// camshaft alignment, distributor spark angle, rocker valve lashes, carburetor AFR,
    /// alternator belt tension, battery voltage/status, and engine temperature/oil pressure.
    /// </summary>
    public class VehicleTuningManager
    {
        public readonly LiveTuningReadout Readout = new LiveTuningReadout();
        public TuningGoalMode GoalMode = TuningGoalMode.Inspection;
        public string TargetVehicleName = "SATSUMA(557kg, 248)";

        private GameObject vehicleObj;
        private Component drivetrain;
        private Component axlesComponent;
        private object frontAxleObj;
        private object rearAxleObj;
        private readonly List<WheelCollider> wheelColliders = new List<WheelCollider>();

        private PlayMakerFSM camshaftFsm;
        private FsmFloat camshaftVar;

        private PlayMakerFSM distributorFsm;
        private FsmFloat distributorVar;

        private PlayMakerFSM carburetorFsm;
        private FsmFloat afrLiveVar;
        private FsmFloat carbScrewVar;
        private readonly List<FsmFloat> racingCarbVars = new List<FsmFloat>();

        private PlayMakerFSM alternatorBeltFsm;
        private FsmFloat alternatorBeltVar;

        private PlayMakerFSM rockerFsm;
        private readonly FsmFloat[] intakeVars = new FsmFloat[4];
        private readonly FsmFloat[] exhaustVars = new FsmFloat[4];

        private PlayMakerFSM finalGearFsm;
        private FsmFloat engineTempVar;
        private FsmFloat oilPressureVar;

        private PlayMakerFSM batteryFsm;
        private FsmFloat batteryChargeVar;
        private FsmFloat batteryVoltsVar;
        private FsmBool batteryDeadVar;

        private readonly List<PlayMakerFSM> suspensionFsms = new List<PlayMakerFSM>();

        private float rescanCooldown;

        public void ToggleGoalMode()
        {
            GoalMode = GoalMode == TuningGoalMode.Inspection
                ? TuningGoalMode.Power
                : TuningGoalMode.Inspection;
        }

        public void Reset()
        {
            vehicleObj = null;
            drivetrain = null;
            axlesComponent = null;
            frontAxleObj = null;
            rearAxleObj = null;
            wheelColliders.Clear();
            suspensionFsms.Clear();
            racingCarbVars.Clear();

            camshaftFsm = null;
            camshaftVar = null;
            distributorFsm = null;
            distributorVar = null;
            carburetorFsm = null;
            afrLiveVar = null;
            carbScrewVar = null;
            alternatorBeltFsm = null;
            alternatorBeltVar = null;
            rockerFsm = null;
            finalGearFsm = null;
            engineTempVar = null;
            oilPressureVar = null;
            batteryFsm = null;
            batteryChargeVar = null;
            batteryVoltsVar = null;
            batteryDeadVar = null;

            for (int i = 0; i < 4; i++)
            {
                intakeVars[i] = null;
                exhaustVars[i] = null;
                Readout.IntakeValves[i] = 0f;
                Readout.ExhaustValves[i] = 0f;
            }

            Readout.VehicleName = TargetVehicleName;
            Readout.VehicleFound = false;
            Readout.SpeedKmh = 0f;
            Readout.Rpm = 0f;
            Readout.Gear = "N";
            Readout.FinalDriveRatio = 0f;
            Readout.EngineTemp = 0f;
            Readout.OilPressure = 0f;
            Readout.HasBatteryData = false;
            Readout.BatteryCharge = 0f;
            Readout.BatteryMaxCharge = 0f;
            Readout.BatteryDeadFlag = false;
            Readout.HasCamshaftData = false;
            Readout.CamshaftAngleDeg = 0f;
            Readout.HasDistributorData = false;
            Readout.DistributorAngleDeg = 0f;
            Readout.HasCarburetorData = false;
            Readout.CarburetorAfr = 0f;
            Readout.HasAlternatorBeltData = false;
            Readout.AlternatorBeltTension = 0f;
            Readout.HasRockerData = false;
            Readout.HasSuspensionData = false;
            Readout.FrontSpringRate = 0f;
            Readout.FrontBump = 0f;
            Readout.FrontRebound = 0f;
            Readout.FrontTravel = 0f;
            Readout.FrontAntiRoll = 0f;
            Readout.FrontCamber = 0f;
            Readout.RearSpringRate = 0f;
            Readout.RearBump = 0f;
            Readout.RearRebound = 0f;
            Readout.RearTravel = 0f;
            Readout.RearAntiRoll = 0f;
            Readout.RearCamber = 0f;
            rescanCooldown = 0f;
        }

        public void Initialize()
        {
            Reset();
            BindVehicle(TargetVehicleName);
        }

        public void BindVehicle(string vehicleName)
        {
            TargetVehicleName = vehicleName;
            Reset();
            vehicleObj = GameObject.Find(vehicleName);
            Readout.VehicleName = vehicleName;
            Readout.VehicleFound = vehicleObj != null;

            if (vehicleObj == null) return;

            drivetrain = ReflectionHelper.FindComponentByTypeName(vehicleObj, "Drivetrain");
            axlesComponent = ReflectionHelper.FindComponentByTypeName(vehicleObj, "Axles");

            if (axlesComponent != null)
            {
                frontAxleObj = ReflectionHelper.GetMemberValue(axlesComponent, "frontAxle");
                rearAxleObj = ReflectionHelper.GetMemberValue(axlesComponent, "rearAxle");
            }

            WheelCollider[] wcs = vehicleObj.GetComponentsInChildren<WheelCollider>(true);
            for (int i = 0; i < wcs.Length; i++)
            {
                if (wcs[i] != null) wheelColliders.Add(wcs[i]);
            }

            DiscoverTuningFsms();
            RefreshReadout();
        }

        private void DiscoverTuningFsms()
        {
            if (vehicleObj == null) return;

            // Scan child FSMs attached directly to vehicle body
            PlayMakerFSM[] childFsms = vehicleObj.GetComponentsInChildren<PlayMakerFSM>(true);
            for (int i = 0; i < childFsms.Length; i++) ClassifyFsm(childFsms[i]);

            // Scan Database mechanics for battery, fluids, and global engine state
            GameObject dbObj = GameObject.Find("Database");
            if (dbObj != null)
            {
                PlayMakerFSM[] dbFsms = dbObj.GetComponentsInChildren<PlayMakerFSM>(true);
                for (int i = 0; i < dbFsms.Length; i++) ClassifyFsm(dbFsms[i]);
            }

            // Fallback global search for external part objects
            string[] partSearches = new string[]
            {
                "camshaft", "distributor", "carburat", "carburet", "racingcarb",
                "alternator", "rocker", "gear", "strut", "shock", "rally", "cooling",
                "afr", "oil", "gauge", "engine", "radiator", "water", "databasemotor",
                "carsimulation", "battery", "electric"
            };

            PlayMakerFSM[] allFsms = UnityEngine.Object.FindObjectsOfType<PlayMakerFSM>();
            for (int i = 0; i < allFsms.Length; i++)
            {
                PlayMakerFSM fsm = allFsms[i];
                if (fsm == null || fsm.gameObject == null) continue;
                string goName = fsm.gameObject.name;

                for (int k = 0; k < partSearches.Length; k++)
                {
                    if (goName.IndexOf(partSearches[k], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ClassifyFsm(fsm);
                        break;
                    }
                }
            }

            if (engineTempVar == null)
                engineTempVar = FsmHelper.FindGlobalFloat("EngineTemp", "WaterTemp", "CoolantTemp");

            if (oilPressureVar == null)
                oilPressureVar = FsmHelper.FindGlobalFloat("OilPressure");
        }

        private void ClassifyFsm(PlayMakerFSM fsm)
        {
            if (fsm == null || fsm.gameObject == null || fsm.FsmVariables == null) return;
            string goName = fsm.gameObject.name;
            string fsmName = fsm.FsmName ?? string.Empty;

            // 1. Camshaft Gear (Timing mark alignment)
            if (goName.IndexOf("Camshaft", StringComparison.OrdinalIgnoreCase) >= 0 && camshaftVar == null)
            {
                FsmFloat f = FindFloatByKeysOrSubstrings(fsm,
                    new string[] { "Angle", "CamshaftAngle", "Timing", "Adjust" },
                    new string[] { "angle", "timing", "adjust" });
                if (f != null)
                {
                    camshaftFsm = fsm;
                    camshaftVar = f;
                }
            }

            // 2. Distributor (Spark timing angle in degrees)
            if (goName.IndexOf("Distributor", StringComparison.OrdinalIgnoreCase) >= 0 && distributorVar == null)
            {
                FsmFloat f = FindFloatByKeysOrSubstrings(fsm,
                    new string[] { "SparkAngle", "Angle", "Timing", "Advance", "SparkTiming", "Adjust", "Rotation", "Deg" },
                    new string[] { "spark", "angle", "timing", "advance", "adjust" });
                if (f != null)
                {
                    distributorFsm = fsm;
                    distributorVar = f;
                }
            }

            // 3. Carburetor / AFR
            bool isCarbObject =
                goName.IndexOf("Carburat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                goName.IndexOf("Carburet", StringComparison.OrdinalIgnoreCase) >= 0 ||
                goName.IndexOf("RacingCarb", StringComparison.OrdinalIgnoreCase) >= 0;

            bool isAfrSource =
                isCarbObject ||
                goName.IndexOf("AFR", StringComparison.OrdinalIgnoreCase) >= 0 ||
                goName.IndexOf("CarSimulation", StringComparison.OrdinalIgnoreCase) >= 0 ||
                fsmName.IndexOf("AFR", StringComparison.OrdinalIgnoreCase) >= 0 ||
                fsmName.IndexOf("Fuel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                fsmName.IndexOf("Carb", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isAfrSource)
            {
                FsmFloat liveAfr = FindFloatByKeysOrSubstrings(fsm,
                    new string[] { "AFR", "AirFuelRatio", "AirFuel", "FuelRatio", "CurrentAFR" },
                    new string[] { "afr", "airfuel" });

                if (liveAfr != null && (afrLiveVar == null || (afrLiveVar.Value <= 0.1f && liveAfr.Value > 0.1f)))
                {
                    carburetorFsm = fsm;
                    afrLiveVar = liveAfr;
                }

                if (isCarbObject)
                {
                    if (carbScrewVar == null)
                    {
                        FsmFloat adj = FindFloatByKeysOrSubstrings(fsm,
                            new string[] { "IdleAdjust", "Mixture", "Adjust", "Screw" },
                            new string[] { "idleadjust", "mixture", "mix", "adjust" });
                        if (adj != null)
                        {
                            if (carburetorFsm == null) carburetorFsm = fsm;
                            carbScrewVar = adj;
                        }
                    }

                    if (racingCarbVars.Count == 0)
                    {
                        for (int b = 1; b <= 4; b++)
                        {
                            FsmFloat barrel = FsmHelper.FindFsmFloat(fsm,
                                "Adjust" + b, "IdleAdjust" + b, "Carb" + b, "Barrel" + b);
                            if (barrel != null) racingCarbVars.Add(barrel);
                        }
                    }
                }
            }

            // 3b. Alternator Belt Tightness
            if (goName.IndexOf("Alternator", StringComparison.OrdinalIgnoreCase) >= 0 &&
                goName.IndexOf("Wire", StringComparison.OrdinalIgnoreCase) < 0 &&
                alternatorBeltVar == null)
            {
                FsmFloat beltFloat = FsmHelper.FindFsmFloat(fsm,
                    "BeltTension", "BeltTightness", "AlternatorRotation", "Rotation", "Tension", "Belt", "Angle", "Adjust");

                if (beltFloat == null && fsm.FsmVariables.FloatVariables != null)
                {
                    FsmFloat[] floats = fsm.FsmVariables.FloatVariables;
                    for (int i = 0; i < floats.Length; i++)
                    {
                        FsmFloat f = floats[i];
                        if (f == null || string.IsNullOrEmpty(f.Name)) continue;
                        string lower = f.Name.ToLowerInvariant();
                        if (lower.IndexOf("wear", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("bolt", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("tight", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("charge", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("volt", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("amp", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("rpm", StringComparison.Ordinal) >= 0) continue;

                        if (lower.IndexOf("rotat", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("belt", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("tension", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("angle", StringComparison.Ordinal) >= 0)
                        {
                            beltFloat = f;
                            break;
                        }
                    }
                }

                if (beltFloat != null)
                {
                    alternatorBeltFsm = fsm;
                    alternatorBeltVar = beltFloat;
                }
            }

            // 4. Rocker Shaft 8 Valves
            if (goName.IndexOf("Rocker", StringComparison.OrdinalIgnoreCase) >= 0 && rockerFsm == null)
            {
                if (TryBindRockerVariables(fsm))
                {
                    rockerFsm = fsm;
                }
            }

            // 5. Final Drive Gear Ratio
            if (goName.IndexOf("FinalGear", StringComparison.OrdinalIgnoreCase) >= 0 && finalGearFsm == null)
            {
                finalGearFsm = fsm;
            }

            // 6. Engine Temperature & Oil Pressure
            if (engineTempVar == null)
            {
                bool isThermalFsm =
                    goName.IndexOf("Cool", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    goName.IndexOf("Engine", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    goName.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    goName.IndexOf("Radiator", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fsmName.IndexOf("Cool", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fsmName.IndexOf("Temp", StringComparison.OrdinalIgnoreCase) >= 0;

                engineTempVar = isThermalFsm
                    ? FindFloatByKeysOrSubstrings(fsm,
                        new string[] { "EngineTemp", "WaterTemp", "CoolantTemp", "Temp" },
                        new string[] { "enginetemp", "watertemp", "coolanttemp" })
                    : FsmHelper.FindFsmFloat(fsm, "EngineTemp", "WaterTemp", "CoolantTemp");
            }

            if (oilPressureVar == null)
            {
                bool isOilFsm =
                    goName.IndexOf("Oil", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fsmName.IndexOf("Oil", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fsmName.IndexOf("Engine", StringComparison.OrdinalIgnoreCase) >= 0;

                oilPressureVar = isOilFsm
                    ? FindFloatByKeysOrSubstrings(fsm,
                        new string[] { "OilPressure", "Pressure" },
                        new string[] { "oilpressure" })
                    : FsmHelper.FindFsmFloat(fsm, "OilPressure");
            }

            // 6b. Battery Charge / Voltage / Dead State
            bool isBatteryFsm =
                (goName.IndexOf("Battery", StringComparison.OrdinalIgnoreCase) >= 0 &&
                 goName.IndexOf("Charger", StringComparison.OrdinalIgnoreCase) < 0) ||
                goName.IndexOf("Electric", StringComparison.OrdinalIgnoreCase) >= 0 ||
                fsmName.IndexOf("Battery", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isBatteryFsm)
            {
                if (batteryChargeVar == null)
                {
                    FsmFloat ch = FsmHelper.FindFsmFloat(fsm, "CurrentCharge", "BatteryCharge", "Charge");
                    if (ch != null)
                    {
                        batteryFsm = fsm;
                        batteryChargeVar = ch;
                        if (batteryDeadVar == null)
                            batteryDeadVar = FsmHelper.FindFsmBool(fsm, "Dead", "BatteryDead", "Broken", "Damaged");
                    }
                }

                if (batteryVoltsVar == null)
                {
                    FsmFloat v = FsmHelper.FindFsmFloat(fsm, "Voltage", "BatteryVoltage", "Volts");
                    if (v != null)
                    {
                        if (batteryFsm == null) batteryFsm = fsm;
                        batteryVoltsVar = v;
                        if (batteryDeadVar == null)
                            batteryDeadVar = FsmHelper.FindFsmBool(fsm, "Dead", "BatteryDead", "Broken", "Damaged");
                    }
                }
            }

            // 7. Rally & Suspension Struts
            if (goName.IndexOf("Strut", StringComparison.OrdinalIgnoreCase) >= 0 ||
                goName.IndexOf("Shock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                goName.IndexOf("Rally", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (!suspensionFsms.Contains(fsm)) suspensionFsms.Add(fsm);
            }
        }

        private bool TryBindRockerVariables(PlayMakerFSM fsm)
        {
            FsmFloat[] inFound = new FsmFloat[4];
            FsmFloat[] exFound = new FsmFloat[4];

            inFound[0] = FsmHelper.FindFsmFloat(fsm, "Cyl1In", "Cylinder1In", "Cyl1Intake", "Intake1", "In1", "Valve1", "ValveIn1", "Adjust1", "Screw1");
            inFound[1] = FsmHelper.FindFsmFloat(fsm, "Cyl2In", "Cylinder2In", "Cyl2Intake", "Intake2", "In2", "Valve3", "ValveIn2", "Adjust3", "Screw3");
            inFound[2] = FsmHelper.FindFsmFloat(fsm, "Cyl3In", "Cylinder3In", "Cyl3Intake", "Intake3", "In3", "Valve5", "ValveIn3", "Adjust5", "Screw5");
            inFound[3] = FsmHelper.FindFsmFloat(fsm, "Cyl4In", "Cylinder4In", "Cyl4Intake", "Intake4", "In4", "Valve7", "ValveIn4", "Adjust7", "Screw7");

            exFound[0] = FsmHelper.FindFsmFloat(fsm, "Cyl1Ex", "Cylinder1Ex", "Cyl1Exhaust", "Exhaust1", "Ex1", "Valve2", "ValveEx1", "Adjust2", "Screw2");
            exFound[1] = FsmHelper.FindFsmFloat(fsm, "Cyl2Ex", "Cylinder2Ex", "Cyl2Exhaust", "Exhaust2", "Ex2", "Valve4", "ValveEx2", "Adjust4", "Screw4");
            exFound[2] = FsmHelper.FindFsmFloat(fsm, "Cyl3Ex", "Cylinder3Ex", "Cyl3Exhaust", "Exhaust3", "Ex3", "Valve6", "ValveEx3", "Adjust6", "Screw6");
            exFound[3] = FsmHelper.FindFsmFloat(fsm, "Cyl4Ex", "Cylinder4Ex", "Cyl4Exhaust", "Exhaust4", "Ex4", "Valve8", "ValveEx4", "Adjust8", "Screw8");

            int matched = 0;
            for (int i = 0; i < 4; i++)
            {
                if (inFound[i] != null) matched++;
                if (exFound[i] != null) matched++;
            }

            if (matched < 4 && fsm.FsmVariables.FloatVariables != null)
            {
                FsmFloat[] floats = fsm.FsmVariables.FloatVariables;
                for (int i = 0; i < floats.Length; i++)
                {
                    FsmFloat f = floats[i];
                    if (f == null || string.IsNullOrEmpty(f.Name)) continue;
                    string n = f.Name.ToLowerInvariant();

                    int cylIdx = -1;
                    if (n.IndexOf("1", StringComparison.Ordinal) >= 0) cylIdx = 0;
                    else if (n.IndexOf("2", StringComparison.Ordinal) >= 0) cylIdx = 1;
                    else if (n.IndexOf("3", StringComparison.Ordinal) >= 0) cylIdx = 2;
                    else if (n.IndexOf("4", StringComparison.Ordinal) >= 0) cylIdx = 3;

                    if (cylIdx < 0) continue;

                    if ((n.IndexOf("in", StringComparison.Ordinal) >= 0) && inFound[cylIdx] == null)
                    {
                        inFound[cylIdx] = f;
                        matched++;
                    }
                    else if ((n.IndexOf("ex", StringComparison.Ordinal) >= 0) && exFound[cylIdx] == null)
                    {
                        exFound[cylIdx] = f;
                        matched++;
                    }
                }
            }

            if (matched == 0) return false;

            for (int i = 0; i < 4; i++)
            {
                intakeVars[i] = inFound[i];
                exhaustVars[i] = exFound[i];
            }
            return true;
        }

        private static FsmFloat FindFloatByKeysOrSubstrings(PlayMakerFSM fsm, string[] exactKeys, string[] lowerSubstrings)
        {
            FsmFloat exact = FsmHelper.FindFsmFloat(fsm, exactKeys);
            if (exact != null) return exact;

            if (fsm == null || fsm.FsmVariables == null || fsm.FsmVariables.FloatVariables == null || lowerSubstrings == null)
                return null;

            FsmFloat[] allFloats = fsm.FsmVariables.FloatVariables;
            for (int i = 0; i < allFloats.Length; i++)
            {
                FsmFloat f = allFloats[i];
                if (f == null || string.IsNullOrEmpty(f.Name)) continue;
                string lower = f.Name.ToLowerInvariant();
                if (lower.IndexOf("wear", StringComparison.Ordinal) >= 0 ||
                    lower.IndexOf("bolt", StringComparison.Ordinal) >= 0 ||
                    lower.IndexOf("tight", StringComparison.Ordinal) >= 0) continue;

                for (int s = 0; s < lowerSubstrings.Length; s++)
                {
                    if (lower.IndexOf(lowerSubstrings[s], StringComparison.Ordinal) >= 0)
                        return f;
                }
            }

            return null;
        }

        public void Update(bool hudOpen)
        {
            if (!hudOpen) return;

            if (vehicleObj == null)
            {
                rescanCooldown -= Time.unscaledDeltaTime;
                if (rescanCooldown <= 0f)
                {
                    rescanCooldown = 1.5f;
                    BindVehicle(TargetVehicleName);
                }
                return;
            }

            if (distributorVar == null || (afrLiveVar == null && carbScrewVar == null && racingCarbVars.Count == 0) ||
                alternatorBeltVar == null || rockerFsm == null || engineTempVar == null ||
                oilPressureVar == null || (batteryChargeVar == null && batteryVoltsVar == null))
            {
                rescanCooldown -= Time.unscaledDeltaTime;
                if (rescanCooldown <= 0f)
                {
                    rescanCooldown = 2.0f;
                    try { DiscoverTuningFsms(); } catch { }
                }
            }

            RefreshReadout();
        }

        public void FixedUpdate()
        {
            Update(true);
        }

        public void RefreshReadout()
        {
            Readout.VehicleName = TargetVehicleName;
            Readout.VehicleFound = vehicleObj != null;
            if (vehicleObj == null) return;

            try
            {
                Rigidbody rb = vehicleObj.GetComponent<Rigidbody>();
                if (rb != null) Readout.SpeedKmh = rb.velocity.magnitude * 3.6f;

                if (drivetrain != null)
                {
                    Readout.Rpm = ReflectionHelper.GetFloat(drivetrain, 0f, "rpm");
                    Readout.Gear = FormatGear(ReflectionHelper.GetInt(drivetrain, 1, "gear"));

                    float dtFinal = ReflectionHelper.GetFloat(drivetrain, 0f, "finalDriveRatio");
                    Readout.FinalDriveRatio = (dtFinal > 0.1f && dtFinal < 20f) ? dtFinal : 0f;
                }

                if (finalGearFsm != null && Readout.FinalDriveRatio <= 0.01f)
                {
                    FsmFloat fg = FsmHelper.FindFsmFloat(finalGearFsm, "Ratio", "FinalDrive", "GearRatio");
                    if (fg != null && fg.Value > 0.1f && fg.Value < 20f)
                        Readout.FinalDriveRatio = fg.Value;
                }

                Readout.EngineTemp = engineTempVar != null ? engineTempVar.Value : 0f;
                Readout.OilPressure = oilPressureVar != null ? oilPressureVar.Value : 0f;

                // Battery: convert to Volts or mark DEAD cleanly
                bool deadFlag = batteryDeadVar != null && batteryDeadVar.Value;
                if (batteryVoltsVar != null && !float.IsNaN(batteryVoltsVar.Value) &&
                    batteryVoltsVar.Value > 0.1f && batteryVoltsVar.Value <= 16.5f)
                {
                    Readout.HasBatteryData = true;
                    Readout.BatteryDeadFlag = deadFlag;
                    Readout.BatteryCharge = batteryVoltsVar.Value;
                }
                else if (batteryChargeVar != null)
                {
                    Readout.HasBatteryData = true;
                    float raw = batteryChargeVar.Value;
                    if (float.IsNaN(raw) || deadFlag || raw <= 0.1f || raw >= 145.0f)
                    {
                        Readout.BatteryDeadFlag = true;
                        Readout.BatteryCharge = 0f;
                    }
                    else if (raw <= 16.5f)
                    {
                        Readout.BatteryDeadFlag = false;
                        Readout.BatteryCharge = raw;
                    }
                    else if (raw >= 100.0f)
                    {
                        // MSC 100..144 internal charge scale -> Volts (100=12.8V, 120=12.1V, 136=11.5V)
                        Readout.BatteryDeadFlag = false;
                        Readout.BatteryCharge = Mathf.Clamp(12.8f - ((raw - 100f) * 0.036f), 10.5f, 12.8f);
                    }
                    else
                    {
                        // Percentage 0..100 -> Volts
                        Readout.BatteryDeadFlag = false;
                        Readout.BatteryCharge = Mathf.Clamp(10.5f + (raw / 100f) * 2.3f, 10.5f, 12.8f);
                    }
                }
                else if (batteryVoltsVar != null)
                {
                    Readout.HasBatteryData = true;
                    Readout.BatteryDeadFlag = deadFlag || float.IsNaN(batteryVoltsVar.Value) || batteryVoltsVar.Value <= 0.1f;
                    Readout.BatteryCharge = batteryVoltsVar.Value;
                }
                else
                {
                    Readout.HasBatteryData = false;
                }

                Readout.HasCamshaftData = camshaftFsm != null && camshaftVar != null;
                if (Readout.HasCamshaftData) Readout.CamshaftAngleDeg = camshaftVar.Value;

                Readout.HasDistributorData = distributorFsm != null && distributorVar != null;
                if (Readout.HasDistributorData) Readout.DistributorAngleDeg = distributorVar.Value;

                if (afrLiveVar != null && afrLiveVar.Value > 1.0f)
                {
                    Readout.HasCarburetorData = true;
                    Readout.CarburetorAfr = afrLiveVar.Value;
                }
                else if (carbScrewVar != null && carbScrewVar.Value > 1.0f)
                {
                    Readout.HasCarburetorData = true;
                    Readout.CarburetorAfr = carbScrewVar.Value;
                }
                else if (racingCarbVars.Count > 0)
                {
                    float sum = 0f;
                    for (int i = 0; i < racingCarbVars.Count; i++) sum += racingCarbVars[i].Value;
                    Readout.HasCarburetorData = true;
                    Readout.CarburetorAfr = sum / racingCarbVars.Count;
                }
                else if (afrLiveVar != null)
                {
                    Readout.HasCarburetorData = true;
                    Readout.CarburetorAfr = afrLiveVar.Value;
                }
                else
                {
                    Readout.HasCarburetorData = false;
                }

                Readout.HasAlternatorBeltData = alternatorBeltFsm != null && alternatorBeltVar != null;
                if (Readout.HasAlternatorBeltData) Readout.AlternatorBeltTension = alternatorBeltVar.Value;

                // Rocker Shaft 8 valves
                Readout.HasRockerData = rockerFsm != null;
                if (Readout.HasRockerData)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        Readout.IntakeValves[i] = intakeVars[i] != null ? intakeVars[i].Value : 0f;
                        Readout.ExhaustValves[i] = exhaustVars[i] != null ? exhaustVars[i].Value : 0f;
                    }
                }

                // Suspension & Springs
                bool hasValidWheel = wheelColliders.Count >= 4 && wheelColliders[0] != null && wheelColliders[2] != null;
                Readout.HasSuspensionData = frontAxleObj != null || rearAxleObj != null || hasValidWheel;
                if (frontAxleObj != null)
                {
                    Readout.FrontSpringRate = ReflectionHelper.GetFloat(frontAxleObj, 0f, "springRate", "suspensionRate");
                    Readout.FrontBump = ReflectionHelper.GetFloat(frontAxleObj, 0f, "bumpRate", "shockRate", "damper");
                    Readout.FrontRebound = ReflectionHelper.GetFloat(frontAxleObj, 0f, "reboundRate", "shockRate", "damper");
                    Readout.FrontTravel = ReflectionHelper.GetFloat(frontAxleObj, 0f, "suspensionTravel");
                    Readout.FrontAntiRoll = ReflectionHelper.GetFloat(frontAxleObj, 0f, "antiRollBarRate");
                    Readout.FrontCamber = ReflectionHelper.GetFloat(frontAxleObj, 0f, "camber");
                }
                if (rearAxleObj != null)
                {
                    Readout.RearSpringRate = ReflectionHelper.GetFloat(rearAxleObj, 0f, "springRate", "suspensionRate");
                    Readout.RearBump = ReflectionHelper.GetFloat(rearAxleObj, 0f, "bumpRate", "shockRate", "damper");
                    Readout.RearRebound = ReflectionHelper.GetFloat(rearAxleObj, 0f, "reboundRate", "shockRate", "damper");
                    Readout.RearTravel = ReflectionHelper.GetFloat(rearAxleObj, 0f, "suspensionTravel");
                    Readout.RearAntiRoll = ReflectionHelper.GetFloat(rearAxleObj, 0f, "antiRollBarRate");
                    Readout.RearCamber = ReflectionHelper.GetFloat(rearAxleObj, 0f, "camber");
                }

                if (hasValidWheel && Readout.FrontSpringRate <= 0.01f)
                {
                    Readout.FrontSpringRate = wheelColliders[0].suspensionSpring.spring;
                    Readout.FrontBump = wheelColliders[0].suspensionSpring.damper;
                    Readout.FrontRebound = wheelColliders[0].suspensionSpring.damper;
                    Readout.FrontTravel = wheelColliders[0].suspensionDistance;

                    Readout.RearSpringRate = wheelColliders[2].suspensionSpring.spring;
                    Readout.RearBump = wheelColliders[2].suspensionSpring.damper;
                    Readout.RearRebound = wheelColliders[2].suspensionSpring.damper;
                    Readout.RearTravel = wheelColliders[2].suspensionDistance;
                }

                for (int i = 0; i < suspensionFsms.Count; i++)
                {
                    PlayMakerFSM sf = suspensionFsms[i];
                    if (sf == null) continue;
                    bool isFront = sf.gameObject.name.IndexOf("Front", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   sf.gameObject.name.IndexOf("FL", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   sf.gameObject.name.IndexOf("FR", StringComparison.OrdinalIgnoreCase) >= 0;

                    FsmFloat bump = FsmHelper.FindFsmFloat(sf, "Bump", "Compression");
                    FsmFloat reb = FsmHelper.FindFsmFloat(sf, "Rebound", "Extension");
                    if (isFront)
                    {
                        if (bump != null) Readout.FrontBump = bump.Value;
                        if (reb != null) Readout.FrontRebound = reb.Value;
                    }
                    else
                    {
                        if (bump != null) Readout.RearBump = bump.Value;
                        if (reb != null) Readout.RearRebound = reb.Value;
                    }
                }
            }
            catch
            {
                // Silently ignore transient errors during game scene resets
            }
        }

        private static string FormatGear(int gearIndex)
        {
            switch (gearIndex)
            {
                case 0: return "R";
                case 1: return "N";
                default: return (gearIndex - 1).ToString();
            }
        }
    }
}
