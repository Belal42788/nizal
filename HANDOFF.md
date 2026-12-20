# Nizal: handoff for a new model

Pinned state: `github.com/Belal42788/nizal`, branch `main`, commit
`2914666676da1d2cf6e8cfd5fbf1290c7938b66d` ("The d-pad becomes a thumbstick that follows the
thumb", 19 December 2026). Everything below describes that commit, read from `main` itself. `main`
is the only branch in the repository and it is the default; the three release tags are the only
other refs. Where I could not check something at that commit, section 8 says so instead of
guessing. Four commits landed after it and are named where they matter: the character art
(`be12c5e`), the alternate portraits (`f7015f6`), the alternate profile (`a5f4644`) and the walk
speed (`fbb9d57`).

## 1. What the game is

Nizal (نزال) is a 2D pixel-art fighting game for Android, side-on in the Tekken spirit: retro art,
offline against the CPU, and two-player versus over the same Wi-Fi network. The fighters are Bilal
and his friends. Bilal's own character is in the game and is the only one on the roster today.

It is a Godot 4.7.2 .NET project written in C#, built on the Sakuga Engine (MIT,
`github.com/NoisyChain/Sakuga-Engine`, base commit `9498cab` from 27 November 2026) with rollback
netcode already bundled (PleaseResync plus LiteNetLib). The repository carries that engine's history
and the Nizal work on top of it.

At this commit:

- Project name Nizal, package id `com.bilalabdelnasser.nizal`, main scene `Scenes/MainMenu.tscn`,
  base viewport 1280x720 with canvas_items stretch, 60 fps cap. The Android export is arm64-v8a,
  landscape, immersive.
- One selectable fighter in the code: Bilal, in two palettes (Default and Alternative 1), listed in
  `Roster.tres`. The roster Bilal settled on 19 December 2026 has six fighters, each with an
  old-Islamic title and a weapon, and each one is Bilal or one of his friends. Only the fighter
  already in the tree has art and data, so a normal match is still Bilal against Bilal. Section 9
  covers how their frames are made.
  - ناصر الدين بن بلال, Mamluk, shamshir (curved sword)
  - أحمد حسام الدين باشا, Mughal, mace (gurz)
  - عبد الرحمن عز العرب, Ottoman, spear
  - مصطفى خان, Seljuk, axe (tabar)
  - محمد خالد الفيومي, Fatimid, straight sword
  - أسامة بن ناصر, Andalusian, round leather shield (daraqa) and a short straight sword
- Three stages under `Stages/`: Cairo Street, Sakuga Default, AFF_Legacy.
- Modes as data under `GameModes/`: Versus, Training, Online, Arcade, Replay, Debug.
- Online play is an IP address and port on the same network, through the lobby in
  `Scenes/Lobby.tscn`. The brief's phase 2 (private rooms over Epic Online Services) is not built.
- Touch: a floating thumbstick plus four attack buttons in the fight, touch on side select and
  character select, and a touch pause button. The stick is one base circle with a knob inside that
  follows the thumb anywhere in the circle and springs back to the middle on release; its numbers
  are in section 3 and the rule that keeps it under the thumb is trap 16. Five-button map: A left
  punch, B right punch, C left kick with forward+C the charge, D right kick with forward+D the
  throw, E special. The touch layer has no E button, so anything that needs E to H cannot be played
  on a phone; the super was moved onto a stick motion plus two buttons instead.
- The results screen offers REMATCH and LEAVE. A rematch needs both players to ask for it.

The plan of record is `docs/design/nizal-brief-v5.txt` (milestone 1 scope, button map, CPU work, the
determinism test, what is out of scope). `docs/design/nizal-build-rules.md` holds the rules that
change what gets built. `docs/claude/` archives outside-model answers and `docs/patches/` holds
earlier patch copies that the commits have superseded; do not apply those patches. `README.md` at
the repository root covers the toolchain, the export and the history, and is the fastest way in, but
parts of it are older than this tip: it calls the fight touch layer five buttons where the code has
four, it still lists the results screen as leaving only from a keyboard, and its gap list still says
batch 2 parts 1 and 2 are missing from the history while a later section of the same file says they
are in it.

