# Nizal: the rules that change what we build

Written 13 Dec 2026. Each rule carries the source it came from. Sources are the ones actually read, listed with URLs in `nizal-reading-list.md`. Where two sources disagree I say so and say which one I would follow for a phone fighting game.

Nizal is a 2D pixel fighting game, Tekken-flavoured but side-on, characters are Bilal and his friends, each friend picks his own moves and specials. Modes: offline versus CPU, LAN on the same network, and an online private room. It has to work on a phone.

---

## 1. Scope and build order

**1.1 Two characters is a finished game.** A complete open-source Godot fighter ships with exactly two differentiated shotos, 18 normals each, best-of-3, and a three-level CPU. That is a whole product, not a demo. (shoto-fighter-godot README)

**1.2 Build in this order: local first, then replays, then rollback.** Get two players on one device or one keyboard before anything online. Then make a replay system that plays back recorded inputs; if replays do not desync, the game is deterministic enough for netcode. Only then add state save and load for rollback. (YellowAfterlife, "Preparing your game for deterministic netcode")

**1.3 Design the frame numbers on paper before the engine.** Every move is a row: startup, active, recovery, hitstun, blockstun, damage, hit level. Two characters means roughly 40 rows, which is a spreadsheet, not a programming task. (Capcom SF Seminar Hour 9; Dustloop "Using Frame Data")

**1.4 Cut the roster to what one person can animate.** A commercial studio puts a whole pod (design, narrative, art, engineering, tech art, QA, production, audio) on one character. (Riot, Illaoi in Project L) A two-person mobile studio shipped a whole Punch-Out-style game with 2 artists and 2 programmers. (Punch-Out mobile postmortem) Nizal should launch with 2 to 4 fighters and add friends later as content, not as a launch requirement.

**1.5 Do not punish defence to force aggression.** A trial that removed health on a successful block "felt awful" and sank every decision it touched; the fix was a telegraphed unblockable and a round timer, because defensive play is the stepping stone to aggressive play. (Punch-Out mobile postmortem)

**1.6 Ship a simple mode next to the real one.** The same studio added a one-button casual mode and it became a major driver of new players on phones, with achievements and harder fights locked to the classic mode. (Punch-Out mobile postmortem) For Nizal this is how the friends who do not play fighting games get in.

---

## 2. Engine

**2.1 Sakuga's limits are fixed and they match our scope.** 1v1 only, 2D only, no tag, no 3D, MIT, C#, Godot 4.7 .NET, rollback out of the box, state system, stances, projectiles, a seeded random generator. (Sakuga-Engine README)

**2.2 Its defaults are wrong for us in one specific way.** Our own read of the engine found hitstop defaults of 10 ticks on a normal hit and 14 on a counter. Those are Street Fighter heavy-hit numbers, applied to every jab. Section 4 fixes this.

**2.3 Keep a documented fallback.** If Sakuga's netcode or input layer fights us, the reference to copy is the Godot Rollback Fighter Demo: Delta Rollback (C++ port of Snopek's addon) plus SG Physics 2D, a deterministic physics build, with a FightManager that fixes the order gameplay nodes update. (blast-harbour/Godot-Rollback-Fighter-Demo README)

**2.4 Engine rules that are not negotiable whatever we pick.** One fixed tick (60 Hz), integer or fixed-point maths for anything that affects gameplay, one place where input is polled, and a game state that can be saved and restored in under 10 percent of a frame. Unity's built-in physics is not deterministic without replacing it. (YellowAfterlife) Godot's own advice from the fighting-game skill: a fixed loop with a frame counter, `PhysicsDirectSpaceState.intersect_shape()` for hit detection instead of Area2D signals, `AnimationMixer` in `ADVANCE_MANUAL`, frame data in resources rather than scripts, and no `await` in frame-critical code. (gd-agentic-skills, godot-genre-fighting)

