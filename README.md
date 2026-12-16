# Nizal

A 2D pixel-art fighting game for Android, in the style of Tekken: retro art, offline against
the CPU, and later a private online room. The characters are Bilal Abdelnasser and his friends,
each with their own moves.

Nizal is built on **Sakuga Engine** (MIT), `github.com/NoisyChain/Sakuga-Engine`, at commit
`9498cab` from 27 November 2026. This repository carries that engine's full history and adds
our work on top. The engine is a Godot 4.7.2 .NET project written entirely in C#, with rollback
netcode already bundled (PleaseResync plus LiteNetLib).

## Read this first if you are picking the work up cold

- The plan of record is `docs/design/nizal-brief-v5.txt`. It defines Milestone 1, the button
  map, the CPU work, the determinism test and what is out of scope. Read it before changing
  anything gameplay related.
- `docs/design/working-rules-for-claude.txt` is how the Claude sessions are run: it writes the
  change, we build.
- Every Claude answer is archived verbatim in `docs/claude/`, and the patches it produced are in
  `docs/patches/`.
- **This repository does not yet contain all of the work.** See "What is and is not in this
  history" below before assuming a feature is present.

## Toolchain

- Godot 4.7.2 .NET (mono build), not the plain build.
- .NET SDK 9. The project targets `net9.0`; the 4.7.2 Android export template refuses `net8.0`.
- JDK 17 and Android SDK 34 for the Android export.

## Open and run

1. `dotnet build` at the repository root, or open the project in Godot 4.7.2 .NET and let it build.
2. Open `project.godot` in Godot and press play for a desktop run.
3. The match scene is reached from the title screen. Versus starts a local match immediately.

## Android export

`export_presets.cfg` is committed and defines the Android preset:

- package id `com.bilalabdelnasser.nizal`, label Nizal, version 0.1.0 (code 1)
- arm64-v8a only, immersive mode on, signed with the debug keystore from the editor settings
- `textures/vram_compression/import_etc2_astc=true` is set in `project.godot`; without it the
  Android export refuses to run
- `export_credentials.cfg` is gitignored; keystore paths and passwords belong there, never here

Export with Godot's Project > Export > Android, or headless:

```
godot --headless --export-debug "Android" build/nizal-debug.apk
```

## Input actions

The project drives everything through Godot input actions, one set per player, defined in
`project.godot`:

- directions: `k1_up`, `k1_down`, `k1_left`, `k1_right`, and the same with `k2_`
- buttons: `k1_face_a` through `k1_face_h`, and `k2_face_a` through `k2_face_h`
- menu: `ui_accept`, `ui_cancel`, `ui_left`, `ui_right`, `ui_up`, `ui_down`

The five-button map (approved, from the brief): A left punch, B right punch, C left kick with
forward+C the charge move, D right kick with forward+D the throw and its escape, E special
(neutral projectile, forward rekka, down anti-air, back with full meter the super). Face
buttons F to H are unused.

## What the touch layer covers, and what it does not

Covered, as committed here:

- the fight: a d-pad plus five buttons in `Scripts/SakugaEngine/UI/TouchControls.cs`, added to
  the fight UI by `GameManager` when the display has a touchscreen
- side select and character select, through `TouchButtons.cs` and the two `.Touch.cs` partials
- a touch pause button, and pause menu buttons sized for fingers

Touch never bypasses the input path. It presses the same actions the keyboard presses, so the
per-frame input word, rollback and input recording all behave exactly as they do on a keyboard.

Not covered yet:

- the results screen only leaves on `ui_accept` or `ui_cancel`, so a touch player cannot dismiss
  it after a match. This is the last blocker to a full touch loop from title screen to rematch.
- the connection panel is not touch-operable and is not reachable in a normal versus match
  (it draws only when the game mode sets `UseLAN`).

## Decisions on record

Rulings from the Claude session on batch 2 part 3:

1. The connection panel's address field takes numeric IPv4 only, with no localhost fallback,
   because `LiteNetLibSessionAdapter.CreateRemoteConfig(string)` calls `IPAddress.Parse` and a
   hostname would throw.
2. The AI super's meter gate is a resource edit, not code: `SuperGaugeRequired = 10000` on an
   `AICondition` inside the Mid action pack, the same gate the move itself uses.
3. No charge field is needed on the AI input: a release is simply the next `AIInput` without the
   button. The CPU holds forward+C for four steps and releases, which reaches only the first
   charge level.
4. The touch hook is not an OR into `combinedInput` in the game loop. That bypasses rollback and
   input recording. Touch presses the real input actions instead, and the engine's existing
   10-frame buffer does the buffering.
5. Still needed elsewhere: touch in side and character select, a touch pause button, `UseLAN` for
   the connection panel, `canAdvance` for CPU rekka follow-ups, and the Android export work.

Two engine facts worth knowing: `GlobalVariables.MoveBufferLength` is already 10, and
`DataContainer.MaxSuperGauge` defaults to 10000 and Kaede does not override it.

## Current gap list, in order

1. Results screen: dismiss on tap. Blocks the touch loop.
2. `canAdvance` for CPU rekka follow-ups.
3. `UseLAN` in a normal versus match, but only together with a touch-operable connection panel.
4. Batch 2 parts 1 and 2, which are applied in the build pipeline tree but are not in this
   history (see below).
5. Phase 2 proper: online rooms, EOS transport, the lobby.

## What is and is not in this history

In this history, as commits on `nizal` above upstream `9498cab`:

- Android export preset, package id, `net9.0`, ETC2, and the `.gitignore` change
- the fight touch layer and its `GameManager` hook
- touch in side and character select, and the touch pause button
- the connection panel (`Scenes/Lobby.tscn`, `NetplayConfig`, `SakugaRollbackManager`), the CPU
  `FACE_E` mapping, the Kaede AI resources under `Fighters/Kaede/AI`, and the move input
  resources under `Fighters/Kaede/Inputs`
- the online lobby path, the draw and overtime rule, the damage ladder and the meter work, the
  crouch art, the move list screen, and the VS screen fixes
- these docs

All of it is on this branch and builds. The patch files in `docs/patches/` are the earlier copies
of the batch 2 work; the commits here supersede them, and they are kept only as a record.

## Where the Claude conversation stands

One long conversation: `https://claude.ai/chat/f69e7be1-c700-4888-91ec-a9257ae3c0d5`

- batch 1: export preset, package id, landscape and fullscreen. Answered, applied.
- batch 2: the connection fix, CPU specials and the touch layer, delivered in three parts.
  Parts 1 and 2 answered and applied in the pipeline; part 3 answered and committed here.
- batch 3: touch menus and pause. Answered and committed here.
- batch 4: the results screen. Requested, waiting on the account's free-message window.

The account is on Claude's free plan, which allows roughly one message per few hours, so work is
batched and paused rather than streamed.
