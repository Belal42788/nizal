using Godot;
using SakugaEngine.Global;

namespace SakugaEngine
{
    public partial class FighterCamera : Camera3D
    {
        // --- Camera zoom behaviour -------------------------------------------------
        // ConstantFighterScale = true  : pixel-era behaviour. The foreground camera's size
        //   is pinned to NearCharCamSize, so fighters always render at the same size (about
        //   48% of frame height) however far apart they are, and the camera only pans. This
        //   is what SF II and KOF98 do, and it avoids scaling pixel art by non-integer factors.
        // ConstantFighterScale = false : the size is computed from camera distance again, but
        //   clamped to CappedZoomSize so it can never grow past that. This is the capped-zoom
        //   option kept for later; flipping this flag is the only edit needed to get it.
        private const bool ConstantFighterScale = true;
        private const float NearCharCamSize = 3.062f;  // fixed size: charCam.Size at the near camera
        private const float CappedZoomSize  = 4.000f;

        private int _shakeTicks;
        private int _shakeTotal;
        private float _shakeAmplitude;  // option (b): distance-based, clamped here
        // ---------------------------------------------------------------------------

        [Export] private AudioListener3D Listener;
        [Export] public CameraFocus CurrentFocus = CameraFocus.CENTER;
        [Export] public Vector3 nearOffset = new Vector3(2.7f, 1.4f, 6.5f), farOffset = new Vector3(7.25f, 3.35f, 16.0f);
        [Export] public float nearDistance = 4.0f, farDistance = 16.0f;
        [Export] public float nearFlatOffset = 0.25f, farFlatOffset = 0.62f;

        private Camera3D charCam;

        const float DELTA = 10f / GlobalVariables.TicksPerSecond;

        /// <summary>Short decaying offset on the camera. Amplitude is in world units, ticks at 60/s.</summary>
        public void Shake(float amplitude, int ticks)
        {
            if (ticks <= 0 || amplitude <= 0f) return;
            // A newer, stronger shake replaces the old one rather than stacking
            if (ticks < _shakeTicks && amplitude <= _shakeAmplitude) return;
            _shakeAmplitude = amplitude;
            _shakeTotal = ticks;
            _shakeTicks = ticks;
        }

        float _wallLimit = GlobalFunctions.ToScaledFloat(GlobalVariables.WallLimit);
        float _ceilingLimit = GlobalFunctions.ToScaledFloat(GlobalVariables.CeilingLimit);
        float _groundLimit = 0f;

        public override void _Ready()
        {
            charCam = GetNode<Camera3D>("../CanvasLayer/ViewportContainer/Viewport_Foreground/CharacterCamera");
        }