**2.5 Do not reach for IKEMEN Go unless we want MUGEN's content culture.** It is MIT, has GGPO rollback, 8 players and Lua, and inherits a huge library of existing characters and stages, but it also inherits MUGEN's authoring model and its licensing mess. (ikemen-forge engine-setup skill) Nizal is about our own art, so this stays a fallback.

---

## 3. Frame data: the spine of the whole game

**3.1 Every move is startup, active, recovery, plus stun.** Startup is the wait before a hitbox exists, active is when it can hit, recovery is the lockout after. Hitting or being hit adds hitstun or blockstun. (Capcom SF Seminar Hour 9; Celia Wagar, "Frame Data Patterns")

**3.2 Write startup as the frame the move hits, not as a duration.** Capcom switched to this on purpose: a move that "starts up on the 3rd frame" beats a 3 frame advantage, with no arithmetic. A "5 frame startup" waits 4 frames. Dustloop uses the same convention and warns that mixing the two conventions produces off-by-one bugs everywhere. (Capcom Hour 9; Dustloop)

**3.3 Advantage is a formula, not a feeling.**
- Static difference (blocked on the first active frame): `blockstun - ((active - 1) + recovery)`
- Real advantage on a later active frame: `blockstun - (remaining active + recovery)`
- Best case, meaty: `blockstun - recovery`
(Dustloop "Using Frame Data")

**3.4 Balance by range and speed, not by vibes.** Fast, short-range moves are plus on block; slow, long-range moves are minus. Exceptions are allowed but need a cost, and a move that is fast, long and plus breaks the game. (Celia Wagar)

**3.5 Decide per move whether it is safe on block and safe on hit, and treat them separately.** Sweeps are the standard shape: unsafe on block, knockdown on hit. High-damage or combo-starting moves should be unsafe on block. Moves unsafe on hit are usually a mistake. (Celia Wagar)

**3.6 Prevent infinites with pushback, or by arithmetic.** Either give later hits more pushback and range so the loop falls out of range, or make each move's hitstun longer than the next move's startup but shorter than the first move's startup. (Celia Wagar)

**3.7 Damage scaling needs a floor.** One skill pack says 10 percent less damage per hit; a shipped game uses 100/100/80/60/40/20 percent. (godot-genre-fighting; shoto-fighter-godot) For a phone fighting game I would follow the step curve, because it keeps short combos worth learning and stops the long ones from erasing a health bar in a game people play in five-minute sessions.

**3.8 Reaction time sets what is reactable.** Simple reactions average about 13 frames, complex reactions over 20. (Dustloop) Practical rule: anything under 14 frames is a guess, not a reaction, and anything meant to be blocked on sight should be 20 frames or slower. The combat-design skill's 200-300 ms figure agrees, at 12-18 frames. (omer-metin, combat-design)

---

## 4. Game feel: hitstop, shake, flash

**4.1 Hitstop is a mechanic, not a polish pass.** It converts the rest of a move's active frames into recovery, which is what stabilises cancel timing and makes hit-confirming possible at all. (Sonic Hurricane, "Impact Freeze")

**4.2 The numbers disagree, and the disagreement is about genre.** Street Fighter 4 era: light about 9 frames, medium 11, hard 13, with old SF2 at about 14 for everything. (Sonic Hurricane) A shipped pixel indie: sword 4, heavy 5, thrust 3, ranged 1, plus a few frames on a kill. (Cobo Makes Games, hitstop) For Nizal I would follow the indie numbers, not the Street Fighter ones: 4 frames on a jab, 6 on a medium, 8 on a heavy, 12 on a super or a counter hit. The Street Fighter numbers assume a slow neutral where every hit is a commitment; a phone game with friends mashing needs hits that read fast, and a 10 frame freeze on a jab reads as lag.

**4.3 Freeze only the two fighters.** Never stop the whole game. `Engine.time_scale = 0` also freezes particles, UI and, online, everyone else's view. (Cobo Makes Games, godot-hitstop)

