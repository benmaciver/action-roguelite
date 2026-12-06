## Problem Statement

I am a solo developer who wants to ship a commercial PC 2D action-roguelite platforming shooter. I have a written direction (tickets 01–10) but no playable proof that the core hook works: that moving fast, wall-kicking, and staying airborne to keep **Flow** high feels better than standing still and shooting. I need one playable vertical slice that proves the hook, the tech stack, and the run loop before I invest in full-game content.

## Solution

A single playable, endless **Run** on Windows and Linux/Steam Deck. The player controls a kinetic sci-fi hunter with a pulse rifle, 360-degree aiming, jump, wall-kick, and double jump. Movement fills **Flow**, which boosts weapon damage and reload speed. Each **Wave** is a procedurally generated room of three **Chunks**. Clearing the **Wave** opens a paused 3-choice **Upgrade Draft**, then an exit portal to the next room. Four enemy types scale with survival time. The **Run** ends when **Health** reaches zero, shows survival time, cleared **Wave** count, and seed, and restarts instantly. The game has settings, a best-run record, crash logging, and Steamworks init with a no-Steam fallback.

## User Stories

1. As a player, I want to start a **Run** immediately from launch, so that I reach the action quickly.
2. As a player, I want to aim 360 degrees with the mouse, so that I can shoot in any direction while moving.
3. As a player, I want to aim with a gamepad right stick that moves a ring reticle around the hunter, so that I can play without a mouse.
4. As a player, I want the active input device to switch automatically to the last one used, so that I never open a menu to change it.
5. As a player, I want snappy ground acceleration and sharp turns, so that the hunter feels responsive.
6. As a player, I want low air drag, so that wall-kicks and recoil keep my speed.
7. As a player, I want to jump, so that I can cross gaps and reach platforms.
8. As a player, I want to wall-kick off walls, so that I can climb shafts and gain **Flow**.
9. As a player, I want a double jump that resets on landing or wall-kick, so that I can chain aerial moves.
10. As a player, I want coyote time, jump buffering, a wall-kick grace window, and upward corner correction, so that the controls forgive small timing errors.
11. As a player, I want to drop through one-way platforms with Down + Jump, so that I can move down fast.
12. As a player, I want my bullets to pass through one-way platforms, so that platforms do not block my shots.
13. As a player, I want mid-air shots to push me opposite my aim, so that I can use recoil for platforming.
14. As a player, I want ground shots to give only minimal push, so that ground aiming stays stable.
15. As a player, I want a pulse rifle with fast projectiles, medium damage, and rapid fire, so that combat feels crisp.
16. As a player, I want a **Flow** meter from 0% to 100%, so that I can see my momentum.
17. As a player, I want **Flow** to rise with speed, wall-kicks, and airtime, so that aggressive movement is rewarded.
18. As a player, I want **Flow** to decay when I stop, so that standing still has a cost.
19. As a player, I want higher **Flow** to raise weapon damage and reload speed, so that movement makes me stronger.
20. As a player, I want a visible cue at 100% **Flow**, so that I know I am at peak power.
21. As a player, I want glow, shot pitch and volume, and trail length to scale with **Flow**, so that I feel my momentum.
22. As a player, I want **Flow** frozen during the **Upgrade Draft** and room transition, so that I am not punished for pauses.
23. As a player, I want a **Shield** that recharges after a short hit-free delay, so that I can recover between fights.
24. As a player, I want **Health** under the **Shield** whose loss ends the **Run**, so that failure has stakes.
25. As a player, I want a red vignette flash, a white hunter flash, an invulnerability blink, a hit sound, and a small **Flow** loss when I am hit, so that damage is clear without camera effects.
26. As a player, I want no screen shake or hitstop, so that my movement stays smooth.
27. As a player, I want a pit fall to deal minor damage and return me to safe ground, so that mistakes do not end the **Run** at once.
28. As a player, I want a **Walker** that chases me on the ground, so that I must keep moving.
29. As a player, I want a **Drone** that flies and fires slow telegraphed shots, so that I must watch the air.
30. As a player, I want a **Turret** on walls or ceilings that fires aimed telegraphed shots, so that terrain becomes a threat.
31. As a player, I want a heavy slow **Brute** that resists knockback, so that I face a tough target.
32. As a player, I want enemy shots to be slow, warm-colored, glowing, and telegraphed, so that I can dodge them.
33. As a player, I want my shots to be fast and cool-colored, so that I can tell them from enemy shots.
34. As a player, I want small knockback on hits and a larger burst on kills, so that hits have weight.
35. As a player, I want muzzle flash, hit sparks, and kill bursts, so that shooting is satisfying.
36. As a player, I want enemies to spawn in telegraphed sub-waves around me, so that spawns feel fair.
37. As a player, I want spawn rate and enemy tier to scale with survival time, so that stalling does not help.
38. As a player, I want each **Wave** in one bounded room of three **Chunks** (96×18 tiles), so that the fight space is clear.
39. As a player, I want arena **Chunks** with tiered floors, floating platforms, and cover, so that I have space to fight.
40. As a player, I want traversal **Chunks** with wall-kick shafts, pits, and one-way platform chains, so that movement is tested.
41. As a player, I want every room to be completable with my movement kit, so that the generator never blocks me.
42. As a player, I want every room to contain at least one arena **Chunk**, so that each **Wave** has a real fight.
43. As a player, I want adjacent arena **Chunks** to differ in layout, so that rooms do not repeat.
44. As a player, I want a **Wave** to end when all its enemies are defeated, so that the goal is clear.
45. As a player, I want a paused **Upgrade Draft** with 3 non-duplicate choices after each **Wave**, so that I can build my hunter.
46. As a player, I want modifiers to stack, so that I can specialize.
47. As a player, I want 12 modifiers in four groups (weapon, **Flow**, survival, air recoil), so that choices matter.
48. As a player, I want an exit portal at the right end of the room after the draft, so that I know where to go.
49. As a player, I want the camera to follow smoothly with velocity and aim look-ahead, so that I see where I am heading.
50. As a player, I want the camera to zoom out slightly at high speed or **Flow**, so that I see more when moving fast.
51. As a player, I want a dark background, bright terrain edges, and glowing entities, so that combat stays readable.
52. As a player, I want the game rendered in 1920×1080 virtual space with letterbox or pillarbox bars, so that it looks right on any display.
53. As a player, I want procedural synth sound effects and one looping synth music track, so that the game has audio.
54. As a player, I want separate volume sliders and a music on/off switch, so that I can tune the audio.
55. As a player, I want windowed and borderless fullscreen modes and a VSync toggle, so that the game fits my setup.
56. As a player, I want my settings saved between sessions, so that I set them once.
57. As a player, I want my best run saved, so that I have a score to beat.
58. As a player, I want a **Run** end screen showing survival time, cleared **Wave** count, and seed, so that I can review and share the result.
59. As a player, I want an instant restart from the end screen, so that I can try again fast.
60. As a player, I want the same seed to give the same **Run** layout and spawns, so that results are reproducible.
61. As a player, I want the game to run without Steam, so that I can play without the client.
62. As a player, I want a crash to write a local log and show a message, so that I can report a problem.
63. As a Steam Deck player, I want the game to work with the gamepad and run on Linux, so that I can play on the Deck.
64. As the developer, I want the simulation to run headless with input snapshots, so that I can test it quickly.
65. As the developer, I want fixed 60 Hz ticks with render interpolation, so that the game is deterministic and smooth.
66. As the developer, I want input handled as abstract actions, so that I can add remapping later.
67. As the developer, I want builds that are self-contained for Windows and Linux, so that players need no runtime install.
68. As the developer, I want a generator check that proves the left-to-right path of every **Chunk**, so that bad rooms are rejected before play.