## 2. Build and run

- Godot 4.7.2 .NET, the mono build, not the plain one. .NET SDK 9. JDK 17. Android SDK 34.
- `dotnet build` at the root, or open `project.godot` in Godot and let it build.
- Desktop run: open the project and press play.
- Android: the export preset is committed, is named "Android", writes `nizal-debug.apk`, and
  excludes `tools/*` and `RepoAssets/*` from the build. Headless export is
  `godot --headless --export-debug "Android" build/nizal-debug.apk`, and `tools/build.sh` does the
  build and the export in one command.
- `export_credentials.cfg` is gitignored. Keystore paths and passwords belong there, never in the
  repository.
- **Keep the debug keystore.** The APK is signed with the debug key at
  `~/.local/share/godot/keystores/debug.keystore`, certificate SHA-256
  `215ff4f60677c2e2a9553cd68052ae224e7e2835d83b5a7fbbb4e6c657ca18bf`, keystore file SHA-256
  `13cb952fabf832621a02410d259f8c1152d612dfa1ca53569a1138c42ea8ba2b`; a second copy is kept with
  the delivered builds as `keystores/nizal-debug.keystore`. Every build signed with that key
  installs straight over the one before it. **Lose it and the next build will not install over his
  copy: he has to uninstall the app first, and whatever the app has stored goes with it.** The same
  is true of the build number: it only ever moves forward, so raise `version/code` and
  `version/name` in `export_presets.cfg` for every build that goes to him.
- `*.apk` is not in `.gitignore`, so a build drops `nizal-debug.apk` into the repository root as an
  untracked file. Do not commit it.

## 3. What is proven, and how it was proven

These three were proven before the current tip and are still in the code. You should not have to
redo them, and you should not quietly undo them.

### The VS screen appears on every match, as a single copy, with room for both names

Three separate faults, fixed in three commits.

- It appeared only on the first match of a session. The match scene is cached after the first match,
  so the loader reported it loaded on the same frame the screen appeared and it drew for zero
  milliseconds. `496e303` puts a 1.6 second floor under it, and the measured hold went from 0 ms to
  1626 ms.
- Two copies of it drew over each other, and that is what made the fighter names collide. The
  autoload that owns the loading screens is a scene that already carries both screens, and its
  `_Ready` was instantiating a second pair on top. `25f9e53` uses the screens the scene brought and
  refits when the names arrive, because they are set after the screen is built.
- The name lanes were too tight. `4e0f444` makes the centre gutter a fraction of the screen width
  instead of a fixed 28 units, and listens to the control's `Resized` signal rather than the
  viewport's `SizeChanged`.

Proof: two distinct frames from one host process. Match 1 was drawn at 6.654 s at 1280x720
(sha256 `0f9dd971...`), the results screen appeared at 83.348 s and returned to the lobby, the window
was resized, and match 2 was captured at 86.479 s at 1560x720 (sha256 `d79e9e90...`). Both frames
show the screen drawn once, the headline complete and the two names in separate lanes. On the second
frame the headline runs from x=30 to x=1510, and the names end at x=751 and start at x=803. Two
independent pixel measurements of the pre-fix frames gave a lane gap of 39 and 42 px at 1280 wide
and 48 and 51 px at 1560, about 3 percent of the width: a real separation, but tight. After
`4e0f444` the same measurement gives 76 px and 85 px, with both full names still drawn at 34 px and
42 px font.

### A second online match in the same session binds its port again

The teardown was written in `OnDestroy()`. Godot never calls that for a node, so leaving a match
only changed scenes, the first session's UDP sockets stayed open, and the next match failed to bind
its role port with an address-in-use error; the join then failed with "client is not running".
`f38815f` moves the teardown to `_ExitTree()`, stops the optional worker thread before closing the
adapter, nulls the adapter through `Interlocked.Exchange`, and guards the freed label with
`IsInstanceValid` and `SetDeferred`.

