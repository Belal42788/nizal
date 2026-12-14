# Nizal batch 2 draft - Gemini (items 2 and 3), generated against NoisyChain/Sakuga-Engine @ 9498cab

Gemini was given: GlobalFlags.cs, AIInput.cs, AIAction.cs, AIData.cs, AIBrain.cs excerpts, InputManager.cs excerpts, ConnectionUI.cs tail, Kaede_AIData.tres lines 120-310, Kaede_AI_Medium.tres lines 1-90.

قال Gemini
ITEM 2 — CPU specials, throws and recoveries
1. Scripts/SakugaEngine/Components/AIBrain.cs (diff)
Diff
--- a/Scripts/SakugaEngine/Components/AIBrain.cs
+++ b/Scripts/SakugaEngine/Components/AIBrain.cs
@@ -398,6 +398,8 @@
                 result |= PlayerInputs.FACE_C;
             if ((input.Buttons & ButtonInputs.FACE_D) > 0)
                 result |= PlayerInputs.FACE_D;
+            if ((input.Buttons & ButtonInputs.FACE_E) > 0)
+                result |= PlayerInputs.FACE_E;
 
             return result;
         }

2. Fighters/Kaede/AI/Kaede_AIData.tres (partial diff — missing lines 1–119 and 311+ of the file)

Because lines 1–119 (the ext_resource header and earlier SubResource definitions) and lines 311+ (the trailing SubResource definitions and the [resource] AIData block containing Actions = [...], HighBlockAction, LowBlockAction, ForwardRecoveryAction, BackRecoveryAction, and ThrowEscapeAction) were not included in the excerpts, the exact SubResource IDs, ext_resource IDs, and final Actions array indices cannot be verified without those lines.

Using the visible ext_resource IDs (ExtResource("1_81itq") for AIInput and ExtResource("2_aqndq") for AIAction), here is the exact .tres block replacement for the visible section (lines 120–310):

مقتطف الرمز
[sub_resource type="Resource" id="Resource_eqvtg"]
script = ExtResource("1_81itq")
Direction = 1
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_gdbfb"]
script = ExtResource("2_aqndq")
InputName = "Crouch"
Inputs = Array[Object]([SubResource("Resource_eqvtg")])
metadata/_custom_type_script = "uid://be0e6utc5xgk8"

[sub_resource type="Resource" id="Resource_0h5r0"]
script = ExtResource("1_81itq")
Direction = 3
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_hgi7w"]
script = ExtResource("2_aqndq")
InputName = "Crouch Block"
Inputs = Array[Object]([SubResource("Resource_0h5r0")])
metadata/_custom_type_script = "uid://be0e6utc5xgk8"

[sub_resource type="Resource" id="Resource_llcf8"]
script = ExtResource("1_81itq")
Buttons = 1
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_tup8d"]
script = ExtResource("1_81itq")
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_lvawa"]
script = ExtResource("2_aqndq")
InputName = "5A"
Inputs = Array[Object]([SubResource("Resource_llcf8"), SubResource("Resource_tup8d")])
metadata/_custom_type_script = "uid://be0e6utc5xgk8"

[sub_resource type="Resource" id="Resource_45o64"]
script = ExtResource("1_81itq")
Buttons = 2
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_kubv0"]
script = ExtResource("1_81itq")
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_2evro"]
script = ExtResource("2_aqndq")
InputName = "5B"
Inputs = Array[Object]([SubResource("Resource_45o64"), SubResource("Resource_kubv0")])
metadata/_custom_type_script = "uid://be0e6utc5xgk8"

[sub_resource type="Resource" id="Resource_0sybw"]
script = ExtResource("1_81itq")
Buttons = 4
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_r4yof"]
script = ExtResource("1_81itq")
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_c6cxd"]
script = ExtResource("2_aqndq")
InputName = "5C"
Inputs = Array[Object]([SubResource("Resource_0sybw"), SubResource("Resource_r4yof")])
metadata/_custom_type_script = "uid://be0e6utc5xgk8"

[sub_resource type="Resource" id="Resource_68wih"]
script = ExtResource("1_81itq")
Direction = 1
Buttons = 1
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_7x4su"]
script = ExtResource("1_81itq")
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_w5dcs"]
script = ExtResource("2_aqndq")
InputName = "2A"
Inputs = Array[Object]([SubResource("Resource_68wih"), SubResource("Resource_7x4su")])
metadata/_custom_type_script = "uid://be0e6utc5xgk8"

