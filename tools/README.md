# tools

Helpers kept with the branch. They are not part of the game and are not loaded by it.

## build.sh

Rebuilds the debug APK in one command: `dotnet build` then a Godot debug export to `nizal-debug.apk`.

## match_harness.gd

Drives the real UI to a live match so a build can be checked without a phone. It walks the main menu, match settings, input select and character select by calling the menus' own handlers, then plays a scripted input sequence in the match and prints what the fighters, the camera and any spawnable are doing.

To use it, register it as an autoload for the run only and take it back out before committing:

    python3 - <<'PY'
    g = "project.godot"
    t = open(g).read()
    t = t.replace('[autoload]\n\n', '[autoload]\n\nOvlTest="*res://tools/match_harness.gd"\n')
    open(g, "w").write(t)
    PY

    export DOTNET_ROOT="$HOME/nizal/toolchain/dotnet"
    export PATH="$DOTNET_ROOT:$PATH"
    GODOT="$HOME/nizal/toolchain/Godot_v4.7.2-stable_mono_linux_x86_64/Godot_v4.7.2-stable_mono_linux.x86_64"
    "$GODOT" --headless --path . --export-pack Android /tmp/check.pck
    xvfb-run -a --server-args="-screen 0 1280x720x24" "$GODOT" --main-pack /tmp/check.pck --resolution 1280x720

Run it from an exported pack, not `--path .`: bugs that do not reproduce in the editor run do reproduce in the pack.

Lines it prints are prefixed `OVL`. Frames it saves go to `/tmp/ovl_f<frame>.png`.

## gen_bilal.py

Generates Bilal's placeholder art sheets from the reference sprites.

## sel_harness.gd

Same idea as the match harness but stops on the character select screen and saves a frame to `/tmp/sel.png`. Use it to check the select screen at a given resolution:

    xvfb-run -a --server-args="-screen 0 2400x1080x24" "$GODOT" --main-pack /tmp/sel.pck --resolution 2400x1080

## shot_harness.gd and key_harness.gd

Projectile input attempts. `shot_harness.gd` fires 236 with each face button using synthetic action presses; `key_harness.gd` sends the same motion as real key events on the physical keys the actions are bound to (S down, D right, O face_e). Neither produced 236A: every attempt came out as a 5B normal cancelled into 236C, so scripted input could not reach the projectile move.

## proj_harness.gd

Drives the menu, walks Bilal left to face away, then forces state 62 (Kaede's 236A) and logs every spawnable's visibility and position frame by frame. Used to prove the projectile draws: `0_Spawnable_0 vis=true pos=(1.7592, 1.0, 0.0)`.