Proof: two desktop clients played a full online match, returned through the results screen to the
lobby, rejoined without restarting the app, and played a scored round in the second match. Role
ports were tracked in both processes: bound in match 1, unbound in the lobby and in select, bound
again in match 2. No address-in-use and no client-not-running error on the replay. Both clients read
the same first hit (P1 9,100 / P2 10,000) and the same winner at the same game clock value.

Limit: that was loopback on one machine in the default single-thread configuration, not two phones.

### Bilal's low attack lands where the punch is drawn

His fighter data pointed at Kaede's states for idle, crouch and 2A, so his 2A played a standing
straight punch while carrying Kaede's foot-level attack box. Damage registered at the opponent's
feet with the fist hanging in the air. `b1c0926` gives him his own Idle, Crouching and 2A states with
their animation data and hitboxes, moves the 2A attack box up to fist height (1320x1020 at
4980,11340), and fits the idle and crouch leg hurtboxes (8 and 6 boxes) so low hits meet the visible
legs.

Proof, in a live mirror match: at 7,600 units the fist contacts at upper-body height and exactly one
400 hit lands (10,000 to 9,600); at 12,000, the distance where the old box produced a false hit,
there is a visible gap and no damage; at 7,000 against a settled crouch the fist passes overhead and
nothing lands; and nothing lands at 14,500 standing or 13,000 crouched. The defence side holds with
Kaede as the test attacker: visible leg contact at 12,000 standing and 13,000 crouching each land for
400, and the clear misses at 14,500 and 15,500 still whiff. Both palettes carry the corrected 2A and
the fitted idle legs. Alternative 1 keeps its own crouch silhouette because it is taller, so the
default crouch fit was not applied to it.

No art, stance, input, hit timing, damage, guard rule, pushbox or spacing changed in that commit.

### The thumbstick replaces the d-pad

`2914666` replaces the four direction dots with one floating stick: a base circle with a knob
inside that follows the thumb anywhere in the circle and springs back to the middle on release. It
presses the same eight actions as before, packed into the same per-frame ushort, so nothing
downstream changed.

Numbers, measured in the running game at 2340x1080 (a 1560x720 canvas, so one dp is 1.95 canvas px):

- Base 132 dp across, knob 54 dp across. The knob's centre travels 39 dp, so its edge just reaches
  the rim and it never leaves the well.
- Dead zone: a 13 dp radius. Inside it the knob still moves under the thumb and nothing is pressed.
- A push within about 29 degrees of an axis reads as that axis alone; between 29 and 61 degrees it
  reads both, which keeps walking from pressing a jump.
- On release the knob springs back at 26 per second, visually settled in about 150 ms, and every
  direction releases on the same frame.
- The base centres exactly on the thumb and may hang over the screen edge.

Proof: a harness drove the real match scene with synthetic touches and read the actions the stick
pressed. At rest inside the dead zone: nothing. Right: right only. Down: down only. An equal
diagonal: both. A shallow 150x60 push: right only. A 40x10 push: right only. A 12 px push: nothing.
Release: every action released within one tick. Two thumbs: right plus the LP button at once.
Measured knob travel 75.8 canvas px, which is 38.9 dp against the 39 dp maximum.

The bug it fixed is real and was measured: the old code clamped the base inside the play area, so a
thumb landing near the left or bottom edge started with the stick already pushed the other way. A
touch at x=12 read as an up press before the player moved. At the same point the new code centres
the base at (12, 600) and presses nothing.

Caveat: the touch layer presses the actions of the device confirmed at Input Select, so a harness
that joins as keyboard 2 sees `k2_*` actions even when the stick is the thing pressing them. That
is the game working as designed, not a broken stick.

### Between the v0.1.1 build and those fixes

Seventeen commits sit between the v0.1.1 build and the fixes above, and the rest of this document
does not describe them. Oldest first, each line read from the diff.

- `98de525` Round end: a button still held when the round ends no longer reads as a fresh press, so
  the win card and the outro play.
