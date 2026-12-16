using Godot;
using SakugaEngine.Global;
using SakugaEngine.Resources;

namespace SakugaEngine
{
    [GlobalClass]
    public partial class SakugaProrations : Node
    {
        public ushort BaseAttack;
        public ushort BaseDefense;

        public ushort CurrentAttack;
        public ushort CurrentDefense;

        public ushort CurrentDamageScaling;
        public ushort CurrentBaseDamageScaling;
        public ushort CurrentCornerDamageScaling;

        public ushort CurrentSameMoveProration;
        public ushort CurrentGravityProration;
        public ushort CurrentHitstunProration;

        public byte GravityDecayFactor = 0;
        public byte HitstunDecayFactor = 0;
        //How many hits deep the current combo is. Reset with the rest of the prorations, which
        //happens when the fighter returns to neutral.
        public int ComboHits = 0;

        public ushort SelectDamageScaling(bool condition) => condition ? CurrentCornerDamageScaling : CurrentBaseDamageScaling;

        public void Initialize(DataContainer data)
        {
            BaseAttack = data.BaseAttack;
            BaseDefense = data.BaseDefense;
            CurrentAttack = BaseAttack;
            CurrentDefense = BaseDefense;

            ResetProrations();
        }

        public void UpdateDamageScaling(bool condition)
        {
            CurrentDamageScaling = SelectDamageScaling(condition);
        }

        public void RemoveDamageScaling(ushort value)
        {
            //The combo curve: nothing off the first hit, 5 off the second, 15 off each one after
            //that, and never below the floor. The per-move value is kept for the moves that ask for
            //a bigger step than the curve gives them.
            ComboHits++;
            ushort loss = ComboHits <= 1 ? (ushort)0 : (ushort)(ComboHits == 2 ? 5 : value);

            if (CurrentBaseDamageScaling - loss < GlobalVariables.MinComboDamageScaling)
                CurrentBaseDamageScaling = GlobalVariables.MinComboDamageScaling;
            else CurrentBaseDamageScaling -= loss;

            if (CurrentCornerDamageScaling - loss < GlobalVariables.MinComboDamageScaling)
                CurrentCornerDamageScaling = GlobalVariables.MinComboDamageScaling;
            else CurrentCornerDamageScaling -= loss;
        }

        public void ResetDamageScaling()
        {
            CurrentBaseDamageScaling = GlobalVariables.BaseMaxDamageScaling;
            CurrentCornerDamageScaling = GlobalVariables.CornerMaxDamageScaling;
        }

        public void ResetProrations()
        {
            ResetDamageScaling();

            CurrentSameMoveProration = 100;
            CurrentGravityProration = 100;
            CurrentHitstunProration = 100;

            GravityDecayFactor = 0;
            HitstunDecayFactor = 0;
            ComboHits = 0;
        }

        public int CalculateCompleteDamage(int damage, int attackValue, int defenseValue, ushort damageScalingLoss)
        {
            //Attack against defence is a ratio. It used to be a sum, attack + (defence - 100),
            //which meant a defender with more than 100 defence took more damage than a softer one,
            //and a low enough factor turned a hit into healing. At the data's own 100 and 100 both
            //forms agree, so nothing that ships today changes number.
            int damageFactor = defenseValue > 0 ? (attackValue * 100) / defenseValue : 0;
            var scaledDamage = (damage * CurrentDamageScaling) / 100;
            var finalDamage = (int)(scaledDamage * damageFactor / 100 * GlobalVariables.GlobalDamageScale);
            //A hit never heals, whatever the numbers say.
            if (finalDamage <= 0) return 0;

            RemoveDamageScaling(damageScalingLoss);
            return finalDamage;
        }
    }
}