[sub_resource type="Resource" id="Resource_rr8jl"]
script = ExtResource("1_81itq")
Direction = 1
Buttons = 2
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_8bw65"]
script = ExtResource("1_81itq")
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_2k0q8"]
script = ExtResource("2_aqndq")
InputName = "2B"
Inputs = Array[Object]([SubResource("Resource_rr8jl"), SubResource("Resource_8bw65")])
metadata/_custom_type_script = "uid://be0e6utc5xgk8"

[sub_resource type="Resource" id="Resource_qbq5n"]
script = ExtResource("1_81itq")
Direction = 1
Buttons = 4
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_u8vcl"]
script = ExtResource("1_81itq")
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_upo2t"]
script = ExtResource("2_aqndq")
InputName = "2C"
Inputs = Array[Object]([SubResource("Resource_qbq5n"), SubResource("Resource_u8vcl")])
metadata/_custom_type_script = "uid://be0e6utc5xgk8"

[sub_resource type="Resource" id="Resource_fpj0s"]
script = ExtResource("1_81itq")
Buttons = 3
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_y7bdh"]
script = ExtResource("1_81itq")
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_g1b7r"]
script = ExtResource("2_aqndq")
InputName = "AB"
Inputs = Array[Object]([SubResource("Resource_fpj0s"), SubResource("Resource_y7bdh")])
metadata/_custom_type_script = "uid://be0e6utc5xgk8"

[sub_resource type="Resource" id="Resource_e_neutral_press"]
script = ExtResource("1_81itq")
Buttons = 16
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_e_neutral_rel"]
script = ExtResource("1_81itq")
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_ixsn1"]
script = ExtResource("2_aqndq")
InputName = "Fireball"
Inputs = Array[Object]([SubResource("Resource_e_neutral_press"), SubResource("Resource_e_neutral_rel")])
metadata/_custom_type_script = "uid://be0e6utc5xgk8"

[sub_resource type="Resource" id="Resource_e_fwd_press"]
script = ExtResource("1_81itq")
Direction = 4
Buttons = 16
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_e_fwd_rel"]
script = ExtResource("1_81itq")
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_hugxg"]
script = ExtResource("2_aqndq")
InputName = "Rekka"
Inputs = Array[Object]([SubResource("Resource_e_fwd_press"), SubResource("Resource_e_fwd_rel")])
metadata/_custom_type_script = "uid://be0e6utc5xgk8"

[sub_resource type="Resource" id="Resource_e_down_press"]
script = ExtResource("1_81itq")
Direction = 1
Buttons = 16
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_e_down_rel"]
script = ExtResource("1_81itq")
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_antiair_e"]
script = ExtResource("2_aqndq")
InputName = "AntiAir"
Inputs = Array[Object]([SubResource("Resource_e_down_press"), SubResource("Resource_e_down_rel")])
metadata/_custom_type_script = "uid://be0e6utc5xgk8"

[sub_resource type="Resource" id="Resource_e_back_press"]
script = ExtResource("1_81itq")
Direction = 2
Buttons = 16
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_e_back_rel"]
script = ExtResource("1_81itq")
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_super_e"]
script = ExtResource("2_aqndq")
InputName = "Super"
Inputs = Array[Object]([SubResource("Resource_e_back_press"), SubResource("Resource_e_back_rel")])
metadata/_custom_type_script = "uid://be0e6utc5xgk8"

[sub_resource type="Resource" id="Resource_charge_hold"]
script = ExtResource("1_81itq")
Direction = 2
Buttons = 4
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_charge_rel"]
script = ExtResource("1_81itq")
Direction = 4
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_charge_neutral"]
script = ExtResource("1_81itq")
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_charge_c"]
script = ExtResource("2_aqndq")
InputName = "ChargeC"
Inputs = Array[Object]([SubResource("Resource_charge_hold"), SubResource("Resource_charge_rel"), SubResource("Resource_charge_neutral")])
metadata/_custom_type_script = "uid://be0e6utc5xgk8"

