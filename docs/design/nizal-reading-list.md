# Nizal: reading list and GitHub sweep

Compiled 13 Dec 2026. Every item below was opened and read, not just seen in a search result. Depth is labelled honestly: FULL = read end to end, PART = read the main body or the first part only, OPENED = opened to confirm it exists, not read.

---

## 1. GitHub searches, and what came back

Twelve searches, so the gaps are documented instead of assumed.

**Web searches against GitHub**
1. "github fighting game engine open source godot rollback netcode"
2. "github fighting game starter template godot 2D engine"
3. "github claude agent skills game development skill pack"
4. "github how to make a fighting game guide repository"
5. "github fighting game frame data reference tool hitbox viewer"
6. "Sakuga fighting game engine github"
7. "github fighting game SKILL.md claude skill pack"
8. "github hitstop implementation fighting game unity godot source"
9. "github fighting game frame data json dataset open source"
10. "github fighting game design document game design doc repository"

**GitHub code search (the real API, not web results)**
11. `repo:jammyfu/open-game-skills filename:SKILL.md fighting` - 4 files.
12. `filename:SKILL.md "fighting game"` - 379 files match. The top 30 were inspected. Nearly all are generic combat skills that mention fighting games in passing.

**What turned up nothing, or close to nothing**
- No book-length "how to make a fighting game" guide exists as a repo. What exists is one curated link list (below), a scatter of tutorials, and many half-finished prototypes.
- None of the big game-dev skill packs has a fighting-game genre. The 79-skill pack covers 12 engines and 11 genres; fighting is not one of them. The 11-genre pack has platformer, FPS, horror, RPG, survival, farming, racing, puzzle, tower defense, classic, roguelike. No fighting game.
- No agent skill or template exists for Sakuga Engine specifically. Nothing at all.
- No touch/mobile fighting-game skill exists anywhere. The only primary source on that is a written postmortem (below).
- Every "frame data" repo is data for someone else's commercial game (Street Fighter, Tekken, Mortal Kombat, Melty Blood). None is reusable for Nizal; they are useful as format examples only.
- Every "hitbox viewer" repo is a memory overlay injected into a commercial game to read its internals. That is exactly the reverse engineering Bilal ruled out, so all of them are excluded on principle, not on quality.

---

## 2. GitHub finds worth reading

### Engines and frameworks

**NoisyChain/Sakuga-Engine** - https://github.com/NoisyChain/Sakuga-Engine (FULL, README)
MIT, Godot 4.7 .NET, C# only. 1v1 2D traditional fighters only, no 3D, no tag. Has rollback out of the box, a state system, stances, projectiles, a pseudorandom generator, game modes, experimental AI, one example character. Wiki has a character-creation guide. Worth it: this is the engine already chosen, and the README sets its hard limits in writing.

**panthavma/castagne** - https://github.com/panthavma/castagne (OPENED via the FGDC list description, site not read)
Godot layer for fighting games with rollback, its own custom language and editor. The main alternative to Sakuga. Its cost is a second language to learn on top of Godot.

