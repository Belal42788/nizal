using Godot;
using SakugaEngine.Global;

namespace SakugaEngine.Resources
{
    [GlobalClass]
    public partial class MoveXAction : FrameDataAction
    {
        [Export] private string FromConstants;
        [Export] private int Velocity;
        [Export] public bool UseInertia;
        [Export] public bool UseInput;
        //Walking only: the speed follows how far the touch stick is from the middle. A keyboard,
        //the CPU and every other input source leave the scale at full, so nothing else changes.
        [Export] public bool UseWalkSpeed;
        public override void Execute(ref SakugaActor Actor)
        {
            if (Actor.Body == null) return;
            if (Actor.OnKnockback()) return;

            int FinalValue = Velocity;

            if (FromConstants != null && FromConstants.Trim() != "")
            {
                bool hasKey = Actor.Data.CustomConstants.ContainsKey(FromConstants);
                if (GlobalFunctions.Assert(hasKey, "Constant value not found: " + FromConstants))
                    FinalValue = (int)Actor.Data.CustomConstants[FromConstants];
            }
                

            if (UseWalkSpeed && Actor.Inputs != null)
                FinalValue = (int)(FinalValue * Actor.Inputs.WalkScale);

            if (UseInput && Actor.Inputs != null)
            {
                int InputSide = 0;

                if (Actor.Inputs.IsBeingPressed(Actor.Inputs.CurrentHistory, PlayerInputs.RIGHT))
                    InputSide = 1;
                else if (Actor.Inputs.IsBeingPressed(Actor.Inputs.CurrentHistory, PlayerInputs.LEFT))
                    InputSide = -1;

                if (UseInertia)
                    Actor.Body.AddLateralAcceleration((int)FinalValue * InputSide);
                else
                    Actor.Body.SetLateralVelocity((int)FinalValue * InputSide);
                
                return;
            }

            if (UseInertia)
                Actor.Body.AddLateralAcceleration((int)FinalValue * Actor.InputSide());
            else
                Actor.Body.SetLateralVelocity((int)FinalValue * Actor.InputSide());
        }
    }
}