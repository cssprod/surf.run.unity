// Every gameplay number of the simulation (data/tuning.json). All double, as
// on the web. Field names are the JSON keys in PascalCase; Keys lists the JSON
// keys in file order, and Get/Set address a field by its JSON key so loaders
// and a live tuning panel need no reflection (IL2CPP stripping safe).
namespace SurfRun.Sim
{
    public sealed class Tuning
    {
        public double TickHz;
        public double BarrelRadius;
        public double LipAngleDeg;
        public double WaveSpeed;
        public double StartLead;
        public double ReviveGap;
        public double ReviveGraceSec;
        public double RevivesPerRun;
        public double StartGap;
        public double MaxGap;
        public double TurnRateDeg;
        public double TurnSpeedFalloff;
        public double WavePushDeg;
        public double ClimbCost;
        public double DropGain;
        public double CruiseOffset;
        public double HighLineBonus;
        public double SpeedRelax;
        public double MinSpeedOffset;
        public double MaxSpeedOffset;
        public double StallRate;
        public double StallFloorOffset;
        public double LaunchMinOffset;
        public double LaunchVy;
        public double LaunchVyPerSpeed;
        public double AirGravity;
        public double SpinRateDeg;
        public double FlipRateDeg;
        public double LandToleranceDeg;
        public double PerfectLandDeg;
        public double LandBonus;
        public double LandThetaDeg;
        public double LandBoost;
        public double GrabScorePerSec;
        public double GrabMinTicks;
        public double ComboTime;
        public double ComboTimeMax;
        public double ComboStep;
        public double ComboMax;
        public double WaxTime;
        public double BarrelBonusGap;
        public double BarrelBonusPerSec;
        public double PickupHalfWidthDeg;
        public double RockHalfWidthDeg;
        public double KelpHalfWidthDeg;
        public double KelpSlow;
        public double StunTime;
        public double FoilTime;
        public double MagnetTime;
        public double NitroTime;
        public double NitroBoost;
        public double CloseOutSpeedMul;
        public double PearlValue;
        public double FlatBonus;
        public double TrickLevel;
        public double IceDriftDeg;
        public double IceHalfWidthDeg;
        public double JetskiAmpDeg;
        public double JetskiPeriod;
        public double SurferAmpDeg;
        public double SurferPeriod;
        public double CrashHalfWidthDeg;
        public double GustPushDeg;
        public double GustLen;
        public double BergPushDeg;
        public double BergLen;
        public double BoltMinThetaDeg;
        public double BoltTime;
        public double VentVy;
        public double VentHalfWidthDeg;
        public double EndlessBiomeLength;
        public double EndlessSpeedRamp;

        /// <summary>JSON keys of every field, in data/tuning.json order.</summary>
        public static readonly string[] Keys =
        {
            "tickHz",
            "barrelRadius",
            "lipAngleDeg",
            "waveSpeed",
            "startLead",
            "reviveGap",
            "reviveGraceSec",
            "revivesPerRun",
            "startGap",
            "maxGap",
            "turnRateDeg",
            "turnSpeedFalloff",
            "wavePushDeg",
            "climbCost",
            "dropGain",
            "cruiseOffset",
            "highLineBonus",
            "speedRelax",
            "minSpeedOffset",
            "maxSpeedOffset",
            "stallRate",
            "stallFloorOffset",
            "launchMinOffset",
            "launchVy",
            "launchVyPerSpeed",
            "airGravity",
            "spinRateDeg",
            "flipRateDeg",
            "landToleranceDeg",
            "perfectLandDeg",
            "landBonus",
            "landThetaDeg",
            "landBoost",
            "grabScorePerSec",
            "grabMinTicks",
            "comboTime",
            "comboTimeMax",
            "comboStep",
            "comboMax",
            "waxTime",
            "barrelBonusGap",
            "barrelBonusPerSec",
            "pickupHalfWidthDeg",
            "rockHalfWidthDeg",
            "kelpHalfWidthDeg",
            "kelpSlow",
            "stunTime",
            "foilTime",
            "magnetTime",
            "nitroTime",
            "nitroBoost",
            "closeOutSpeedMul",
            "pearlValue",
            "flatBonus",
            "trickLevel",
            "iceDriftDeg",
            "iceHalfWidthDeg",
            "jetskiAmpDeg",
            "jetskiPeriod",
            "surferAmpDeg",
            "surferPeriod",
            "crashHalfWidthDeg",
            "gustPushDeg",
            "gustLen",
            "bergPushDeg",
            "bergLen",
            "boltMinThetaDeg",
            "boltTime",
            "ventVy",
            "ventHalfWidthDeg",
            "endlessBiomeLength",
            "endlessSpeedRamp",
        };

        public Tuning Clone()
        {
            return (Tuning)MemberwiseClone();
        }

