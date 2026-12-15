using Godot;
using SakugaEngine.Game;
using SakugaEngine.Global;

namespace SakugaEngine.Resources
{
    [GlobalClass]
    public partial class ThrowPivotAction : FrameDataAction
    {
        [Export] private Vector2I PivotPosition = Vector2I.Zero;
        [Export] private int ThrowReaction = -1;
        [Export] private bool EndThrow;

        public override void Execute(ref SakugaActor Actor)
        {
            if (Actor.CurrentGrabbedNodeID < 0) return;

            SakugaActor grabbedActor = GameManager.Instance.GetActor(Actor.CurrentGrabbedNodeID) as SakugaActor;
            if (grabbedActor == null) return;
            if (grabbedActor.Body == null) return;
            if (grabbedActor.HitstunType != HitstunType.GRABBED) return;
            int grabState = -1;
            if (ThrowReaction >= 0 && grabbedActor.StanceManager != null)
            {
                int[] reactions = grabbedActor.StanceManager.GetCurrentStance().HitReactions;
                if (reactions != null && ThrowReaction < reactions.Length) grabState = reactions[ThrowReaction];
            }
            if (grabState >= 0) grabbedActor.StateManager.PlayState(grabState, false);
            grabbedActor.Body.SetVelocity(Vector2I.Zero);
            grabbedActor.Body.MoveTo(Actor.Body.FixedPosition + PivotPosition * new Vector2I(Actor.Body.PlayerSide, 1));

            if (EndThrow) Actor.CurrentGrabbedNodeID = -1;
        }
    }
}