**4.4 Write durations in 60 Hz frames, not milliseconds.** Then 4 means 67 ms at any framerate, and a second hit during a freeze extends to whichever ends later. Cap the maximum, and let reduced-motion settings skip it. (Cobo, godot-hitstop)

**4.5 Watch the animation trap.** At animation speed zero, Godot re-fires a method-track key on the frozen frame, so an animation that calls the hit code freezes itself forever. (Cobo, godot-hitstop)

**4.6 Put the screen shake inside the freeze.** The camera jolts while the fighters hold, so the eye keeps track of the fight instead of losing it. (Cobo, hitstop and godot-hitstop) Sakuga has no screen shake in its fighter or camera code, so this is new work for us.

**4.7 Hitstop is one of four feedback layers.** Flash, shake, sparks and knockback dust complete the set; a hit with only hitstop still feels thin. (shipshitgames, fighting-arena skill)

**4.8 Blocked hits get hitstop too.** Impact freeze is generally the same whether a move hits or is blocked. (Sonic Hurricane, in the comments) If it feels bad on block, cut it there rather than removing it from hits.

---

## 5. Input and touch controls

**5.1 Buffer 5 to 10 frames.** Without a buffer, a press one frame early is simply lost. (godot-genre-fighting) A buffer that is too long makes the game do things you no longer want, which is why Smash Ultimate's buffer has its reputation. (Yosi Spring, "Input Buffering")

**5.2 Give newer inputs priority and clear an input once it is consumed.** Otherwise a stored jump fires again the moment it becomes legal. (Yosi Spring)

**5.3 Do not use motion inputs on a phone.** Sirlin's argument, backed by Divekick and Fantasy Strike: removing quarter circles and dragon punches does not remove depth, it moves the game from execution to decisions, and the same control scheme then works on stick, pad and keyboard. (Sirlin, "A New Era of Fighting Games") On glass, a swipe also costs physical energy, so swipes should be reserved for rare actions and never for a core attack. (Punch-Out mobile postmortem)

**5.4 Prefer large regions over buttons.** Punch-Out's mobile port replaced six buttons with four screen quadrants: tap top-right for a right jab, bottom-left for a left hook. It preserved the whole console game with no virtual buttons, because virtual buttons give no tactile feedback and force players to look at their thumb. (Punch-Out mobile postmortem)

**5.5 Teach the regions with fake buttons.** Players are conditioned to tap anything that looks like a button, so a visual that resembles one gets them playing, and then they stop noticing it. (Punch-Out mobile postmortem)

**5.6 Overload inputs rather than adding buttons.** Block became "hold both thumbs down, one on each half of the screen". (Punch-Out mobile postmortem) For Nizal: four attack regions, a block that is a held thumb, and one special that appears only when its meter is full.

**5.7 Size every target at 48 dp, about 9 mm, with 8 dp of space, and treat 7 to 10 mm as the usable range.** (Android Accessibility Help, "Touch target size") I could not read Apple's 44 point figure at the source, so the Android number is the one to build to. On a fighting game this means at most four or five thumb targets, in the lower corners, never in the middle.

**5.8 Measure gesture thresholds in physical distance, not canvas pixels.** A swipe deadzone in canvas units was up to 2.5 times larger on a tablet and felt wrong; the fix was millimetres. (Punch-Out mobile postmortem)

**5.9 Plan for four or more simultaneous touches.** A fighting game needs direction plus two attacks plus block at once. Test on a small phone, not a tablet, and log any dropped touch.

---

## 6. Netcode

**6.1 Rollback, not delay-based.** Delay-based netcode fails on consistency, not on average delay: it has to pause when a packet is late, and it inflates delay for seconds after a spike. Rollback never waits, and only corrects the past. (Infil, "Netcode" parts 1, 3, 4)

