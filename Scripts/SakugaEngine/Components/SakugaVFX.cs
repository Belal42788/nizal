using Godot;
using SakugaEngine.GameState;
using SakugaEngine.Global;
using MessagePack;

namespace SakugaEngine
{
    [GlobalClass]
    public partial class SakugaVFX : SakugaNode
    {
        private SakugaActor _master;
        [ExportCategory("Settings")]
        [Export] private int Duration;
        [Export] private AnimationPlayer Player;
        [Export] private Node3D Graphics;
        [Export] private string AnimationName;
        [Export] private SoundQueue Sound;
        public bool AttachedToOwner;
        public Vector2I FixedPosition;
        public int Frame;
        public int Side;

        SakugaVFX actor;
        private SakugaVFXState State;

        public void SetMaster(SakugaActor newMaster) => _master = newMaster;
        public SakugaActor GetMaster() => _master;

        static readonly System.Collections.Generic.HashSet<string> _reportedUnresolved = new System.Collections.Generic.HashSet<string>();

        //A pooled VFX is built with Instantiate() and added to the game, and exported
        //node references on such an object can come back null. Resolve the declared
        //paths once the node is in the tree, before the first render.
        public override void _Ready()
        {
            base._Ready();
            if (Graphics == null) Graphics = GetNodeOrNull<Node3D>("Graphics");
            if (Player == null) Player = GetNodeOrNull<AnimationPlayer>("Graphics/Visuals/AnimationPlayer");
            if (Sound == null) Sound = GetNodeOrNull<SoundQueue>("SFX");
        }

        public override void Render()
        {
            //A VFX that cannot draw reports once and costs the rest of the frame nothing.
            if (Graphics == null || Player == null)
            {
                //Hide it as well as skipping the work: a pooled visual that cannot be
                //animated would otherwise stay visible wherever its last life left it.
                if (Graphics != null) Graphics.Visible = false;
                if (_reportedUnresolved.Add(Name.ToString()))
                    GD.PushWarning($"[NIZAL] VFX {Name} cannot draw: graphicsNull={Graphics == null} playerNull={Player == null}");
                return;
            }
            Graphics.Visible = IsActive;
            if (!IsActive) return;
            
            Vector2I pos = FixedPosition;
            if (AttachedToOwner) pos = _master.Body.FixedPosition + new Vector2I(FixedPosition.X, FixedPosition.Y);
            Graphics.GlobalPosition = GlobalFunctions.ToScaledVector3(pos);
            Graphics.GlobalRotation = Vector3.Zero;
            Graphics.Scale = new Vector3(Side, 1, 1);
            
            Player.Play(AnimationName);
            Player.Seek((Duration - Frame) / (float)GlobalVariables.TicksPerSecond, true);
        }

        public override void Initialize(uint id)
        {
            base.Initialize(id);
            actor = this;
            FixedPosition = Vector2I.Zero;
            Side = 0;
            Frame = -1;
        }

        public void Reset()
        {
            IsActive = StartActive;
            FixedPosition = Vector2I.Zero;
            Side = 0;
            Frame = -1;
        }

        public void Spawn(Vector2I origin, int side, bool attached)
        {
            AttachedToOwner = attached;
            FixedPosition = origin;
            Side = side;
            Frame = Duration;
            if (AttachedToOwner)
            {
                FixedPosition -= new Vector2I(_master.Body.FixedPosition.X, _master.Body.FixedPosition.Y);
            } 
            if (Sound != null)
            {
                Sound.SimpleQueueSound();
            }
            IsActive = true;
        }

        public override void LateTick()
        {
            if (!IsActive) return;

            Frame--;
            if (Frame < 0) { IsActive = false;  return; }
        }

        public override byte[] GetStateData()
        {
            State.GetStateData(ref actor);
            return MessagePackSerializer.Serialize(State);
        }
		public override void SetStateData(byte[] stateBuffer)
        {
            State = MessagePackSerializer.Deserialize<SakugaVFXState>(stateBuffer);
            State.SetStateData(ref actor);
        }
    }
}