- `9308bbd` Input: a two-button chord needs both buttons held together, not both pressed on the same
  tick. Reset clears `CinematicState`.
- `5203f96` Input select: a joined device card sits in the band above the arrows instead of on top
  of them.
- `a1d74f0` Crouch art: his crouch frames keep the full body width and are squashed on the Y axis
  only. Before this the whole body was scaled down on both axes, which read as a smaller fighter
  rather than a crouching one. Measured in the sprite, the opaque body is 198 px wide and 183 px
  tall inside the 384 px frame, against 152 by 244 standing.
- `8c3c8f6` Balance: the damage ladder lands on the moves (400, 650, 900, up to 1,000), combos scale
  on a curve that takes nothing off the first hit, 5 off the second and the move's own step after
  that, never below a 50 percent floor, and one global damage scale multiplies the result.
- `d730ff5` Meter: a full bar costs 7,500 damage dealt or taken, at the same rate both ways, so the
  fighter who is losing fills faster. The flat amount per hit it replaces never filled a bar inside
  a round.
- `7298d1e` Match settings: the 20 and 10 second timers are gone, leaving 99, 90, 60, 30 and
  Unlimited.
- `32fc2eb` Draw rule: a round level on health at the bell is not a draw yet. It gets ten more
  seconds, and only if that overtime also ends level does the round go to the draw. A blocked hit
  pays both fighters half a clean hit's meter.
- `f88bf6f` Input select: the screen says how to join and how to leave.
- `5e4d741` Main menu: Online mode is pressable again. Arcade and Replay stay disabled on purpose.
- `088a9cb` HUD: the hit-notification line and its plate are hidden, so the widgets still update and
  nothing draws.
- `178ab13` Main menu: a Move list screen, one page, the normals across the top and the specials
  below them.
- `354a5ab` Move list: the names come from the move data instead of the animation, the right column
  is the input a player presses, and the super line states its cost.
- `467582f` README: the history section says what is actually on the branch.
- `21bd600` Hits stop landing once the round is decided: hit resolution is held outside a running
  round, so a hit that connected during the round end no longer takes health after the winner is
  known. Bodies still move and animations still run.
- `349d7fb` The super is wired to the command the move list names, 236 then B and C, in place of a
  single Back with E, and its single hit is 2,500.
- `2b53e91` The move list lists the real inputs, and Back leaves it.

### The twelve commits after those fixes

Twelve commits, oldest first. Each line is what the change does, read from the diff. Where I have a
recorded proof I say so; where I do not, the change is verified as code only.

- `09dd07e` Online input comes from the device confirmed at Input Select. The lobby records that
  device and refuses to start without it, and in an online match the local seat reads it whatever the
  host or join assignment did while the remote seat reads nothing locally. Proven in the real lobby
  on two desktop clients over loopback: the joiner's touch landed a 400 hit and both peers saw it.
- `5d83488` Pause is refused in the online mode by design, and the offline pause choice now applies:
  the match settings menu writes it into the mode resource, and the dropdown offers Press and Not
  Allowed only, with the dead Hold entry removed.
- `5ab5630` Character select marks the side that is choosing, and its tags are right per mode: P1
  and P2 online, CPU or DUMMY offline, with the portrait art starting under the tag strip instead of
  under the label.
- `6ec4a20` The results screen offers REMATCH and LEAVE, and a rematch needs both players. A vote
  travels on the netplay channel, is resent until the other side's arrives, shows WAITING after ten
  seconds and LEFT when the peer has dropped, and the reload is guarded so it happens once.
- `5a39f05` A rematch vote always reaches the other side: a player who votes after seeing the other's
  vote now sends their own. This was a real defect the wire test found.
- `2da084e` The stage screen's name fits its bar and its portraits fill their panels.
- `64980b4` A shallow thumb angle stays on its axis: a diagonal needs the smaller axis to be at least
  0.55 of the larger, about 29 degrees, so walking no longer jumps and holding back no longer
  crouches.
- `5e443af` An armoured hit cannot finish a fighter unless it is a killing blow: a 1 HP floor in
  `ArmorDamage`, the same rule the ordinary damage path already used.
