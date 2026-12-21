namespace SakugaEngine.Global
{
    public static class GlobalVariables
    {
        //Global settings
        public const int TicksPerSecond = 60;
        public const int SubSteps = 2; // Discrete substeps for collisions
        public const int Delta = TicksPerSecond * SubSteps;
        public const int SimulationScale = 10000; //World units multiplied by this
        // Arena half-width. At 19092 the arena was 3.82 units inside a ~6.77 unit view on a
        // 19.5:9 phone, so over a fifth of the screen on each side was painted stage the
        // fighters could never reach. 30000 makes the arena 6.0 units, about 89% of that
        // view; FighterCamera pans on narrower aspects so the walls stay reachable there.
        public const int WallLimit = 30000;
        public const int CeilingLimit = 120000;
        public const int StartingPosition = 12500;
        public const int MaxPlayersDistance = 70000;
        public const int InputHistorySize = 16;
        public const int KaraCancelWindow = 3;
        public const int InstantBlockWindow = 3;
        public const int DefaultGravity = 3800;
        public const int DefaultAcceleration = 6000;
        public const int DefaultDeceleration = 4200;
        public const int DefaultFriction = 6700;
        public const int GravityDecay = 2500;
        //How many air hits may keep adding downward knockback before the decay stops growing. The
        //factor had no ceiling, so a long air combo turned every extra hit into another 2500 of
        //downward knockback and drove the target into the floor.
        public const int MaxGravityDecayFactor = 5;
        public const int HitstunDecayMinCombo = 8;

        public const uint MinHitstun = 8;
        public const uint DefaultBaseHitstop = 10;
        public const uint DefaultCounterHitstop = 14;
        public const uint DefaultClashHitstop = 20;
        public const uint DefaultArmorHitstop = 20;
        public const uint DefaultBlockHitstop = 10;
        public const uint DefaultThrowHitstop = 16;
        public const uint DefaultLongThrowHitstop = 30;
        public const uint FinalBlowHitstop = 60;
        //Meter income is a fraction of the damage that changed hands, not a flat amount per hit, so
        //a full bar costs the same whatever the ladder says. 7,500 damage dealt or taken fills it,
        //which puts the first super around the middle of a round. The flat 250-and-100-per-hit it
        //replaces needed about forty hits on a 10,000 gauge and never arrived inside 99 seconds.
        public const int DamagePerFullMeter = 7500;
        //A blocked hit pays both fighters half of what a clean hit would: the attacker half for
        //getting it blocked, the defender half for stopping it. One rate, in one place.
        public const int BlockMeterDivisor = 2;
        public const int DefaultSelfSuperGaugeGain = 250;
        public const int DefaultOpponentSuperGaugeGain = 100;
        public const int DefaultKnockbackDuration = 6;
        public const int ThrowEscapePushForce = 45000;
        //The combo damage curve, in percent of the move's own damage: full on the first hit, 95 on
        //the second, then 15 off each hit down to a floor of 50. The flat 15-per-hit subtraction it
        //replaces was a percentage of a 150-damage bar; on the 400/650/900 ladder it reached the old
        //10% floor by the seventh hit, which turned long combos into chip damage.
        public const ushort MinComboDamageScaling = 50;
        //Every point of damage in the game passes through this one multiplier, so round length can
        //be retuned by changing one number instead of editing sixteen moves.
        public const float GlobalDamageScale = 1.0f;
        public const ushort BaseMinDamageScaling = 10;
        public const ushort BaseMaxDamageScaling = 100;
        public const ushort CornerMinDamageScaling = 15;
        public const ushort CornerMaxDamageScaling = 110;
        public const uint GuardCrushHitstun = 40;

        public const int DefaultHitVFX = 0;
        public const int DefaultBlockVFX = 1;
        public const int DefaultClashVFX = 2;
        public const int DefaultArmorVFX = 3;
        public const int DefaultGuardCrushVFX = 3;

        public const uint MoveBufferLength = 10;
        public const uint NotificationDuration = 60;
    }
}