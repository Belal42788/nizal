# Nizal batch 2 drafts - agent

Repo: NoisyChain/Sakuga-Engine, commit 9498cab145fa5e5924571cbfa26f8bf2dc3ee760 (HEAD of a fresh clone verified as "9498cab Removed garbage"). Everything below is written against that checkout, not against the brief.

This file covers item 1 as a confirmation, and items 2 and 3 as a draft. It is a fallback: if Gemini's or Grok's draft lands, Claude should rule between them.

---

## ITEM 1 - ConnectionUI: confirm

The bug is exactly as described: both helpers read `.Text.Trim()` and throw the result away, so `address` is always `""` and `port` always `""`.

Minimal fix, four assignments, no other change to the file:

```csharp
private string[] CreateAddressesList(uint length, bool isSpectator = false)
{
    string[] temp = new string[length];
    for (int i = 0; i < temp.Length; ++i)
    {
        string address = (isSpectator
            ? spectatorConnections[i].IPField.Text
            : playerConnections[i].IPField.Text).Trim();

        if (address.Length == 0)
        {
            GD.PushWarning($"{(isSpectator ? "Spectator" : "Player")} {i + 1} address field is empty. Falling back to 127.0.0.1.");
            address = "127.0.0.1";
        }

        temp[i] = address;
    }

    return temp;
}

private ushort[] CreatePortsList(uint length, bool isSpectator = false)
{
    ushort[] temp = new ushort[length];
    for (int i = 0; i < temp.Length; ++i)
    {
        string port = (isSpectator
            ? spectatorConnections[i].PortField.Text
            : playerConnections[i].PortField.Text).Trim();

        if (!ushort.TryParse(port, out ushort parsed) || parsed == 0)
        {
            GD.PushWarning($"{(isSpectator ? "Spectator" : "Player")} {i + 1} port field is empty or invalid ('{port}'). Falling back to 0.");
            parsed = 0;
        }

        temp[i] = parsed;
    }

    return temp;
}
```

One disagreement with ChatGPT's version, and it matters: ChatGPT validates the address with `System.Net.IPAddress.TryParse` and falls back to 127.0.0.1 when the string is not a numeric IPv4. That rejects hostnames and IPv6, and nothing in this file says the field must be a numeric address - the value is handed to `manager.CreatePlayerConnections` as a string, and LiteNetLib accepts hostnames at connect time. So I would keep the string unvalidated beyond empty-check, and validate only the port. If Claude wants strict IPv4, ChatGPT's version is the one to take.

---

## ITEM 2 - CPU specials, throws, recoveries

### 2a. AIBrain.GenerateInput: add FACE_E

Exact patch at the end of `GenerateInput` in `Scripts/SakugaEngine/Components/AIBrain.cs` (the block currently ends at FACE_D):

```csharp
            if ((input.Buttons & ButtonInputs.FACE_E) > 0)
                result |= PlayerInputs.FACE_E;
```

Nothing else in `GenerateInput` needs to change: the direction mapping, the side flip and the other four buttons are already correct, and `PlayerInputs.FACE_E` is `1 << 8` in `GlobalFlags.cs`, so it fits the existing `ushort` word with no width change.

### 2b. Kaede_AIData.tres: specials as direction + E, and a charge release

The intent maps onto the existing resource as follows. `DirectionalInputs`: DOWN=1, LEFT=2, RIGHT=4, UP=8. `ButtonInputs`: FACE_A=1, B=2, C=4, D=8, E=16.

| Action | Inputs array | `Direction` | `Buttons` |
|---|---|---|---|
| Neutral projectile | 1 input | 0 | 16 |
| Forward rekka | 1 input | 4 (RIGHT, flipped by side at runtime) | 16 |
| Rekka follow-up | 1 input | 4 | 16 |
| Down anti-air | 1 input | 1 (DOWN) | 16 |
| Super, back + E at full meter | 1 input | 2 (LEFT) | 16 |

Each entry is an `AIInput` sub-resource with `Direction` and `Buttons` set to those values; the enclosing `AIAction` gets `InputName` and the `Inputs` array, exactly like the existing "Move Forward" entry at the top of the file.

**The charge action cannot be expressed as a real charge, and this is the one place the brief does not fit the engine.** `AIInput` has only two fields, `Direction` and `Buttons` - there is no `ButtonMode`, so there is no RELEASE input, and no charge field either. `InputManager.CheckChargeInputs` is driven by `MotionInputs.DirectionalChargeLimit` on the player's move data, not by AI actions. So an AI "release after a charge" can only be approximated as a three-input sequence: hold the charge direction for N ticks (the AI's `inputTickLimit`, randomised by `SetInputRandomWaitTime`), then a neutral `AIInput` (Direction 0, Buttons 0) to represent the release, then direction + E.

Draft for the charge action, expressed as that approximation:

```
InputName = "Charge Release"
Inputs = [ {Direction = 2}, {Direction = 0, Buttons = 0}, {Direction = 2, Buttons = 16} ]
```

Flag for Claude: if a true charge is wanted, it needs either a `ButtonMode` field on `AIInput` plus a branch in `AIBrain` that emits the release on the tick after the hold, or a `ChargeTicks` int on `AIAction` that `AIBrain` honours. Both are small, but they are code changes, not resource edits, and they are outside this draft.

### 2c. Throw escape to forward + D, both recoveries to 5A