[sub_resource type="Resource" id="Resource_throw_fwd_d"]
script = ExtResource("1_81itq")
Direction = 4
Buttons = 8
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_throw_rel"]
script = ExtResource("1_81itq")
metadata/_custom_type_script = "uid://qkcdnntram58"

[sub_resource type="Resource" id="Resource_throw_escape_action"]
script = ExtResource("2_aqndq")
InputName = "ThrowEscape"
Inputs = Array[Object]([SubResource("Resource_throw_fwd_d"), SubResource("Resource_throw_rel")])
metadata/_custom_type_script = "uid://be0e6utc5xgk8"


And in the [resource] section at the bottom of Fighters/Kaede/AI/Kaede_AIData.tres (lines 311+, not shown in excerpt), wire:

ForwardRecoveryAction = <index_of_Resource_lvawa> (5A)

BackRecoveryAction = <index_of_Resource_lvawa> (5A)

ThrowEscapeAction = <index_of_Resource_throw_escape_action> (ThrowEscape, Direction = 4, Buttons = 8 = RIGHT | FACE_D)

3. Fighters/Kaede/AI/Kaede_AI_Medium.tres (blocked by missing AICondition.cs / AIBehavior.cs and rest of file)

I cannot emit a valid .tres edit for Fighters/Kaede/AI/Kaede_AI_Medium.tres without:

Scripts/SakugaEngine/Resources/AI/AICondition.cs (exact property name and type for the meter condition, e.g., SuperGaugeRequired / Meter / Gauge — not present in any excerpt, and inventing property names is forbidden).

The rest of Fighters/Kaede/AI/Kaede_AI_Medium.tres (lines 91–end) and the full Actions array from Fighters/Kaede/AI/Kaede_AIData.tres (lines 1–119 and 311–end) so the ActionsList = PackedInt32Array(...) indices match the actual Actions indices.

ITEM 3 — five-button touch input
1. Scripts/SakugaEngine/Components/InputManager.cs (diff)
Diff
--- a/Scripts/SakugaEngine/Components/InputManager.cs
+++ b/Scripts/SakugaEngine/Components/InputManager.cs
@@ -16,6 +16,32 @@
             vCharge = 0;
             CurrentHistory = 0;
         }
