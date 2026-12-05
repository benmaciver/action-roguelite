# 04: Visual direction and solo asset pipeline

**Type:** grilling
**Status:** resolved
**Blocked by:** [01: Distinctive core hook and player fantasy](./01-distinctive-core-hook.md)

## Question

What visual style (low-res pixel art, vector/geometric, or procedural) and asset pipeline fit a solo commercial developer without a dedicated artist? Define the target internal resolution, camera scaling strategy, and readability requirements for dense platforming combat.

## Answer

- **Visual style and asset pipeline:** Vector/geometric shapes and procedural effects (code-drawn or simple exported shapes, shaders, and particles), with no hand-drawn sprite sheets.
- **Virtual resolution and aspect ratio:** 1920x1080 virtual 16:9 coordinate space rendered at native window resolution, using uniform scaling with black letterbox or pillarbox bars on non-16:9 displays.
- **Camera framing:** Smooth-damped follow camera with velocity and aim look-ahead, plus subtle zoom-out at high speed or high **Flow**.
- **Combat readability hierarchy:** Dark low-contrast background, mid-tone terrain with bright collision edges, and high-saturation glowing entities and projectiles.
- **Procedural animation and Flow feedback:** Procedural multi-part geometry (squash-and-stretch, aim-rotated weapon, recoil kick) with particle trails and glow that scale with **Flow**.