**blast-harbour/Godot-Rollback-Fighter-Demo** - https://github.com/blast-harbour/Godot-Rollback-Fighter-Demo (FULL)
Godot 4.2.2, Delta Rollback (a C++ GDExtension port of Snopek's addon) plus SG Physics 2D, a deterministic physics build made for rollback. Has a FightManager node that fixes update order, node state machine, command buffer for quarter circles, pushboxes, hitbox behaviours per block/hit/air-hit, high-low blocking, projectiles, health bars, round restart. Worth it: this is the reference implementation to copy from if Sakuga's netcode fights us.

**ikemen-go / IKEMEN Go** - https://github.com/ikemen-go/Ikemen-GO/releases (PART, via the skill below)
MIT, Go, MUGEN-compatible, GGPO rollback, up to 8 players, Lua scripting, 60 ticks. Worth knowing about: it is the shortest path to a huge existing character/stage ecosystem, and the longest path away from "our own art on our own engine".

**aminRX/shoto-fighter-godot** - https://github.com/aminRX/shoto-fighter-godot (FULL)
A complete Street Fighter II-style game in Godot 4 and GDScript: 18 normals per character, directional blocking, chip damage, throws with tech, knockdown, three specials with L/M/H versions and motion detection, cancels, damage scaling 100/100/80/60/40/20 percent, best-of-3, CPU with 3 levels, 78 passing automated tests. Two characters. Worth it: proof that two characters is a shippable game, and the cleanest example of data-driven frame data we can mirror.

**kidagine/Darklings-FightingGame** - https://github.com/kidagine/Darklings-FightingGame (FULL)
Unity, open for educational use only, not commercial. Deterministic physics and animations, 60 FPS logic tick, hitstop system, rollback, lobby, replay, pixel-perfect camera. Worth it as a reading of how one person structured rollback plus pixel art, not as code to take.

### Resource lists

**ValorZard/fighting-game-dev-resources** - https://github.com/ValorZard/fighting-game-dev-resources (FULL)
The Fighting Game Developer Community's list. Engines, templates, input buffering, a large networking section, animation talks, design reading. Two rules in it are worth copying: no generative-AI sources, and every entry must say why it relates to fighting games. Best single starting point found.

**FightCore/frame-data** - https://github.com/FightCore/frame-data (FULL)
A PostgreSQL database of Smash frame data plus JSON/CSV exports, MIT-ish community project. Not for Nizal's numbers, but it is a working schema for storing moves, hitboxes and frame data if we ever want a viewer.

**gamedev-skills/awesome-gamedev-agent-skills** - https://github.com/gamedev-skills/awesome-gamedev-agent-skills (PART, first third)
79 skills, a router across 12 engines, version-pinned to Godot 4.7.2 and friends. No fighting-game skill. Useful for engine-level Godot habits, not for combat design.

**abagames/agentic-gamedev-skills** - https://github.com/abagames/agentic-gamedev-skills (PART, first third)
37 local skills around one-button mini-games, pixel art, telemetry-guided tuning, plus a Godot mini-game builder. Adjacent, not fighting-specific. Its "one-button" discipline is interesting for a casual phone mode.

### Agent skills that are actually fighting-specific

**devinlee/gd-agentic-skills, `skills/godot-genre-fighting/SKILL.md`** - https://github.com/devinlee/gd-agentic-skills/blob/main/skills/godot-genre-fighting/SKILL.md (PART, first 60 percent)
The single most on-target skill found. Frame data, hitbox/hurtbox, 5-10 frame input buffer, motion inputs, damage scaling, cancel hierarchy, character states, rollback. Written as hard "never do this" rules with Godot specifics: fixed deterministic loop, `intersect_shape()` instead of Area2D signals, `AnimationMixer` with `ADVANCE_MANUAL`, frame data in `.tres` resources, no `await` in frame-critical code, UDP/ENet not TCP. Worth it: the Godot advice is concrete and matches what Sakuga does in C#.

**thedivergentai/gd-agentic-skills** - same skill, a second copy with extra "mandatory reads" for its scripts. https://github.com/thedivergentai/gd-agentic-skills/blob/HEAD/skills/godot-genre-fighting/SKILL.md (PART)

**jammyfu/open-game-skills, `skills/disciplines/fighting-design/SKILL.md`** - https://github.com/jammyfu/open-game-skills/blob/main/skills/disciplines/fighting-design/SKILL.md (FULL)
195 skills in the pack; this one owns match grammar only: neutral, space, round and win rules, roster rules, guard/throw/projectile classes. Deliberately hands timing, hitstop and netcode to other skills. Short and sane. Its pack also lists combat pieces worth stealing by name: `hitstun-recover`, `knockback-launch`, `throw-tech`, `parry-guard`, `wakeup-oki`, `hitbox-hurtbox`, and a runnable 2.5D fighter demo.

**omer-metin/skills-for-antigravity, `skills/combat-design/SKILL.md`** - https://github.com/omer-metin/skills-for-antigravity/blob/main/skills/combat-design/SKILL.md (PART, first 40 percent)
Broad action-combat designer skill: hitstop, i-frames, buffers, telegraphs, poise, enemy archetypes. Its stated reaction-time assumption is 200-300 ms, which is 12-18 frames. Useful as a checklist, generic in its specifics.

**shipshitgames/skills, `skills/fighting-arena/SKILL.md`** - https://github.com/shipshitgames/skills/blob/main/skills/fighting-arena/SKILL.md (FULL)
A build plan for a 4-fighter brawler: required asset classes, an MVP slice in order, VFX list (hit-flash, screen-shake, sparks, knockback dust). Thin on numbers, useful as an asset checklist.

**nategarelik/ikemen-forge, `skills/engine-setup/SKILL.md`** - https://github.com/nategarelik/ikemen-forge/blob/main/skills/engine-setup/SKILL.md (FULL)
IKEMEN Go project layout and config, with real defaults: 60 ticks per second, 99 second rounds, difficulty 1-8, power gain 0.7 of damage dealt and 0.6 of damage taken, 1.5 defence multiplier during supers. Worth it if we ever want MUGEN-style data.

**pablolion/bmad-plugin, fighting GDD template** - https://github.com/pablolion/bmad-plugin/blob/main/plugins/bmad/skills/gds-create-gdd/game-types/fighting.md (FULL)
A blank but well-organised fighting game design document: roster and archetypes, move lists and frame data, combo system, defensive mechanics, stage design, single player modes, competitive features. Use it as the shape of our own design doc.

---

## 3. Articles and guides

**1. Sonic Hurricane, "Impact Freeze" (2010)** - https://sonichurricane.com/?p=1043 (FULL, including the comment thread)
The clearest explanation of hitstop as a mechanic, not a polish effect. Light attacks freeze about 9 frames, medium 11, hard 13; old Street Fighter 2 froze everything about 14. Hitstop converts the rest of a move's active frames into recovery, stabilises cancel timing, and is what makes hit-confirming possible. Projectiles freeze the victim but not the attacker. Worth it: the best single source on the subject.

**2. Cobo Makes Games, "What is hitstop? How long it should be, with real numbers"** - https://cobomakesgames.com/blog/glossary/hitstop/ (FULL)
A two-person studio's shipped numbers: sword 4 frames, heavy 5, harpoon thrust 3, ranged 1, a kill a few more. Freeze only the fighters, never the whole game. Worth it: the modern indie counterweight to the Street Fighter numbers.

**3. Cobo Makes Games, godot-hitstop addon** - https://github.com/Cobo-Makes-Games/godot-hitstop (FULL)
The working implementation of the above: durations in 60 Hz frames, freezes that extend to whichever hit ends later, exact state restore, reduced-motion skip, a 12-frame cap, and the trap where `AnimationPlayer` at speed zero re-fires a method key and freezes itself forever. Worth it: read this before hand-rolling hitstop in Godot.

**4. Celia Wagar, "Frame Data Patterns that ALL Game Designers Should Know" (2023)** - https://critpoints.net/2023/02/20/frame-data-patterns-that-all-game-designers-should-know/ (FULL)
The design grammar of frame data: plus and minus, frame traps, true blockstrings, links versus cancels, why long-range moves get less advantage and more startup, how infinites happen and how pushback prevents them, and the rule that a game about neutral hits should give everything so much pushback that nothing combos. Worth it: this is the chapter that turns frame data into design decisions.

**5. Capcom, SF Seminar "Hour 9: The Basics of Attack Composition"** - https://game.capcom.com/cfn/sfv/column/131432?lang=en (FULL)
Capcom teaching their own game: startup, active, recovery, gaps between multi-hit active frames, and the convention that startup is written as the frame a move hits, so a "5 frame startup" waits 4 frames. Worth it: primary, and it settles the off-by-one argument.

**6. Dustloop, "Using Frame Data"** - https://www.dustloop.com/w/Using_Frame_Data (FULL)
The formulas, worked through real matchups. Static difference = blockstun minus ((active - 1) + recovery). Meaty maximum advantage = blockstun minus recovery. Human reaction: simple about 13 frames, complex over 20. Worth it: the maths we will actually implement.

**7. Tony Cannon via Game Developer, "The lag-fighting techniques behind GGPO's netcode" (2012)** - https://www.gamedeveloper.com/programming/the-lag-fighting-techniques-behind-ggpo-s-netcode (FULL)
The original description of speculative execution for fighting games: run locally without waiting, guess remote inputs, rewind and re-simulate when the guess was wrong. Worth it: short, primary, and the reason every modern fighter works online.

**8. Infil, "Netcode" parts 1, 3, 4 (2019)** - https://words.infil.net/w02-netcode.html (PART: parts 1, 3 and 4 read fully; part 2 skipped)
The community's reference article. Delay-based netcode fails on consistency, not on average delay. Rollback prediction is just "repeat the last input", and only about 8 percent of frames actually contain a new input. Modern rollback games run a fixed delay with rollback on top: Killer Instinct and Injustice 2 fix 3 frames, Third Strike Online and Skullgirls let players choose 0 to 8. Killer Instinct played Singapore to the US east coast at close to 200 ms. Worth it: read before touching netcode.

**9. SnapNet, "Netcode Architectures Part 2: Rollback" (2023)** - https://www.snapnet.dev/blog/netcode-architectures-part-2-rollback/ (FULL)
The engineering version: state serialisation, input decay (100, 66, 33, 0 percent over four predicted frames), why predicting an action is worse than predicting nothing, the 100-150 ms ceiling on prediction, and a concrete budget ladder: up to 50 ms handled by 3 frames of input delay, 50 to 150 ms by up to 6 frames of rollback, beyond that by more delay. Also the performance maths: 15 frames of resimulation inside 16.66 ms leaves about 1.1 ms of CPU per simulated frame. Worth it: the most useful netcode numbers found.

**10. YellowAfterlife, "Preparing your game for deterministic netcode" (2021)** - https://yal.cc/preparing-your-game-for-deterministic-netcode/ (FULL)
A tiered checklist from local multiplayer to rollback: one input polling point, replays as the determinism test, arbitrary numbers of logic frames per render frame, state save and load under 10 percent of frame time. Notes that lockstep is a bad fit for mobile and Switch because of unstable connections, and that Unity's built-in physics is not deterministic. Worth it: this is the order we should build things in.

**11. Benjamin Ritter, "Reworking PUNCH-OUT!! for Mobile" (2020)** - https://www.gamedeveloper.com/business/reworking-punch-out-for-mobile-an-extremely-deep-dive-into-election-year-knockout (FULL)
The only substantial primary source found on putting a timing-based fighting game on a phone. Quadrant taps instead of virtual buttons, swipes reserved for rare actions because they cost energy, block as both thumbs held down, fake button art to teach the quadrants, 45 second rounds with faster ticking seconds that slow during combos, 60 fps target, under 100 MB, 16:9 play area with art bleed to 21:9 and 4:3, swipe deadzones in physical millimetres not canvas pixels, low-end devices with as little as 24 MB of RAM, two artists and two programmers. Worth it: every mobile decision in the rules document leans on this.

**12. Riot Games, "/dev: Illaoi in Project L" (2022)** - https://www.riotgames.com/en/news/dev-illaoi-in-project-l (FULL)
How a professional studio designs one fighting-game character: a designer, writer and artists in one pod, a written core truth, then explicit goals and guardrails before any move exists, then prototypes that get thrown out when they break the guardrails. Illaoi's first kit made her a zoner, which contradicted her, so the tentacles moved to spawn only on hit or block. Worth it: this is the template for Bilal's friends designing their own characters.

**13. David Sirlin, "A New Era of Fighting Games" (2015)** - https://www.sirlin.net/posts/a-new-era-of-fighting-games (FULL)
The argument for fewer moves and no motion inputs: Divekick proved two buttons carry real fighting-game depth, Fantasy Strike needs only left, right and three buttons, and simple controls work on stick, pad and keyboard equally. Explicitly not dumbing down, because the emphasis moves to decisions. Worth it: the design position we should adopt for touch.

**14. Yosi Spring, "Input Buffering, Action Canceling, and also Forbidden Knowledge" (2022)** - https://medium.com/@yosispring/input-buffering-action-canceling-and-also-forbidden-knowledge-47a3f8a95151 (FULL)
Buffers make early presses work; buffers that are too long make the game do things you no longer want (Smash Ultimate's reputation), so give priority to newer inputs and clear an input once it is consumed. Hold inputs are the simpler cousin. Action canceling covers late presses. Negative input delay is possible and mostly a bad idea. Worth it: the practical rules for a buffer that helps instead of annoying.

**15. Android Accessibility Help, "Touch target size"** - https://support.google.com/accessibility/android/answer/7101858 (FULL)
48 by 48 dp minimum, at least 8 dp apart, which is about 9 mm, and a recommended physical range of 7 to 10 mm. Worth it: one hard number for the touch layout.

**16. Wavu Wiki and SuperCombo** - https://wavu.wiki/ and https://wiki.supercombo.gg/w/Street_Fighter_6 (OPENED)
The two community frame-data wikis (Tekken and Street Fighter). Opened to confirm the format: per move, startup/active/recovery, on block, on hit, damage, hit level. Worth copying the table shape, not the numbers.

---

## 4. Inaccessible or not read

- Apple's Human Interface Guidelines layout page returned no readable content (JavaScript-only). The 44 point touch target figure is well known but I did not read it at the source, so the rules document uses the Android figure, which I did read.
- Castagne's own documentation was not read. Only the FGDC description and a search snippet, so any claim about Castagne in the rules document is marked as second-hand.
- `owencmyk.xyz/designing-fighting-games/hold-buffers/` returned an empty page (JavaScript-only). Not used.
- The 18-minute GDC talk "Rolling with the Punches: Reinventing Fighting Games for Mobile" exists on the GDC Vault but has no transcript, so nothing from it is used.
- Infil's netcode part 2 was skipped; parts 1, 3 and 4 carried the substance.