+
+        public void InsertToHistory(PlayerInputs rawInput)
+        {
+            if (InputHistory == null || InputHistory.Length == 0) return;
+
+            if (InputHistory[CurrentHistory].rawInput == rawInput)
+            {
+                if (InputHistory[CurrentHistory].duration < ushort.MaxValue)
+                    InputHistory[CurrentHistory].duration++;
+            }
+            else
+            {
+                CurrentHistory = (CurrentHistory + 1) % InputHistory.Length;
+                InputHistory[CurrentHistory] = new InputRegistry
+                {
+                    rawInput = rawInput,
+                    duration = 1
+                };
+            }
+        }
+
+        public void InsertTouchFrame(PlayerInputs keyboardInput, TouchInputOverlay touchOverlay)
+        {
+            PlayerInputs touchWord = touchOverlay != null ? touchOverlay.ConsumeFrameWord() : PlayerInputs.NEUTRAL;
+            InsertToHistory(keyboardInput | touchWord);
+        }
 
         public bool CheckMotionInputs(MotionInputs motion, int side)
         {

2. Scripts/SakugaEngine/UI/TouchInputOverlay.cs (new file)
C#
using Godot;
using SakugaEngine.Global;
using System.Collections.Generic;

namespace SakugaEngine.UI
{
    [GlobalClass]
    public partial class TouchInputOverlay : Control
    {
        private const int BufferFrames = 10;
        private const float MinTargetDp = 48.0f;

        private readonly Dictionary<int, string> _activeTouches = new Dictionary<int, string>();
        private readonly Queue<PlayerInputs> _inputBuffer = new Queue<PlayerInputs>(BufferFrames);

        private Control _dpadRoot;
        private readonly Dictionary<string, Control> _targets = new Dictionary<string, Control>();
        private PlayerInputs _heldButtons = PlayerInputs.NEUTRAL;
        private PlayerInputs _heldDirection = PlayerInputs.NEUTRAL;
        private Vector2 _dpadCenter;
        private float _dpadRadius;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

            float dpScale = Mathf.Max(1.0f, DisplayServer.ScreenGetDpi() / 160.0f);
            float buttonSize = Mathf.Max(MinTargetDp * dpScale, 48.0f);
            float padRadius = buttonSize * 1.6f;

            _dpadRoot = new Control
            {
                Name = "VirtualDPad",
                MouseFilter = MouseFilterEnum.Ignore,
                CustomMinimumSize = new Vector2(padRadius * 2.0f, padRadius * 2.0f)
            };
            _dpadRoot.SetAnchorsPreset(LayoutPreset.BottomLeft);
            _dpadRoot.OffsetLeft = buttonSize * 0.5f;
            _dpadRoot.OffsetBottom = -buttonSize * 0.5f;
            _dpadRoot.OffsetRight = _dpadRoot.OffsetLeft + padRadius * 2.0f;
            _dpadRoot.OffsetTop = _dpadRoot.OffsetBottom - padRadius * 2.0f;
            AddChild(_dpadRoot);
            _targets["DPAD"] = _dpadRoot;

            CreateFaceButton("A", buttonSize, new Vector2(-buttonSize * 3.8f, -buttonSize * 1.5f));
            CreateFaceButton("B", buttonSize, new Vector2(-buttonSize * 2.6f, -buttonSize * 2.3f));
            CreateFaceButton("C", buttonSize, new Vector2(-buttonSize * 1.4f, -buttonSize * 2.7f));
            CreateFaceButton("D", buttonSize, new Vector2(-buttonSize * 2.6f, -buttonSize * 1.1f));
            CreateFaceButton("E", buttonSize, new Vector2(-buttonSize * 1.4f, -buttonSize * 1.5f));
        }

        public override void _Input(InputEvent @event)
        {
            if (@event is InputEventScreenTouch touch)
            {
                if (touch.Pressed)
                    HandleTouchDown(touch.Index, touch.Position);
                else
                    HandleTouchUp(touch.Index);
            }
            else if (@event is InputEventScreenDrag drag)
            {
                HandleTouchDrag(drag.Index, drag.Position);
            }
        }

        public PlayerInputs BuildCurrentWord()
        {
            return _heldDirection | _heldButtons;
        }

        public PlayerInputs ConsumeFrameWord()
        {
            PlayerInputs current = BuildCurrentWord();
            if (current != PlayerInputs.NEUTRAL)
            {
                if (_inputBuffer.Count >= BufferFrames)
                    _inputBuffer.Dequeue();
                _inputBuffer.Enqueue(current);
                return current;
            }

            if (_inputBuffer.Count > 0)
                return _inputBuffer.Dequeue();

            return PlayerInputs.NEUTRAL;
        }

        private void CreateFaceButton(string id, float sizePx, Vector2 bottomRightOffset)
        {
            var btn = new Button
            {
                Name = $"Touch_{id}",
                Text = id,
                FocusMode = FocusModeEnum.None,
                MouseFilter = MouseFilterEnum.Ignore,
                CustomMinimumSize = new Vector2(sizePx, sizePx)
            };
            btn.SetAnchorsPreset(LayoutPreset.BottomRight);
            btn.OffsetLeft = bottomRightOffset.X;
            btn.OffsetTop = bottomRightOffset.Y;
            btn.OffsetRight = bottomRightOffset.X + sizePx;
            btn.OffsetBottom = bottomRightOffset.Y + sizePx;
            AddChild(btn);
            _targets[id] = btn;
        }

        private void HandleTouchDown(int index, Vector2 pos)
        {
            foreach (var kvp in _targets)
            {
                if (kvp.Value.GetGlobalRect().HasPoint(pos))
                {
                    _activeTouches[index] = kvp.Key;
                    if (kvp.Key == "DPAD")
                        UpdateDpadFromPosition(pos);
                    else
                        RecomputeHeldButtons();
                    return;
                }
            }
        }

        private void HandleTouchDrag(int index, Vector2 pos)
        {
            if (!_activeTouches.TryGetValue(index, out string target))
                return;

            if (target == "DPAD")
            {
                UpdateDpadFromPosition(pos);
                return;
            }

            foreach (var kvp in _targets)
            {
                if (kvp.Key != "DPAD" && kvp.Value.GetGlobalRect().HasPoint(pos))
                {
                    _activeTouches[index] = kvp.Key;
                    RecomputeHeldButtons();
                    return;
                }
            }
        }

        private void HandleTouchUp(int index)
        {
            if (!_activeTouches.TryGetValue(index, out string target))
                return;

            _activeTouches.Remove(index);
            if (target == "DPAD")
                _heldDirection = PlayerInputs.NEUTRAL;
            else
                RecomputeHeldButtons();
        }

        private void UpdateDpadFromPosition(Vector2 pos)
        {
            Rect2 rect = _dpadRoot.GetGlobalRect();
            _dpadCenter = rect.GetCenter();
            _dpadRadius = Mathf.Max(rect.Size.X, rect.Size.Y) * 0.5f;

            Vector2 delta = pos - _dpadCenter;
            float deadzone = _dpadRadius * 0.22f;
            if (delta.Length() < deadzone)
            {
                _heldDirection = PlayerInputs.NEUTRAL;
                return;
            }

            PlayerInputs dir = PlayerInputs.NEUTRAL;
            float angle = Mathf.RadToDeg(delta.Angle());
            if (angle > -67.5f && angle < 67.5f) dir |= PlayerInputs.RIGHT;
            if (angle > 112.5f || angle < -112.5f) dir |= PlayerInputs.LEFT;
            if (angle > 22.5f && angle < 157.5f) dir |= PlayerInputs.DOWN;
            if (angle < -22.5f && angle > -157.5f) dir |= PlayerInputs.UP;
            _heldDirection = dir;
        }

        private void RecomputeHeldButtons()
        {
            PlayerInputs buttons = PlayerInputs.NEUTRAL;
            foreach (string target in _activeTouches.Values)
            {
                switch (target)
                {
                    case "A": buttons |= PlayerInputs.FACE_A; break;
                    case "B": buttons |= PlayerInputs.FACE_B; break;
                    case "C": buttons |= PlayerInputs.FACE_C; break;
                    case "D": buttons |= PlayerInputs.FACE_D; break;
                    case "E": buttons |= PlayerInputs.FACE_E; break;
                }
            }
            _heldButtons = buttons;
        }
    }
}

