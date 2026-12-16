# Nizal: handoff for a new model

Pinned state: `github.com/Belal42788/nizal`, branch `instinct/v7`, commit
`23b83594520528ffa7bb16a745283b69d7ffb092` ("Proration, guard crush, hit checks and the results
screen follow the rules", 16 December 2026). Everything below describes that commit, read from the
branch itself. Where I could not check something at that commit, section 8 says so instead of
guessing.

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
- One selectable fighter: Bilal, in two palettes (Default and Alternative 1), listed in
  `Roster.tres`.
- Three stages under `Stages/`: Cairo Street, Sakuga Default, AFF_Legacy.
- Modes as data under `GameModes/`: Versus, Training, Online, Arcade, Replay, Debug.
- Online play is an IP address and port on the same network, through the lobby in
  `Scenes/Lobby.tscn`. The brief's phase 2 (private rooms over Epic Online Services) is not built.
- Touch: a d-pad plus four attack buttons in the fight, touch on side select and character select,
  and a touch pause button. Five-button map: A left punch, B right punch, C left kick with forward+C
  the charge, D right kick with forward+D the throw, E special. The touch layer has no E button, so
  anything that needs E to H cannot be played on a phone; the super was moved onto a stick motion
  plus two buttons instead.
- The results screen offers REMATCH and LEAVE. A rematch needs both players to ask for it.

The plan of record is `docs/design/nizal-brief-v5.txt` (milestone 1 scope, button map, CPU work, the
determinism test, what is out of scope). `docs/design/nizal-build-rules.md` holds the rules that
change what gets built. `docs/claude/` archives outside-model answers and `docs/patches/` holds
earlier patch copies that the commits have superseded; do not apply those patches. `README.md` at
the branch root covers the toolchain, the export and the history, and is the fastest way in.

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

### What landed after those three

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

One caveat on the rematch: the offline path is proven end to end, and the online vote is proven at
the message level between two live instances, but the on-screen reload after both players vote in an
online match had not been shown when I read the branch. Treat the online rematch as unproven.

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
7. `main` is 80 commits behind `instinct/v7` and 0 ahead of it. It holds a squashed import of the
   tree plus a merge of an older v7 state. Work on `instinct/v7` and do not merge `main` back.
8. The version string in `export_presets.cfg` is `0.1.0` (code 1) at this commit, while the releases
   are tagged v0.1.0, v0.1.1 and the pending v0.2.0. The app's own version will not match the
   release, so never use it to tell what a build contains.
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
15. Two comments in the code still say there is no super move in this game, in `GameManager` above
    the hidden meter and in `TouchControls` above the four-button list. Both are stale: the super
    exists, is listed with a cost, and is reachable from the touch controls. Do not trust a comment
    over the data.

## 5. What is open, and whose decision it is

Three things wait on the owner, not on you. Do not settle them by guessing.

- The in-match bar set. He wants the top bar and name plates, the health bar, the meter bar under
  it, and the bottom strip that shows when the fighters trade hits all redone, because he does not
  like how they look and they do not suit the palette. Three directions were drawn for him to
  choose from and none has been chosen. Nothing on the branch restyles them yet.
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

The newest public build is release v0.1.1, published on 15 December 2026 at 23:56 UTC from commit
`21e658886427e8d17073727b82f0ed55c9b2ebc7`, asset `nizal-21e6588.apk` at 116,798,132 bytes. A v0.1.0
release from `3e8415fa` exists as well.

The branch is twelve commits past 21e6588, and every fix in section 3 is inside that span, so
nothing on the branch is in a downloadable build. Do not treat v0.1.1 as evidence about the branch,
and do not report any of these fixes as shipped on the strength of it.

A v0.2.0 release at this tip is being published. It was not live when I checked at 15:02 EET on
16 December, and when it is it will be at
`github.com/Belal42788/nizal/releases/tag/v0.2.0`. Check that page rather than trusting this
paragraph. The pending build is described as a release-configured export signed with a debug key,
which makes it a build for testing and not a store build; I could not open it, so treat that
description as reported rather than verified.

## 8. What I could not verify

- The v0.2.0 build itself. It was not published when I checked, so nothing in section 7 about its
  contents is first hand.
- The online rematch reload, as described at the end of section 3.
- The three HUD design directions. I did not see them and nothing in the branch contains them; only
  the fact that three were drawn and none chosen is on record.
- Whether a touch-only player can dismiss the results screen at this commit. The README lists that
  as an open gap, but its gap list predates the newest commits and I did not re-test it.
- The balance document's own text. I could not open it. The numbers above come from the code and
  from a summary of that document, which agree on the ladder, the health and the super.
- The overlap percentages at contact spacing, as noted in section 5.
- Anything on Android hardware. The fixes in section 3 were proven on desktop, from an exported pack
  and over loopback. None was proven on a phone.
