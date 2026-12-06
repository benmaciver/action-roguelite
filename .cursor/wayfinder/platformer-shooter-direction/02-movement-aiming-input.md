# 02: Movement feel, aiming model, and PC input

**Type:** grilling
**Status:** resolved
**Blocked by:** [01: Distinctive core hook and player fantasy](./01-distinctive-core-hook.md)

## Question

Which aiming model (360-degree cursor aiming, 8-way directional, or cardinal) and movement profile (tight/snappy vs. momentum-based, dash, wall-jump, or jetpack) best serve the core hook? Lock the primary PC input device (keyboard-plus-mouse vs. gamepad) and secondary support expectations.

## Answer

- **Aiming model:** 360-degree free aiming.
- **Primary PC input:** Keyboard-plus-mouse primary, with twin-stick gamepad supported in the vertical slice.
- **Gamepad aiming and switching:** Right stick aims a directional ring reticle at a fixed radius around the hunter; active input switches automatically on last-used device.
- **Movement physics:** Hybrid snappy-momentum (fast ground acceleration, sharp turns, and low air drag so wall-kicks and recoil preserve speed).
- **Traversal kit:** Jump, wall-kick, and double jump (restored on ground landing or wall-kick; no dash or jetpack).
- **Weapon recoil:** Air-only opposite-aim impulse (mid-air shots push opposite the aim vector to assist platforming; ground shots apply minimal push).
