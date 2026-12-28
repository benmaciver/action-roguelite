# 02: Hunter sprite structure and articulation

**Type:** grilling
**Status:** resolved
**Blocked by:** None

## Question

Should the **Hunter** render as articulated pixel-art parts driven by `HunterPose`, as pre-rendered full-body animation frames with a separate aiming arm and **Weapon**, or as a hybrid of both?

## Answer

- **Body and animation structure:** Pre-rendered full-body pixel-art frames for four animation sets (`idle`, `run`, `jump`, and `fall`), driven by existing `HunterPose` fields (`StridePhase` and `JumpFallFactor`).
- **Facing and mirroring:** Export right-facing sprites only; `Hunter.Game` mirrors sprites horizontally when `Facing` is negative.
- **Aiming arm and Weapon:** Export one separate aiming arm sprite and four separate **Weapon** sprites anchored at a hand pivot.
- **360-degree aim rotation:** `Hunter.Game` rotates the aiming arm and **Weapon** continuously by `AimAngle`, flipping the **Weapon** vertically when `Facing` is negative so it stays upright.