**6.2 Run a small fixed input delay with rollback on top.** Killer Instinct and Injustice 2 fix 3 frames; Third Strike Online and Skullgirls let the player choose 0 to 8. (Infil) SnapNet's ladder is the clearest budget: up to 50 ms of latency handled by 3 frames of delay, 50 to 150 ms by up to 6 frames of rollback, anything beyond by more delay. (SnapNet, "Netcode Architectures Part 2") For Nizal I would follow the fixed 2 frames on LAN and fixed 3 frames online, with no player-facing slider, because a slider is a setting our friends will get wrong.

**6.3 Prediction is just "repeat the last input", and that is enough.** About 8 percent of frames contain a new input; a defender holding down-back for 60 frames is predicted perfectly. (Infil) Never predict that a remote player starts an action, because a mispredicted action visibly appears and then aborts. (SnapNet)

**6.4 Cap the prediction window at 100 to 150 ms.** Past that it becomes unplayable, and on a phone with jitter you will hit that ceiling often. (SnapNet) When the cap is hit, stall rather than predict further.

**6.5 Design startup frames to survive rollback.** A remote player sees a move starting a few frames in, so add anticipation frames before the hit becomes active; local players see the whole wind-up, remote players skip it. (SnapNet) This is the same advice as "every attack must telegraph", from the other direction. (omer-metin, combat-design)

**6.6 Two players, one connection, and keep it that way.** Deterministic netcode costs one connection per pair: 1 for two players, 3 for three, 6 for four, 28 for eight. Beyond four players it stops being sensible. (YellowAfterlife) A private room for two is the right shape for Nizal.

**6.7 LAN is not a special case, it is the same code with less to hide.** Same input path, same rollback, with delay at 0 or 1. This is also how we test: two instances on one machine, plus a tool that adds lag and packet loss, is how a shipped indie fighter tests its netcode. (kidagine/Darklings README; YellowAfterlife)

**6.8 Test determinism with replays before writing any netcode.** A replay is a start state plus one input word per frame. If playback matches, the game is deterministic. (YellowAfterlife)

---

## 7. Characters, movesets, roster

**7.1 Write three goals and three guardrails before any move exists.** Riot's process: a core truth in one sentence, then goals (what this character must feel like), then guardrails (what this character must never become), and only then prototypes. (Riot, Illaoi in Project L)

**7.2 Throw out prototypes that break the guardrails, even when they are fun.** Illaoi's first kit spawned tentacles at three ranges, which was fun but made her a zoner; the fix was spawning them only on hit or block, which pushed her into the opponent's face. (Riot)

**7.3 Body size is a design statement.** A big body means a huge hurtbox, massive hits and slower movement; it is decided early, not tuned later. (Riot)

**7.4 Fewer moves, each with several uses.** Fantasy Strike's whole thesis, proven earlier by Divekick's two buttons: a small move list can still produce frame traps, combos and okizeme if each move has more than one job. (Sirlin)

**7.5 Give every friend the same template, then let them fill it.** Archetype, one signature mechanic, six to eight normals, two specials, one super, and a sentence on what the character refuses to be. That is a design brief a non-designer can answer, and it is the shape Riot uses. (Riot; pablolion fighting GDD template)

**7.6 Every character needs a fast normal, a poke, an anti-air and a punish.** Worked example: Ky's fastest move is 4 frames, so against a 5 frame move that leaves him one frame late, he can only trade. (Dustloop) If a friend's character lacks a 4 to 5 frame normal, that character cannot escape pressure.

**7.7 Do not let two characters share one answer.** The shipped two-character game differentiates by role: one zoner with a better fireball and a safe uppercut, one rushdown with speed and a stronger uppercut. (shoto-fighter-godot)

---

## 8. Presentation and performance on phones

**8.1 60 fps is the target, and pixel art is where it gets expensive.** Fighting games suffer under low frame rates more than most genres. (Punch-Out mobile postmortem)