- `7ebd3db` A tap stays down until a rendered frame has seen it, as well as two physics ticks, so a
  slow frame no longer swallows a menu press.
- `86ac3d1` Back leaves the match outside a live round: the countdown, round end, win card and outro
  now respond to it. A locked match still ignores back while a round is running.
- `b2d2810` A throw whiffs on a knocked-down or blockstunned target instead of picking them up, and
  the escape window is the throw itself rather than only the hitstop that opens it.
- `23b8359` Four things at once: attack against defence is a ratio now instead of a sum, so a high
  defence no longer takes more damage and a hit cannot heal; combo scaling survives a change of state
  while the opponent is still caught; a crouching guard crush takes ground knockback instead of an
  air launch; and three crash guards plus a rollback fix, where the attack profile is bounds-checked,
  the counter checks tolerate a missing hitbox frame, the state manager tolerates a null state, and
  the results screen and hidden stick follow the match state back out of RESULTS.

Two commits came after those twelve. `996edaf` adds this document and nothing else. `b78980b` puts
the super meter on screen, where a comment had been hiding it on the claim that the game had no
super move, and it decides a time-out on exact health: the comparison used to cut both healths down
to thousandths, so two fighters a hair apart on the same thousandth were called a draw. It now
cross-multiplies each health by the other fighter's max health, which is exact and still compares
them as percentages, in both the time-out and the ten-second overtime check.

The results screen is touch-operable at this tip. `GameManager.Touch.cs` puts a tap target on each
of the two plates the layout draws, REMATCH on `ui_accept` and LEAVE on `ui_cancel`, behind a one
second guard so a player still mashing cannot skip it unseen. That closes the README's
results-screen gap in the code; nobody has tapped it on a phone.

One caveat on the rematch: the offline path is proven end to end, and the online vote is proven at
the message level between two live instances, but the on-screen reload after both players vote in an
online match had not been shown at this commit. Treat the online rematch as unproven.

## 4. Traps

1. Godot does not call `OnDestroy()`. Teardown written there never runs and it fails silently: the
   object looks handled, and the failure shows up in the match after the one you changed, as a port
   that cannot bind. Any teardown must hang off `_ExitTree()`. This is the expensive one.
2. The loading screen autoload is a scene that already contains both screens. Instantiate nothing in
   `_Ready`; read them with `GetNodeOrNull` and fall back to instancing only when the scene brought
   nothing.
3. The match scene is cached after the first match, so anything gated on "resource loaded" fires on
   the same frame the second time. A screen that must be seen needs its own minimum time.
4. Most of Bilal's move resources are Kaede's. `Bilal_Data.tres` points at `Fighters/Kaede/States/`
   and `Fighters/Kaede/Moves/` for everything he has not overridden; his own files exist only for
   idle, crouch and 2A. Changing one of his moves usually means editing a `Kaede_*` file, which
   changes Kaede too.
5. The project pins `internationalization/rendering/root_node_layout_direction=1` to keep the
   interface left-to-right on RTL device locales. UI authors should preserve this setting so arrows
   and corner badges stay on the intended side.
6. Test from an exported pack, not the editor run. Bugs that do not reproduce in the editor do
   reproduce in the pack, which is what `tools/README.md` says and what the harnesses there assume.
7. There is one branch: `main`, and it is the default. The branches this work used to live on,
   `instinct/v7` and `claude-review`, were deleted on 17 December 2026, and `main` now carries the
   whole game history and every fix in section 3. Do not go looking for another branch, and do not
   push to one. Work on `main`.
8. The version string in `export_presets.cfg` is still `0.1.0` (code 1) at this commit, while the
   releases are tagged v0.1.0, v0.1.1 and v0.2.0. The app's own version will not match the release,
   so never use it to tell what a build contains.
9. The match scene is `Scenes/TestScene.tscn`. The name is a leftover from the engine's sample
   project; it is the real match. The pause menu changes scene back to it, and the results path
   returns to whatever the mode's `ReturnToScene` names: Online to the lobby, Versus and Training to
   character select, Arcade and Replay to the main menu, Debug to the match itself.
