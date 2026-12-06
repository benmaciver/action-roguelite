# 08: Combat feel and juice

**Type:** grilling
**Status:** resolved
**Blocked by:** [01: Distinctive core hook and player fantasy](./01-distinctive-core-hook.md), [02: Movement feel, aiming model, and PC input](./02-movement-aiming-input.md)

## Question

How should hitstop, screen shake, enemy knockback, projectile handling, and audio feedback work during combat to reinforce high-speed 360-degree shooting and **Flow**?

## Answer

- **Hitstop:** None. Hits show through flash, knockback, and sound so **Flow** movement stays smooth.
- **Screen shake:** None. No camera effects at all (no shake, no zoom pulse). Shots and kills use muzzle flash, hit sparks, kill bursts, and particles.
- **Player damage feedback:** Red screen-edge vignette flash, white flash on the hunter, brief invulnerability blink, sharp hit sound, and a short **Flow** loss.
- **Enemy knockback:** Small impulse per hit; heavy enemies resist; kills give a larger burst. Runs in the headless `SimulationWorld`.
- **Projectiles:** Player shots are fast, short-lifetime, with swept collision against the tile grid and pooled objects (no hitscan). Enemy shots are slow so the player can dodge them.
- **Enemy shot readability:** Warm color, distinct shape, and bright glow against the player's cool color, plus a short telegraph before firing.
- **Flow feedback:** Glow, shot pitch/volume, and trail length scale with **Flow**; a short cue plays at 100% **Flow**.
- **Audio:** Procedural synth sound effects in code, one looping synth music track, separate volume sliders, and a music on/off switch.