**8.2 Pick a base resolution that scales by whole numbers to common phone widths, and letterbox the rest.** Pixel art looks great on large displays and suffers on small screens or on devices that do not match an integer multiple of its design resolution. (Punch-Out mobile postmortem)

**8.3 Design a 16:9 play area but draw wider and taller.** Phones go to 22:9, tablets to 4:3, so all action stays inside 16:9 while backgrounds bleed outward. Keep health bars and touch graphics pinned to the physical edges, which also keeps them under the thumbs. (Punch-Out mobile postmortem)

**8.4 Keep the download small.** Under 100 MB was the studio's line for being competitive on device and in the store. (Punch-Out mobile postmortem) Pixel art and a handful of stages will clear that easily if we do not ship uncompressed audio.

**8.5 Faster seconds, shorter rounds, no downtime.** The port shortened rounds, made the clock tick faster, and slowed the clock during a combo so winning feels urgent and losing gives relief. (Punch-Out mobile postmortem)

---

## 9. Testing and verification

**9.1 Test the combat logic, not the game.** The two-character reference project has 78 automated tests covering damage scaling, motion detection, frame data, block rules, and one end-to-end test that fires a fireball across the screen and connects. (shoto-fighter-godot)

**9.2 Keep frame data in data files so tests can read it.** Frame data in `.tres` resources or JSON, not in scripts, so a test can assert "this move is -4 on block" without running the game. (godot-genre-fighting; shoto-fighter-godot)

**9.3 Build the debug view early.** Hitbox and hurtbox display, a frame counter, current state name, and an input history. Every source that discusses balancing assumes you can see frames.

**9.4 Verify on a real phone with a real thumb before calling a control scheme done.** The mobile postmortem's worst bug, swipes misread for taps, was invisible until players held their finger still for a heartbeat before swiping, which nobody on the team did. (Punch-Out mobile postmortem)

---

## 10. Where the sources disagree, and what I would do

| Question | Position A | Position B | For Nizal |
|---|---|---|---|
| Hitstop length | 9 to 14 frames (Sonic Hurricane, Street Fighter) | 3 to 5 frames (Cobo, shipped indie) | 4 light, 6 medium, 8 heavy, 12 super. Retune Sakuga's 10/14 defaults down. |
| Input delay | Player-chosen 0 to 8 (Infil, Skullgirls) | Fixed 3 frames (Infil, Killer Instinct) | Fixed. 2 on LAN, 3 online. No slider. |
| Damage scaling | Flat 10 percent per hit (godot-genre-fighting) | Step curve 100/100/80/60/40/20 (shoto-fighter) | Step curve with a floor. |
| Motion inputs | Keep them, they are the genre (classic FGC position, not read at source here) | Remove them, they are an execution tax (Sirlin) | Remove on touch. Optional quarter circles on a controller later, mapped to the same moves. |
| Engine | Sakuga: fastest start, 1v1 only, C# | Godot plus SG Physics 2D plus Delta Rollback: more control, more work | Stay on Sakuga for v1, keep the demo as the fallback. |
| Netcode model | Delay-based: cheap, simple (Infil) | Rollback: consistent (Infil, SnapNet, GGPO) | Rollback. This one is settled. |
| Roster size | Everyone at launch (Bilal's wish) | 2 to 4 (shoto-fighter, Punch-Out team size) | 2 to 4 at launch, friends added as content. |

---

## 11. The short version

1. Two to four characters, one fixed 60 Hz tick, frame data in data files, on paper first.
2. Sakuga Engine, with its hitstop defaults cut roughly in half, screen shake added, and a touch layer that writes into the same per-frame input word the netcode already sends.
3. Four thumb regions, no motion inputs, a held-thumb block, 48 dp targets, physical-millimetre gesture thresholds.
4. Rollback with 2 frames of delay on LAN and 3 online, prediction capped at about 150 ms, startup frames designed to absorb the rollback.
5. Local play, then replays, then netcode. Tests on the frame data, and a real phone in a real hand before any control scheme is called done.
