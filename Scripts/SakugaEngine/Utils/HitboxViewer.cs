using Godot;
using SakugaEngine.Collision;
using SakugaEngine.Game;
using SakugaEngine.Global;

namespace SakugaEngine.Utils
{
    public partial class HitboxViewer : Node3D
    {
        [Export] private Sprite3D[] hitboxGraphics;
        [Export] private PhysicsBody body;

        public override void _Ready()
        {
            //Exported node arrays arrive null from an exported pack; boxes are children.
            if (hitboxGraphics != null && hitboxGraphics.Length > 0) return;
            var found = new System.Collections.Generic.List<Sprite3D>();
            foreach (Node child in GetChildren())
                if (child is Sprite3D sprite) found.Add(sprite);
            if (found.Count > 0) hitboxGraphics = found.ToArray();
        }

        public override void _Process(double delta)
        {
            if (body == null) return;

            //The player's toggle only counts in a mode that allows hitboxes at all, so a Versus
            //match cannot show them whatever state the flag was left in.
            Visible = GameManager.Instance != null
                && GameManager.Instance.ShowHitboxes
                && GameManager.Instance.Match != null
                && GameManager.Instance.Match.SelectedModeSettings != null
                && GameManager.Instance.Match.SelectedModeSettings.AllowShowHitboxes;
            GlobalPosition = GlobalFunctions.ToScaledVector3(body.FixedPosition);
            GlobalRotation = Vector3.Zero;

            UpdateHitboxes();
            UpdatePushbox();
        }

        public void UpdateHitboxes()
        {
            if (hitboxGraphics == null) return;
            for(int j = 0; j < hitboxGraphics.Length; j++)
            {
                if (body.CurrentHitbox == null || body.CurrentHitbox.HitboxData == null || body.CurrentHitbox.HitboxData.Hitboxes == null || j >= body.CurrentHitbox.HitboxData.Hitboxes.Length)
                    hitboxGraphics[j].Hide();
                else
                {
                    hitboxGraphics[j].Visible = body.Hitboxes[j].Active;

                    switch (body.CurrentHitbox.HitboxData.Hitboxes[j].HitboxType)
                    {
                        case HitboxType.HURTBOX:
                            hitboxGraphics[j].SortingOffset = 1;
                            hitboxGraphics[j].Modulate = new Color(0.0f, 1.0f, 0.0f);
                            break;
                        case HitboxType.HITBOX:
                            hitboxGraphics[j].SortingOffset = 2;
                            hitboxGraphics[j].Modulate = new Color(1.0f, 0.0f, 0.0f);
                            break;
                        case HitboxType.PROJECTILE:
                            hitboxGraphics[j].SortingOffset = 2;
                            hitboxGraphics[j].Modulate = new Color(1.0f, 0.64f, 0.0f);
                            break;
                        case HitboxType.PROXIMITY_BLOCK:
                            hitboxGraphics[j].SortingOffset = 4;
                            hitboxGraphics[j].Modulate = new Color(1.0f, 0.0f, 1.0f);
                            break;
                        case HitboxType.THROW:
                            hitboxGraphics[j].SortingOffset = 2;
                            hitboxGraphics[j].Modulate = new Color(0.0f, 0.0f, 1.0f);
                            break;
                        case HitboxType.COUNTER:
                            hitboxGraphics[j].SortingOffset = 2;
                            hitboxGraphics[j].Modulate = new Color(0.5f, 0.5f, 0.5f);
                            break;
                        case HitboxType.DEFLECT:
                            hitboxGraphics[j].SortingOffset = 2;
                            hitboxGraphics[j].Modulate = new Color(1.0f, 0.0f, 0.5f);
                            break;
                        /*case Global.HitboxType.PARRY:
                            hitboxGraphics[j].SortingOffset = 2;
                            hitboxGraphics[j].Modulate = new Color(0.5f, 0.5f, 0.5f);
                            break;*/
                    }
                    hitboxGraphics[j].GlobalPosition = GlobalFunctions.ToScaledVector3(body.Hitboxes[j].Center);
                    hitboxGraphics[j].Scale = GlobalFunctions.ToScaledVector3(body.Hitboxes[j].Size, 1f);
                }
            }
        }

        public void UpdatePushbox()
        {
            if (hitboxGraphics == null || hitboxGraphics.Length == 0) return;
            int collisionViewer = hitboxGraphics.Length - 1;
            hitboxGraphics[collisionViewer].Visible = body.Pushbox.Active;
            hitboxGraphics[collisionViewer].SortingOffset = 3;
            hitboxGraphics[collisionViewer].Modulate = new Color(1.0f, 1.0f, 0.0f);
            hitboxGraphics[collisionViewer].GlobalPosition = GlobalFunctions.ToScaledVector3(body.Pushbox.Center);
            hitboxGraphics[collisionViewer].Scale = GlobalFunctions.ToScaledVector3(body.Pushbox.Size, 1f);
        }
    }
}