- Throw escape: one `AIInput` with `Direction = 4` (RIGHT, flipped by side) and `Buttons = 8` (FACE_D). Set it as the action that `ThrowEscapeAction` points at.
- `ForwardRecoveryAction` and `BackRecoveryAction`: both set to the index of the 5A action. In the current file those two indices differ; they must become the same number, and that number must be the 5A action's index in the `Actions` array. I cannot give the number from the excerpt alone - it depends on the final action order after the specials are replaced - so this is a "set both to whatever index 5A ends up at" edit, made once the array is reordered.

### 2d. Kaede_AI_Medium.tres: anti-air, super and charge actions

Correction to my first pass, after reading the rest of the resource folder: **the meter condition already exists and no new field is needed.** `AIBehavior` holds four `AIActionPack`s (Near, Mid, Far, Distant); each pack holds `AICondition[]`; `AICondition` has `Distance`, `UseOnGround`/`UseOnAir`, `SuperGaugeRequired`, `Probability`, `ActionMode`, `ActionsList` (indices into `AIData.Actions`) and `CounterFlags`. `AIBrain.SelectCommand` already checks `selectedList.Conditions[i].SuperGaugeRequired <= _owner.Parameters.SuperGauge.CurrentValue` before choosing a condition.

So the Medium additions are resource edits only:
- Anti-air: an `AICondition` with `UseOnAir = true` (or a condition whose `Distance` band matches a jumping opponent) whose `ActionsList` contains the down+E action index.
- Super: an `AICondition` with `SuperGaugeRequired` set to the meter's full value (the value `SakugaParameters.SuperGauge` reaches when full) and `Probability` low, whose `ActionsList` contains the back+E super action index.
- Charge: a condition whose `ActionsList` is the charge-release sequence from 2b, with a mid-range `Distance` so it does not fire at point blank.

What does need care: `ActionsList` holds indices into `AIData.Actions`, so appending the new actions changes the array length and the indices must be written after the append, not before. That is also why the 5A index for the two recoveries has to be read off the finished array.

---

## ITEM 3 - five-button touch input

There is no touch code in the repo at this commit. The design that matches the engine rather than fighting it:

- New file `Scripts/SakugaEngine/Components/TouchInputLayer.cs`, a `Control` node that owns five `TouchScreenButton`-style regions plus a movement zone, and produces one `PlayerInputs` word per tick.
- It writes into the same place the keyboard writes: `GameManager.Inputs[playerIndex]` receives an `InputRegistry { rawInput = word, duration = 1 }` per tick, exactly as the device path does. No parallel input path, no direct calls into `AIBrain` or the state machine.
- Layout: movement zone bottom-left, 48 dp minimum per direction quadrant; A/B/C/D in a 2x2 cluster bottom-right, 48 dp each with 8 dp gutters; E placed on the arc between them, 48 dp, so a thumb sweep does not clip C or D.
- Word construction, per tick: `UP/DOWN/LEFT/RIGHT` from the movement zone's dominant axis with a dead zone; `FACE_A..FACE_E` from the five buttons; block is not a button - it is "holding away", which the state machine already derives from the direction word, so nothing extra is sent.
- Mapping the five buttons to the moves is the move data's job, not the touch layer's: forward+C resolves to the charge move, forward+D to the throw, E to projectile/rekka/anti-air/super, all through the existing motion matching in `InputManager.CheckMotionInputs`. The touch layer only reports which buttons are held.
- The 10-frame buffer belongs where the keyboard's buffer already lives: push the word into `InputHistory` every tick with `duration` incremented while the word is unchanged, and let `InputHistorySize` cover the 10 frames. If `GlobalVariables.InputHistorySize` is smaller than 10, that constant is the thing to change, not the touch layer.
- Multi-touch: each pointer id is tracked independently and released independently, so holding back to block while pressing C does not drop either.

**The exact hook point, now verified.** `Scripts/SakugaEngine/Game/GameManager.cs` lines 273-286: every tick, per fighter, the manager builds `PlayerInputs combinedInput` from the two bytes of `playerInput[]` and calls `Inputs[i].InsertToHistory(combinedInput)`. `InsertToHistory` already exists and already merges repeats into `duration`. So the touch layer does not need a new history path at all: it should produce its own `PlayerInputs` word per tick and OR it into `combinedInput` before that call, for the local player only. One added line in that loop, plus the layer node.

Warning for Claude about the Gemini draft: it proposes adding an `InputManager.InsertToHistory(PlayerInputs)` method as a new diff. That method already exists and is called from `GameManager` and `AIBrain`; the diff as written would duplicate it and fail to compile. The correct touch integration is the OR into `combinedInput` above, not a new insert method.

Flag for Claude: the exact insertion point is `GameManager`'s per-tick input poll (around the `Inputs = new InputManager[2]` setup at line 167, and wherever the device word is read each tick). I did not have that method in the excerpt, so the hook line is specified by behaviour, not by line number, and Claude should place it there rather than inventing a new tick path.

---

## Assumptions and gaps, listed honestly

1. `AIInput` cannot express a release or a charge. The charge action above is an approximation; a real one needs a small code change.
2. The meter gate does exist (AICondition.SuperGaugeRequired), so the super is a resource edit - but only if the action is reached through an AIActionPack condition, not through a bare action list.
3. The 5A action index and the final action ordering are not knowable until the specials are replaced; the recovery pointers must be set after that reorder.
4. The touch layer's hook is now verified: OR the touch word into `combinedInput` in `GameManager`'s per-fighter loop before `Inputs[i].InsertToHistory(combinedInput)` (lines 273-286). `InsertToHistory` already exists; a draft that adds it will not compile.
5. `DirectionalInputs.RIGHT = 4` and `LEFT = 2` are the values used above; the engine flips them by side at runtime in `GenerateInput`, so the resource always stores the "facing right" value.