10. An online match needs the Input Select handshake. If you drive the lobby from code or a harness
    without going through that screen, `OnlineLocalDevice` stays -1 and the lobby refuses to start
    with "Go back and select a local input device". That is deliberate, not a bug to route around.
11. Pause is refused in the online mode by design, through `MatchSettings.AllowsPause`. The offline
    choice is written into the mode resource (`GameModes/*.tres`), not into `MatchSettings`, so it
    belongs to the mode rather than to the session.
12. A rematch is a two-player vote on the netplay channel. Do not reload the match on one vote, and
    do not call the reload twice: a second request while the first is still loading restarts the load
    and the match never arrives.
13. The new crash guards change what a failure looks like. `GetAttackProfile` returns null and
    `IsCounter` returns false where the old code threw, so a hit that does nothing may be a missing
    hitbox frame rather than a bug in your change. Check for the null case before chasing damage.
14. A simulated tap needs a rendered frame, not only a physics tick: `TouchButtons` waits for
    `Engine.GetProcessFrames()` to advance before releasing. A harness that presses and releases
    inside one frame will see nothing, which is exactly the bug `7ebd3db` fixed for real thumbs.
15. The super has no button of its own. It is 236 then B and C together, on a 10,000 gauge that a
    full bar fills every 7,500 damage dealt or taken, and its single hit is 2,500. The touch layer
    has the four attack buttons and no fifth, so a phone reaches the super by the motion. Two
    comments used to claim this game had no super move, and the meter was hidden because of them;
    both comments are corrected and the meter draws at this tip.
16. The stick's base must stay where the thumb landed, even over the screen edge. Clamping it
    inside the play area was the bug `2914666` fixed: a thumb near an edge started with the stick
    already deflected. Do not reintroduce a clamp to keep the whole circle on screen.
17. The touch layer presses the actions of the device confirmed at Input Select, not always `k1_*`.
    A harness that joins as keyboard 2 sees `k2_*` and looks like it does nothing if it reads
    `k1_*`.

## 5. What is open, and whose decision it is

These wait on the owner, not on you. Do not settle them by guessing.

- The in-match bar set. He wants the top bar and name plates, the health bar, the meter bar under
  it, and the bottom strip that shows when the fighters trade hits all redone, because he does not
  like how they look and they do not suit the palette. Three directions were drawn for him to
  choose from and none has been chosen. Nothing in the repository restyles them yet. The meter bar
  under the health bar does draw at this tip; it was hidden until `b78980b`.
- In-match type and numbers. These belong to the same redesign. The training stats visibly collide
  at 1560x720. No direction has been picked, so the earlier type work was deliberately not marked
  finished.
- The visual overlap at minimum spacing. Both pushboxes stop edge to edge at a 4,000 unit centre
  gap, about 92 px in a 1560-wide capture, so the fighters do not pass through each other; the art
  draws outside the pushboxes and the sprites interleave. Measured at that distance, peak shared
  width in a single horizontal row, as a share of one full opaque fighter width, is 42 to 44 percent
  standing (median 43) and 51 to 58 percent crouching (median 53); by opaque area the medians are
  about 21 and 42 percent. Whether to change spacing or poses is his call, because both change how
  the game feels. Caveat: those percentages come from the agent that captured the frames and were
  not re-measured independently, and the frames measured separately were at 12,000 and 14,500 units,
  not at contact.
- Whether the character frames go into this public repository. Answered on 19 December: yes, he is
  fine with it. The frame sets are `be12c5e`, the four alternate portraits `f7015f6` and the
  alternate profile `a5f4644`.
- Whether walking speed follows the thumb. Answered on 19 December: yes. The engine now carries the
  stick's distance in the input word and the walk states scale by it, in `fbb9d57`. Its commit
  message has the measured numbers: 16974 units a second at full deflection, 9240 at half, 7920 at a
  third, 0 inside the dead zone, and 16974 on the keyboard, unchanged.