        public void UpdateCamera(SakugaActor player1, SakugaActor player2)
        {
            if (player1 == null || player2 == null) return;

            Vector3 _p1Position = GlobalFunctions.ToScaledVector3(player1.Body.FixedPosition);
            Vector3 _p2Position = GlobalFunctions.ToScaledVector3(player2.Body.FixedPosition);

            float playerDistance = Mathf.Clamp(Mathf.Abs(_p2Position.X - _p1Position.X), nearDistance, farDistance);
            // With a fixed fighter scale the camera keeps the near framing and only pans, so
            // the distance-based blend is pinned to zero. Otherwise it interpolates as before.
            float pl = ConstantFighterScale
                ? 0f
                : (playerDistance - nearDistance) / (farDistance - nearDistance);

            float FinalYOffset = nearOffset.Y;
            float FinalZOffset = -nearOffset.Z;
            float BoundsAdd = nearOffset.X;
            float FlatOffset = nearFlatOffset;

            float finalCamY = FinalYOffset;
            float actualCenter = (_p1Position.X + _p2Position.X) / 2;
            switch (CurrentFocus)
            {
                case CameraFocus.CENTER:
                    FinalYOffset = Mathf.Lerp(nearOffset.Y, farOffset.Y, pl);
                    FinalZOffset = Mathf.Lerp(-nearOffset.Z, -farOffset.Z, pl);
                    // A fixed-size camera pans across the whole arena, so it must not be held
                    // back from the edges; a zooming camera keeps the original inset.
                    BoundsAdd = ConstantFighterScale
                        ? 0f
                        : Mathf.Lerp(nearOffset.X, farOffset.X, pl);
                    FlatOffset = Mathf.Lerp(nearFlatOffset, farFlatOffset, pl);

                    //actualCenter = (_p1Position.X + _p2Position.X) / 2;
                    if (Mathf.Max(_p1Position.Y, _p2Position.Y) >= FinalYOffset)
                        finalCamY = Mathf.Max(_p1Position.Y, _p2Position.Y);
                    break;
                case CameraFocus.PLAYER1:
                    //pl = nearDistance;
                    actualCenter = _p1Position.X;
                    if (_p1Position.Y >= FinalYOffset)
                        finalCamY = _p1Position.Y;
                    break;
                case CameraFocus.PLAYER2:
                    //pl = nearDistance;
                    actualCenter = _p2Position.X;
                    if (_p2Position.Y >= FinalYOffset)
                        finalCamY = _p2Position.Y;
                    break;
                default:
                    break;
            }

            // The arena is wider than a 16:9 view but narrower than a 19.5:9 phone view.
            // Pan with the fighters only as far as the view edge needs to reach a wall:
            // on the phone the whole arena is already visible and the camera stays pinned,
            // on narrower screens it follows instead of leaving a fighter off-screen.
            if (ConstantFighterScale)
            {
                Vector2 viewSize = GetViewport().GetVisibleRect().Size;
                float aspect = viewSize.Y > 0 ? viewSize.X / viewSize.Y : 16f / 9f;
                float viewHalfWidth = Mathf.Tan(Mathf.DegToRad(Fov) / 2f) * nearOffset.Z * aspect;
                float panLimit = Mathf.Max(_wallLimit - viewHalfWidth, 0f);
                actualCenter = Mathf.Clamp(actualCenter, -panLimit, panLimit);
            }

            Vector3 newCamPosition = new Vector3(actualCenter, finalCamY, 0);
            var clampedCamPosition = new Vector3(
                Mathf.Clamp(newCamPosition.X, -_wallLimit + BoundsAdd, _wallLimit - BoundsAdd),
                Mathf.Clamp(newCamPosition.Y, _groundLimit + FinalYOffset, _ceilingLimit - FinalYOffset),
                0
            );
            Position = new Vector3(
                Mathf.Clamp(Mathf.Lerp(Position.X, newCamPosition.X, DELTA), -_wallLimit + BoundsAdd, _wallLimit - BoundsAdd),
                Mathf.Clamp(Mathf.Lerp(Position.Y, newCamPosition.Y, DELTA), _groundLimit + FinalYOffset, _ceilingLimit - FinalYOffset),
                -FinalZOffset);

            //Impact shake: a few pixels of offset that decays to nothing, applied after the
            //normal placement so it can never fight the wall clamp above.
            if (_shakeTicks > 0)
            {
                _shakeTicks--;
                float falloff = _shakeTicks / (float)Mathf.Max(_shakeTotal, 1);
                float amp = _shakeAmplitude * falloff;
                Position = new Vector3(
                    Position.X + (float)GD.RandRange(-amp, amp),
                    Position.Y + (float)GD.RandRange(-amp * 0.6f, amp * 0.6f),
                    Position.Z);
            }
            
            if (charCam != null)
            {
                charCam.GlobalTransform = GlobalTransform;
                
                var dist = GlobalPosition.DistanceTo(clampedCamPosition);
                switch (Projection)
                {
                    case ProjectionType.Perspective:
                        switch (charCam.Projection)
                        {
                            case ProjectionType.Perspective:
                                charCam.Fov = Fov;
                                break;
                            default:
                                charCam.Size = ConstantFighterScale
                                    ? NearCharCamSize
                                    : Mathf.Min(dist * Mathf.Tan(Mathf.DegToRad(Fov * 2) / 2) - FlatOffset, CappedZoomSize);
                                break;
                        }
                        break;
                    default:
                        charCam.Projection = Projection;
                        Size = Position.Z;
                        charCam.Size = Size;
                        break;
                }
            }
            
            if (Listener != null) Listener.GlobalPosition = new Vector3(Position.X, Position.Y, 0);
        }
    }
}