        /// <summary>Reads a field by JSON key. Returns false for an unknown key.</summary>
        public bool TryGet(string key, out double value)
        {
            switch (key)
            {
                case "tickHz": value = TickHz; return true;
                case "barrelRadius": value = BarrelRadius; return true;
                case "lipAngleDeg": value = LipAngleDeg; return true;
                case "waveSpeed": value = WaveSpeed; return true;
                case "startLead": value = StartLead; return true;
                case "reviveGap": value = ReviveGap; return true;
                case "reviveGraceSec": value = ReviveGraceSec; return true;
                case "revivesPerRun": value = RevivesPerRun; return true;
                case "startGap": value = StartGap; return true;
                case "maxGap": value = MaxGap; return true;
                case "turnRateDeg": value = TurnRateDeg; return true;
                case "turnSpeedFalloff": value = TurnSpeedFalloff; return true;
                case "wavePushDeg": value = WavePushDeg; return true;
                case "climbCost": value = ClimbCost; return true;
                case "dropGain": value = DropGain; return true;
                case "cruiseOffset": value = CruiseOffset; return true;
                case "highLineBonus": value = HighLineBonus; return true;
                case "speedRelax": value = SpeedRelax; return true;
                case "minSpeedOffset": value = MinSpeedOffset; return true;
                case "maxSpeedOffset": value = MaxSpeedOffset; return true;
                case "stallRate": value = StallRate; return true;
                case "stallFloorOffset": value = StallFloorOffset; return true;
                case "launchMinOffset": value = LaunchMinOffset; return true;
                case "launchVy": value = LaunchVy; return true;
                case "launchVyPerSpeed": value = LaunchVyPerSpeed; return true;
                case "airGravity": value = AirGravity; return true;
                case "spinRateDeg": value = SpinRateDeg; return true;
                case "flipRateDeg": value = FlipRateDeg; return true;
                case "landToleranceDeg": value = LandToleranceDeg; return true;
                case "perfectLandDeg": value = PerfectLandDeg; return true;
                case "landBonus": value = LandBonus; return true;
                case "landThetaDeg": value = LandThetaDeg; return true;
                case "landBoost": value = LandBoost; return true;
                case "grabScorePerSec": value = GrabScorePerSec; return true;
                case "grabMinTicks": value = GrabMinTicks; return true;
                case "comboTime": value = ComboTime; return true;
                case "comboTimeMax": value = ComboTimeMax; return true;
                case "comboStep": value = ComboStep; return true;
                case "comboMax": value = ComboMax; return true;
                case "waxTime": value = WaxTime; return true;
                case "barrelBonusGap": value = BarrelBonusGap; return true;
                case "barrelBonusPerSec": value = BarrelBonusPerSec; return true;
                case "pickupHalfWidthDeg": value = PickupHalfWidthDeg; return true;
                case "rockHalfWidthDeg": value = RockHalfWidthDeg; return true;
                case "kelpHalfWidthDeg": value = KelpHalfWidthDeg; return true;
                case "kelpSlow": value = KelpSlow; return true;
                case "stunTime": value = StunTime; return true;
                case "foilTime": value = FoilTime; return true;
                case "magnetTime": value = MagnetTime; return true;
                case "nitroTime": value = NitroTime; return true;
                case "nitroBoost": value = NitroBoost; return true;
                case "closeOutSpeedMul": value = CloseOutSpeedMul; return true;
                case "pearlValue": value = PearlValue; return true;
                case "flatBonus": value = FlatBonus; return true;
                case "trickLevel": value = TrickLevel; return true;
                case "iceDriftDeg": value = IceDriftDeg; return true;
                case "iceHalfWidthDeg": value = IceHalfWidthDeg; return true;
                case "jetskiAmpDeg": value = JetskiAmpDeg; return true;
                case "jetskiPeriod": value = JetskiPeriod; return true;
                case "surferAmpDeg": value = SurferAmpDeg; return true;
                case "surferPeriod": value = SurferPeriod; return true;
                case "crashHalfWidthDeg": value = CrashHalfWidthDeg; return true;
                case "gustPushDeg": value = GustPushDeg; return true;
                case "gustLen": value = GustLen; return true;
                case "bergPushDeg": value = BergPushDeg; return true;
                case "bergLen": value = BergLen; return true;
                case "boltMinThetaDeg": value = BoltMinThetaDeg; return true;
                case "boltTime": value = BoltTime; return true;
                case "ventVy": value = VentVy; return true;
                case "ventHalfWidthDeg": value = VentHalfWidthDeg; return true;
                case "endlessBiomeLength": value = EndlessBiomeLength; return true;
                case "endlessSpeedRamp": value = EndlessSpeedRamp; return true;
                default: value = 0; return false;
            }
        }