Assumptions & Missing Source Notes

InputManager.cs lines 31–94 and 146–279 were omitted: AIBrain.cs calls _owner.Inputs.InsertToHistory(PlayerInputs), confirming InsertToHistory(PlayerInputs) exists on InputManager, though its original body was in the omitted lines. The diff above provides InsertToHistory(PlayerInputs) and InsertTouchFrame(PlayerInputs, TouchInputOverlay) matching the InputHistory / CurrentHistory / InputRegistry fields visible in lines 9–18 and 320–329; if InsertToHistory already exists in lines 31–94, keep the existing InsertToHistory and add only InsertTouchFrame.

Caller wiring (SakugaActor / GameManager): The actor/frame-loop file that polls keyboard/gamepad PlayerInputs and calls _owner.Inputs.InsertToHistory(...) was not provided, so TouchInputOverlay.ConsumeFrameWord() (or InputManager.InsertTouchFrame(...)) must be OR'd into that caller's per-frame PlayerInputs word.

Move definitions (forward+C charge, forward+D throw/escape, E neutral projectile, forward+E rekka with E follow-ups, down+E anti-air, back+E super): Because InputManager feeds raw PlayerInputs bits (UP, DOWN, LEFT, RIGHT, FACE_A..FACE_E) into the character's MotionInputs / state transition evaluator (not included in the excerpts), the touch overlay emits the exact 5-button + 8-way PlayerInputs flags (FACE_A..FACE_E and UP/DOWN/LEFT/RIGHT) so existing move/motion resources evaluate them identically to keyboard/pad inputs.

Missing .tres lines and AICondition.cs: Fighters/Kaede/AI/Kaede_AIData.tres lines 1–119 and 311–end, Fighters/Kaede/AI/Kaede_AI_Medium.tres lines 91–end, and Scripts/SakugaEngine/Resources/AI/AICondition.cs were not included in the excerpts, so exact array indices for ForwardRecoveryAction, BackRecoveryAction, ThrowEscapeAction, ActionsList, and the exact meter field name on AICondition could not be verified.