## Implementation Decisions

- **Stack:** C# on .NET 8 with MonoGame 3.8.2+ (DesktopGL). Pure MonoGame rendering (`SpriteBatch`, render target, custom effects). No third-party UI, vector, or ECS libraries. Self-contained builds for Windows and Linux.
- **Game loop:** Disable MonoGame fixed timestep. Run a custom 60 Hz accumulator with clamped delta time. The renderer interpolates between simulation states.
- **Simulation module (`SimulationWorld`):** Pure C# with no graphics dependency. Its interface takes an input snapshot per tick and exposes read-only state for the renderer, plus events (hit, kill, shot, wave clear, draft opened, run end) for audio and effects.
- **Tick phase order:** Input, Hunter and Flow, Weapons and Projectiles, Enemies, Damage, Wave / Upgrade Draft, Cleanup. One seeded RNG per **Run**.
- **Entities:** Typed pools and lists inside the world. Shared traits by composition (**Shield**, **Health**, velocity, hitbox). Projectiles are pooled.
- **Collision:** Axis-aligned tile grid with solid tiles and one-way platforms. Axis-separated swept AABB for bodies. Segment raycasts for projectiles.
- **Input module:** Maps keyboard, mouse, and gamepad to abstract actions plus an aim vector. Gamepad aim uses a ring reticle at fixed radius. The last-used device is active. No remapping.
- **Hunter and Flow:** Hybrid snappy-momentum physics. Flow gain from speed, wall-kicks, and airtime. Decay when stopped. Flow scales damage and reload. Flow freezes during draft and transition. A hit causes a short Flow loss.
- **Weapon:** One fixed pulse rifle. Air-only opposite-aim recoil, minimal ground push.
- **Enemies:** Walker, Drone, Turret, Brute with the behaviors in the stories. Shots are slow and telegraphed. Brute resists knockback.
- **Wave director:** Telegraphed sub-wave spawns around the hunter. Spawn rate and tier weights scale continuously with survival time. A **Wave** clears when all its enemies are gone.
- **Upgrade Draft:** 3 non-duplicate draws from a shared pool of 12 stackable modifiers in four groups. Weapon: damage, fire rate, projectile speed. **Flow**: gain rate, decay reduction, max-**Flow** bonus. Survival: **Shield** recharge, **Shield** capacity, **Health** restore on **Wave** clear. Air recoil: recoil strength, wall-kick reset window, double-jump height.
- **Level generator:** Procedural, seeded, parameterized recipes for arena and traversal **Chunks** (32×18 tiles, 60 px tiles). Every **Chunk** has left and right anchors at the same floor height. The generator places a reachable path first. A headless reachability check using the real movement rules validates it. A failed **Chunk** regenerates with the next seed value. A room is 3 **Chunks**, with at least one arena **Chunk**, and adjacent arena **Chunks** never share a recipe variant. The exit portal is at the right end of the last **Chunk**.
- **Run seed:** One seed drives chunk order, generation, and spawn placement.
- **Renderer:** Reads simulation state only. 1920×1080 virtual canvas with uniform scaling and letterbox or pillarbox. Smooth-damped camera with velocity and aim look-ahead, zoom-out at high speed or **Flow**, scrolling horizontally only. Procedural multi-part geometry with squash-and-stretch, aim-rotated weapon, particles, and glow. No hitstop and no camera shake.
- **Audio:** Procedural synth effects and one looping synth track. Separate volume sliders and a music toggle.
- **Persistence:** Versioned JSON for settings and best run. Atomic write (temp file then rename) in the OS user-data folder. No mid-run save.
- **Platform services:** `Steamworks.NET` init and shutdown only, with a no-Steam fallback. A global exception handler writes a local log and crash file and shows a message. Windowed and borderless fullscreen plus a VSync toggle.
- **Glossary:** `GLOSSARY.md` has no entries yet for the hunter, **Walker**, **Drone**, **Turret**, **Brute**, **Modifier**, and portal. Add them during implementation.

