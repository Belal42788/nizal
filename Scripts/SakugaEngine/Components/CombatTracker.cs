using Godot;

namespace SakugaEngine
{
    [GlobalClass]
    public partial class CombatTracker : Node
    {
        private SakugaActor _owner;
        public int HitCombo;
        public int LastDamage;
        public int CurrentCombo;
        public int HighestCombo;
        public int TotalFrames;
        public int FrameData;
        public int FrameAdvantage;
        public int HitFrame;
        public int StunAtHit;
        public int LastHitType;
        public bool invalidHit;

        public void Initialize(SakugaActor onwer)
        {
            _owner = onwer;
            HitCombo = 0;
            LastDamage = 0;
            CurrentCombo = 0;
            HighestCombo = 0;
            TotalFrames = 0;
            FrameData = 0;
            FrameAdvantage = 0;
            HitFrame = 0;
            StunAtHit = 0;
            LastHitType = 0;
            invalidHit = false;
        }
        //The combo belongs to the fighter who landed it. Both halves used to be written by one
        //call made on the defender, so the victim was credited with the combo it was taking and
        //the attacker's tracker only ever held frame advantage.
        public void UpdateCombo(int damage, int hitType, bool isInvalid = false, bool isCombo = true)
        {
            if (isInvalid)
                invalidHit = true;

            if (HitCombo == 0) CurrentCombo = 0;
            if (isCombo) HitCombo++;
            LastDamage = damage;
            CurrentCombo += damage;
            if (CurrentCombo > HighestCombo)
                HighestCombo = CurrentCombo;
            LastHitType = hitType;
        }

        //The stun side stays on the fighter who was hit: hitstun and frame advantage describe the
        //reaction, not the attack.
        public void UpdateStun(int hitFrame, int hitStun)
        {
            HitFrame = hitFrame;
            StunAtHit = hitStun;
            FrameAdvantage = HitFrame - StunAtHit;
        }

        public void UpdateFrameData()
        {
            bool corectStateType = _owner.StateManager.CurrentStateType() == Global.StateType.HIT_REACTION || _owner.StateManager.CurrentStateType() == Global.StateType.BLOCKING;
            int selectFrameOrigin = corectStateType ? (int)_owner.Hitstun.TimeLeft :
                                    (_owner.StateManager.GetCurrentState().AnimationData.Duration - _owner.StateManager.CurrentStateFrame);

            FrameData = _owner.StateManager.CurrentStateType() <= Global.StateType.MOVEMENT ? 0 : selectFrameOrigin;
        }

        public void Reset()
        {
            HitCombo = 0;
            //LastDamage = 0;
            //CurrentCombo = 0;
            invalidHit = false;
        }
    }
}
