using System;

namespace LiveTuningHUD.Models
{
    /// <summary>
    /// Target tuning guide mode shown in the F9 Live Tuning Monitor HUD.
    /// Inspection: Targets needed to pass Lindell inspection (emissions, carb, tires, safety).
    /// Power: Targets for maximum naturally aspirated power and safe nitrous oxide (NOS) injection.
    /// </summary>
    public enum TuningGoalMode
    {
        Inspection = 0,
        Power = 1
    }

    /// <summary>
    /// Size presets for the Live Tuning HUD window in MSCLoader settings.
    /// </summary>
    public enum HudSizePreset
    {
        Compact = 0, // Smallest footprint (320px wide)
        Normal = 1,  // Balanced default (400px wide)
        Large = 2    // Spacious view (480px wide)
    }

    /// <summary>
    /// Live snapshot of Satsuma engine, drivetrain, electrical, and suspension telemetry.
    /// Purely read-only data structure updated each frame by VehicleTuningManager.
    /// </summary>
    public class LiveTuningReadout
    {
        // Vehicle identification
        public bool VehicleFound;
        public string VehicleName = "SATSUMA";

        // Drivetrain & dynamics
        public float SpeedKmh;
        public string Gear = "N";
        public float Rpm;
        public float FinalDriveRatio;

        // Thermal & lubrication
        public float EngineTemp;
        public float OilPressure;

        // Electrical & battery
        public bool HasBatteryData;
        public float BatteryCharge;      // Rendered as Volts (e.g. 12.6V)
        public float BatteryMaxCharge;
        public bool BatteryDeadFlag;     // True if battery is permanently dead or depleted

        // Timing & ignition
        public bool HasCamshaftData;
        public float CamshaftAngleDeg;   // Target 0.0 deg (aligned gears)

        public bool HasDistributorData;
        public float DistributorAngleDeg; // NA target 14.8-15.0 deg / NOS target 11.0-13.0 deg

        // Fueling & intake
        public bool HasCarburetorData;
        public float CarburetorAfr;      // Inspection target 14.7-15.0 / Power target 13.1:1

        // Accessory belts
        public bool HasAlternatorBeltData;
        public float AlternatorBeltTension; // Sweet spot ~7.0 (2 clicks loose from full tight)

        // Rocker shaft 8 valves (Cylinder 1 to 4)
        public bool HasRockerData;
        public readonly float[] IntakeValves = new float[4];   // Target: 8.00 (7.0 - 8.5 OK)
        public readonly float[] ExhaustValves = new float[4];  // Target: 7.00 (6.5 - 7.5 OK)

        // Suspension & dampers (Axles & Rally Struts)
        public bool HasSuspensionData;
        public float FrontSpringRate;
        public float FrontAntiRoll;
        public float FrontBump;
        public float FrontRebound;
        public float FrontTravel;
        public float FrontCamber;
        public float RearSpringRate;
        public float RearAntiRoll;
        public float RearBump;
        public float RearRebound;
        public float RearTravel;
        public float RearCamber;
    }
}