## Testing Decisions

- **Single seam:** `SimulationWorld`, driven by input snapshots and a seed, observed through its read-only state and events. All gameplay behavior is tested here, headless, with no graphics device.
- **What makes a good test:** Feed scripted input snapshots for N ticks, then assert on externally visible state (positions, Flow, Shield, Health, wave and draft state, run end). Do not assert on internal pools, phase internals, or private helpers.
- **Behaviors to cover:** movement and feel helpers (jump, wall-kick, double-jump reset, coyote, buffer, drop-through); air recoil; Flow gain, decay, freeze, and scaling; Shield delay and recharge; damage and **Run** end; each enemy's core behavior; spawn scaling with time; **Wave** clear, draft draw rules (3 distinct, stacking effects), and portal; pit fall recovery; determinism (same seed and inputs give same state); generator validity across many seeds (reachability, anchors, at least one arena, no adjacent same variant).
- **Not tested automatically:** Rendering, audio output, Steamworks, window modes. Verify by hand playtest.
- **Persistence and input mapping:** If tested, use thin tests at their own boundaries (JSON round-trip, atomic write, version handling). These are secondary seams and are optional.
- **Prior art:** None. The repository has no code yet. The first tests set the pattern.

## Out of Scope

- Full game engines, non-PC platforms.
- Content beyond the slice: more biomes, meta-progression, narrative, bosses, win state, more weapons.
- Input remapping, mid-run save, network crash upload.
- Steam achievements, stats, cloud, and leaderboards.
- Exclusive fullscreen.
- Hitstop, screen shake, and any camera effects.
- Hand-drawn sprite sheets.

## Further Notes

- Source: the direction map and tickets 01–10 under `.cursor/wayfinder/platformer-shooter-direction/`.
- The aim of the slice is to test the Flow hook. If movement does not feel good, tune the movement and Flow before adding content.
- Pit falls deal minor damage; the exact values for damage, speeds, and scaling curves are tuning work and are not fixed here.