        /// <summary>Writes a field by JSON key. Returns false for an unknown key.</summary>
        public bool TrySet(string key, double value)
        {
            switch (key)
            {
                case "tickHz": TickHz = value; return true;
                case "barrelRadius": BarrelRadius = value; return true;
                case "lipAngleDeg": LipAngleDeg = value; return true;
                case "waveSpeed": WaveSpeed = value; return true;
                case "startLead": StartLead = value; return true;
                case "reviveGap": ReviveGap = value; return true;
                case "reviveGraceSec": ReviveGraceSec = value; return true;
                case "revivesPerRun": RevivesPerRun = value; return true;
                case "startGap": StartGap = value; return true;
                case "maxGap": MaxGap = value; return true;
                case "turnRateDeg": TurnRateDeg = value; return true;
                case "turnSpeedFalloff": TurnSpeedFalloff = value; return true;
                case "wavePushDeg": WavePushDeg = value; return true;
                case "climbCost": ClimbCost = value; return true;
                case "dropGain": DropGain = value; return true;
                case "cruiseOffset": CruiseOffset = value; return true;
                case "highLineBonus": HighLineBonus = value; return true;
                case "speedRelax": SpeedRelax = value; return true;
                case "minSpeedOffset": MinSpeedOffset = value; return true;
                case "maxSpeedOffset": MaxSpeedOffset = value; return true;
                case "stallRate": StallRate = value; return true;
                case "stallFloorOffset": StallFloorOffset = value; return true;
                case "launchMinOffset": LaunchMinOffset = value; return true;
                case "launchVy": LaunchVy = value; return true;
                case "launchVyPerSpeed": LaunchVyPerSpeed = value; return true;
                case "airGravity": AirGravity = value; return true;
                case "spinRateDeg": SpinRateDeg = value; return true;
                case "flipRateDeg": FlipRateDeg = value; return true;
                case "landToleranceDeg": LandToleranceDeg = value; return true;
                case "perfectLandDeg": PerfectLandDeg = value; return true;
                case "landBonus": LandBonus = value; return true;
                case "landThetaDeg": LandThetaDeg = value; return true;
                case "landBoost": LandBoost = value; return true;
                case "grabScorePerSec": GrabScorePerSec = value; return true;
                case "grabMinTicks": GrabMinTicks = value; return true;
                case "comboTime": ComboTime = value; return true;
                case "comboTimeMax": ComboTimeMax = value; return true;
                case "comboStep": ComboStep = value; return true;
                case "comboMax": ComboMax = value; return true;
                case "waxTime": WaxTime = value; return true;
                case "barrelBonusGap": BarrelBonusGap = value; return true;
                case "barrelBonusPerSec": BarrelBonusPerSec = value; return true;
                case "pickupHalfWidthDeg": PickupHalfWidthDeg = value; return true;
                case "rockHalfWidthDeg": RockHalfWidthDeg = value; return true;
                case "kelpHalfWidthDeg": KelpHalfWidthDeg = value; return true;
                case "kelpSlow": KelpSlow = value; return true;
                case "stunTime": StunTime = value; return true;
                case "foilTime": FoilTime = value; return true;
                case "magnetTime": MagnetTime = value; return true;
                case "nitroTime": NitroTime = value; return true;
                case "nitroBoost": NitroBoost = value; return true;
                case "closeOutSpeedMul": CloseOutSpeedMul = value; return true;
                case "pearlValue": PearlValue = value; return true;
                case "flatBonus": FlatBonus = value; return true;
                case "trickLevel": TrickLevel = value; return true;
                case "iceDriftDeg": IceDriftDeg = value; return true;
                case "iceHalfWidthDeg": IceHalfWidthDeg = value; return true;
                case "jetskiAmpDeg": JetskiAmpDeg = value; return true;
                case "jetskiPeriod": JetskiPeriod = value; return true;
                case "surferAmpDeg": SurferAmpDeg = value; return true;
                case "surferPeriod": SurferPeriod = value; return true;
                case "crashHalfWidthDeg": CrashHalfWidthDeg = value; return true;
                case "gustPushDeg": GustPushDeg = value; return true;
                case "gustLen": GustLen = value; return true;
                case "bergPushDeg": BergPushDeg = value; return true;
                case "bergLen": BergLen = value; return true;
                case "boltMinThetaDeg": BoltMinThetaDeg = value; return true;
                case "boltTime": BoltTime = value; return true;
                case "ventVy": VentVy = value; return true;
                case "ventHalfWidthDeg": VentHalfWidthDeg = value; return true;
                case "endlessBiomeLength": EndlessBiomeLength = value; return true;
                case "endlessSpeedRamp": EndlessSpeedRamp = value; return true;
                default: return false;
            }
        }

        public double Get(string key)
        {
            double v;
            if (!TryGet(key, out v)) throw new System.ArgumentException("unknown tuning key: " + key);
            return v;
        }

        public void Set(string key, double value)
        {
            if (!TrySet(key, value)) throw new System.ArgumentException("unknown tuning key: " + key);
        }

        /// <summary>True when every field is bit-identical (NaN-safe).</summary>
        public bool SameAs(Tuning other)
        {
            if (other == null) return false;
            foreach (var k in Keys)
            {
                if (System.BitConverter.DoubleToInt64Bits(Get(k)) != System.BitConverter.DoubleToInt64Bits(other.Get(k))) return false;
            }
            return true;
        }
    }
}
