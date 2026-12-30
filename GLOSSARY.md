# Kinetic Roguelite Platforming Shooter

Domain terms for a commercial PC 2D action-roguelite platforming shooter built on a thin rendering and input library.

## Language

**Run**:
A single endless survival attempt from spawn until **Health** reaches zero.
_Avoid_: Match, session

**Level**:
The playable space for one **Wave**, formed from procedurally generated **Chunk**s.
_Avoid_: Room, stage, map

**Flow**:
A continuous 0%–100% momentum meter filled by movement speed, wall-kicks, and airtime that decays when stopping and boosts weapon damage and reload speed.
_Avoid_: Combo, momentum stack, overdrive, charge

**Wave**:
A discrete set of enemies spawned during a **Run** whose defeat opens the **Portal**.
_Avoid_: Stage, round, encounter

**Upgrade Draft**:
A paused 3-choice upgrade selection presented upon entering the **Portal** before the next **Level** loads.
_Avoid_: Shop, terminal, drop menu

**Shield**:
A regenerating protective buffer over **Health** that absorbs incoming damage after a brief hit-free delay.
_Avoid_: Armor, barrier

**Health**:
The permanent hit-point pool beneath **Shield** whose depletion ends the **Run**.
_Avoid_: HP, life, vitality

**Chunk**:
A procedurally generated block of a **Level**, either an arena chunk or a traversal chunk, stitched into a 2D grid to form the **Level** for one **Wave**.
_Avoid_: Tile, screen, segment

**Hunter**:
The player-controlled kinetic sci-fi character with 360-degree aiming, jump, wall-kick, double jump, a starting **Assault Rifle**, and unlockable **Weapon**s.
_Avoid_: Player character, avatar, protagonist

**Walker**:
A ground enemy that patrols and pursues the **Hunter** on foot.
_Avoid_: Grunt, zombie

**Drone**:
A flying enemy that hovers and closes in on the **Hunter**.
_Avoid_: Flyer, bat

**Turret**:
A stationary enemy fixed to a surface that fires at the **Hunter** in range.
_Avoid_: Sentry, cannon

**Brute**:
A slow, heavily armoured enemy that deals heavy damage up close.
_Avoid_: Tank, boss

**Modifier**:
An upgrade offered in an **Upgrade Draft** whose effect stacks on the **Hunter** or a specific **Weapon** for the rest of the **Run**.
_Avoid_: Perk, power-up, buff

**Weapon**:
An equippable firearm (`Assault Rifle`, `Shotgun`, `Sniper Rifle`, or `Grenade Launcher`) used by the **Hunter** during a **Run**.
_Avoid_: Gun, tool, slot

**Portal**:
The exit that opens after a **Wave** is cleared; entering it triggers an **Upgrade Draft** before leading to the next **Level**.
_Avoid_: Door, exit gate, teleporter

**Difficulty**:
A selectable **Run** preset (`Normal`, `Hard`, `Brutal`) that scales enemy bullet speed and enemy spawn count.
_Avoid_: Mode, challenge level, tier

**Air Platform**:
A floating cyan one-way platform that **Hunter** and ground enemies can stand on from above and jump through from below.
_Avoid_: Blue floating platform, ledge, bridge

**Archetype**:
A macro architectural blueprint (`Crucible`, `Gauntlet`, `Bastion`, or `Spire`) for a **Level** that shapes its connectivity, **Chunk** mix, kinetic structure affinity, and visual palette.
_Avoid_: Biome, theme, layout, template

**Moving Platform**:
A one-way platform that travels back and forth along a straight horizontal or vertical track in a **Level**, carrying the **Hunter** and transferring kinetic jump momentum.
_Avoid_: Elevator, slider, hover platform, shuttle

**Launch Pad**:
A floor-mounted pad that propels the **Hunter** upward or at a fixed angle on contact, restoring double jump and granting a brief **Flow** burst.
_Avoid_: Bounce pad, spring, jump pad, booster

**Crumble Platform**:
A temporary one-way platform that breaks shortly after the **Hunter** stands on it and automatically reforms after a brief delay.
_Avoid_: Breakable tile, fragile ledge, temporary surface, phase platform

**Spike Strip**:
An always-active floor hazard that damages the **Hunter** and pops them upward on contact.
_Avoid_: Spikes, thorns, floor trap

**Pulse Beam**:
A periodic energy hazard that cycles through dormant, telegraphed, and active phases across open space to damage the **Hunter** on contact.
_Avoid_: Laser, beam trap, emitter, timed beam