Adding a fighter to the roster is a roster decision too, not a code task.

## 6. Kaede, and how a new fighter gets numbers

Kaede is the Sakuga Engine's example fighter. She is in the tree with her own AI data, and she was
used as the test attacker in the hitbox work. She is not on the roster: `Roster.tres` lists only
Bilal, so a normal match is Bilal against Bilal. She is also still the source of most of Bilal's
move resources, as trap 4 describes.

A separate balance document governs future fighter numbers. It is not in this repository.

In the code those numbers live in `Scripts/SakugaEngine/Globals/GlobalVariables.cs`
(`DamagePerFullMeter = 7500`, `MinComboDamageScaling = 50`, `GlobalDamageScale = 1.0f`,
`MaxGravityDecayFactor = 5`, `MoveBufferLength = 10`) and per move frame in each move's
`AnimationData` as `BaseDamage`.

## 7. The builds

The newest public build is release v0.2.0, published on 16 December 2026 at 14:43 UTC from tag
`v0.2.0`, which points at commit `23b83594520528ffa7bb16a745283b69d7ffb092`. Its asset is
`nizal-release-0.2.0.apk`, 114,952,966 bytes, and the release metadata gives it the digest
`sha256:69aa842f4a5d14721a69c488aa5a3925afb17173ca6927495989a6249200ec98`. The release notes call it
release-configured and signed with a debug key, so it is a build for testing and not something a
store would accept, and say it installs over a previous build because the certificate is the same.
Older releases are v0.1.1 from `21e6588` (`nizal-21e6588.apk`, 116,798,132 bytes) and v0.1.0 from
`3e8415fa` (`nizal-3e8415f.apk`, 114,016,019 bytes).

So v0.2.0 is the build of everything through `23b8359`: all twelve commits in section 3 and the
seventeen before them are inside it. It does not contain the two commits after it, `996edaf` and
`b78980b`, so the super meter that now draws and the exact-health time-out are in the source and in
no downloadable build. Do not report those two as shipped.

A tag does not move when the branch does. Read the releases page rather than this paragraph; the
figures above were taken from the release metadata on 17 December 2026.

The thumbstick from `2914666` is in the source only. No downloadable build contains it: the newest
release is still v0.2.0, which stops at `23b8359`.

## 8. What I could not verify

- What v0.2.0 does when it runs. I read its release metadata and the commit its tag points at; I did
  not install it, launch it, or compare its asset against a build of my own.
- The online rematch reload, as described at the end of section 3.
- The three HUD design directions. I did not see them and nothing in the repository contains them;
  only the fact that three were drawn and none chosen is on record.
- The results screen on a phone. The code puts a tap target on each plate; nobody has tapped it on a
  device.
- The balance document's own text. It is not in this repository and I could not open it. The numbers
  above come from the code and from a summary of that document, which agree on the ladder, the
  health and the super.
- The overlap percentages at contact spacing, as noted in section 5.
- Anything on Android hardware. The fixes in section 3 were proven on desktop, from an exported pack
  and over loopback. None was proven on a phone, the two newest commits included.
- The thumbstick under a real thumb. It was driven with synthetic touches in the running game at
  2340x1080 and read back through the actions it pressed, not held on a phone.
- The resize hook. It was removed after it was measured: the project stretches from a 1280x720
  base with canvas_items, so a window resize never changes the layout space. The window went
  1600x900 to 1000x600 to 1280x720 while the root viewport stayed 1280x720 and `SizeChanged` fired
  zero times, and the pause column's rect was identical at every size. The finding that produced the
  hook was a non-issue on desktop. A phone rotation is still unmeasured.
- The rematch LEAVE path. It is implemented and has never been exercised. Two loopback clients
  cannot reach it here: a round is about 155 s of wall time at the ~6 fps two instances run at, and
  a shortened test clock made the two peers diverge before the results screen. To test it, use two
  real devices on one LAN: one round, the joiner votes, the joiner presses LEAVE, and the host must
  show LEFT rather than holding a vote that can never resolve.
- The two-client harness itself. It did reach a synced match start on both peers, same fingerprint,
  before the results screen. It is not in the tree: it was a temporary autoload and was removed.
- The two render scripts. The character frames are in this repository now (section 9), but the
  scripts that produce them are not, so this document describes the pipeline from Bilal's brief and
  from the art itself, never from the scripts.

## 9. Art: frames, the pilot gate, and the render harness

This is the pipeline Bilal settled on 19 December 2026. The frames it produces are in this
repository from `be12c5e` on; the two render scripts are not, so this section describes them well
enough to rebuild. Section 5 records that he approved the art going in.

**How many frames a fighter is, before anything else.** A fighter is 73 frame textures plus
`guard.png`: 74 files, and that is the whole set. Not 78, and not 200. The 78 in a fighter's scene
file is a declaration count, 77 frame slots plus the guard render; four of those slots are declared
and never referenced, so 73 frames are what exist and what the game reads. A new character must not
be built beyond that count.

- Frames per animation, adding to 73: idle 8, walk_forward 6, walk_back 6, crouch_enter 4,
  crouching 3, crouch_exit 4, jump_neutral 4, falling 2, landing 3, punch 7, kick 8, hit_weak 3,
  hit_strong 4, hit_down 3, hit_getup 3, blockstun 4, blocking 1.
- The four declared slots that are never referenced and are not shipped: `blocking_01`,
  `blocking_02`, `hit_down_03` and `hit_getup_00`. The getup poses run `hit_getup_01` to
  `hit_getup_03`, and `hit_down` runs `hit_down_00` to `hit_down_02`. Bilal's own folder still holds
  the four older files, which is why counting that folder gives 78; the game reads the same 73
  frames either way.
- Generating a set costs 62 image generations. That is the pipeline's slot count for a full set,
  exercised on two complete characters, each of which builds to the 74 files above. Which of the
  slots it generates and which it derives is the pipeline's business and is not recorded here.
- Five of the 73 shipped frames happen to be byte-identical to another frame in the same set
  (`idle_06` = `idle_00`, `idle_07` = `idle_01`, `kick_07` = `idle_00`, `punch_06` = `idle_00`,
  `jump_neutral_02` = `jump_neutral_01`). That is what the art contains, not the reason for the 62.

The pipeline itself, in the order it matters:

- **Frames face the opponent, in profile.** A match frame is drawn side-on, facing the opponent, so
  one right-facing set per character is the whole set: the engine mirrors the sprite for the fighter
  on the left. The front-facing pose is used only for the portrait, the select-screen still, the
  intro and the win pose. Do not generate a second, left-facing set.
- **One pilot gate before any full set.** Before a full pose set is generated, five generations of
  the pose are made and Bilal looks at them. The full set runs only after he approves the direction.
  Skipping the gate spends the day's image budget on a direction he will reject.
- **The portrait cutter** cuts the portrait, the face plate the health bar and the select screen
  use, out of the generated frame, so the portrait and the fight frames come from the same art.
  Alternate palettes are recolours of the same frames: the fighter in the tree carries Default and
  Alternative 1, and both palettes carry every correction made to a frame.
- **The image budget is 210 images a day.** A full pose set runs to dozens of frames (62 remained
  after the five-generation pilot at the last count), so one set takes more than one day, and the
  order the poses are made in decides what exists when the budget runs out.
- **The render harness is how a frame is checked without a phone.** It needs Godot 4.7.2 .NET and
  the .NET 9 SDK, a scratch copy of the project, and a virtual display with software GL (Xvfb is
  enough; the software rasterizer does the rendering). An autoload drives both fighters through a
  beat list and saves a screenshot at each beat, so a pose is seen in the real match rather than as
  a loose PNG. The scripts are called `setup_render.sh` and `render_pilot.sh`. They are not in this
  repository at this commit and were not available when this section was written, so their beat
  format has to be rebuilt from this description; `tools/README.md` and the harnesses beside it are
  the working example of the same pattern in this tree.
