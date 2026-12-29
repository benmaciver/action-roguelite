## Problem Statement

Players can only build and play the game on Windows and Linux PCs using keyboard/mouse or a gamepad. There is no Android build target in `./publish.sh`, and no touch controls exist for playing a **Run** or navigating menus on a phone.

## Solution

Add Android as a supported target platform with full touch controls and gamepad support, and update `./publish.sh` to produce a debug-signed `android-arm64` APK ready to install on an Android device alongside the PC builds. On Android, players use twin-stick virtual touch controls during combat and direct tap interactions in menus, while automatically hiding touch controls whenever a physical gamepad is active.

## User Stories

1. As a player, I want to run `./publish.sh` and get an Android APK in `artifacts/android/`, so that I can download and install the game on my phone without extra manual build steps.
2. As a developer, I want `./publish.sh` to accept an optional target filter (such as `./publish.sh android`), so that I can build only Android or only PC targets when iterating.
3. As an Android player, I want the game locked to landscape fullscreen with safe margins, so that system bars and display cutouts do not block gameplay or touch controls.
4. As an Android player, I want a left virtual movement stick, so that I can move the **Hunter** left and right smoothly.
5. As an Android player, I want tilting the left virtual stick downward to trigger drop-through (`Down`), so that I can drop through an **Air Platform** without a separate button.
6. As an Android player, I want a right virtual aim-and-fire stick that aims 360 degrees and fires the equipped **Weapon** as soon as I drag past its deadzone, so that twin-stick combat feels immediate on a touchscreen.
7. As an Android player, I want a dedicated on-screen jump button, so that I can jump, double jump, and wall-kick while moving and aiming.
8. As an Android player, I want a dedicated on-screen weapon-cycle button, so that I can switch between unlocked **Weapon**s during a **Run**.
9. As an Android player, I want touch controls placed in full screen space rather than constrained inside the 1920×1080 letterbox canvas, so that my thumbs can rest comfortably near the edges of wide phones.
10. As an Android player, I want an on-screen pause/settings button during a **Run**, so that I can open settings or start a new **Run** without a keyboard or gamepad.
11. As an Android player, I want to tap settings rows, toggles, sliders, and confirmation buttons directly on screen, so that I can configure audio and **Difficulty** by touch.
12. As an Android player, I want PC-only display options (`WindowMode` and `VSync`) hidden in the Android settings menu, so that I only see options that apply to my device.
13. As an Android player, I want a brief touch lockout when an **Upgrade Draft** opens after clearing a **Wave**, so that active combat thumb presses do not accidentally pick a **Modifier**.
14. As an Android player, I want to tap an **Upgrade Draft** card once to select it and tap it again (or a Confirm action) to confirm it, so that I can inspect **Modifier** choices safely before committing.
15. As an Android player, I want to tap end-of-**Run** actions directly on the Run Over screen, so that I can restart a **Run** by touch.
16. As an Android player with a controller, I want on-screen touch controls to hide automatically when I use a gamepad and reappear when I touch the screen, so that the display stays uncluttered.
17. As a PC player, I want keyboard/mouse and gamepad support to remain unchanged, with touch controls never shown on PC.

## Implementation Decisions

- **Platform Project Split**: Keep the PC desktop head (`Hunter.Game`, `net8.0`, `DesktopGL`, `Steamworks.NET`) and add a thin Android head (`Hunter.Android`, `net8.0-android`, `MonoGame.Framework.Android`). Share rendering, audio, and input-sampling code between both heads while keeping `Hunter.Sim` pure .NET.
- **Input Routing Extension**: Extend `InputRouter` and `InputDeviceKind` in `Hunter.Sim` with a `Touch` device mode alongside `KeyboardMouse` and `Gamepad`. `RawGameplayInput` gains touch movement, drop-through, jump, aim-and-fire stick, and weapon-cycle fields. Touch input switches `ActiveDevice` to `Touch`; gamepad input switches `ActiveDevice` to `Gamepad`.
- **Virtual Touch Controls (Simulation & Rendering)**:
  - Model virtual control layout, stick deadzones, button hit-testing, and pointer tracking in `Hunter.Sim` so touch behavior is unit-testable without MonoGame.
  - Virtual sticks live in full window/screen coordinates with safe-area margins so wide-screen phones use side letterbox space.
  - Right stick aims and fires immediately once displacement exceeds its deadzone.
  - On-screen touch controls render only when running on Android and `ActiveDevice != InputDeviceKind.Gamepad`.
- **Touch Menu & Overlay Interaction**:
  - Extend `OverlayController` and `OverlayRawInput` (or add direct touch-action inputs alongside existing directional inputs) in `Hunter.Sim` to support pointer tap/drag on settings rows, `New Run` confirmation, Run Over restart, and **Upgrade Draft** cards.
  - When **Upgrade Draft** opens, apply a short touch-input lockout window before accepting card taps. Require one tap to highlight/select a card and a second tap on the selected card (or a Confirm button) to apply the **Modifier**.
  - Pass a platform capability flag (or settings filter) so `OverlayController` / `OverlayViewProjection` hides `WindowMode` and `VSync` on Android.
- **Android Bootstrap & Lifecycle**:
  - Configure `Hunter.Android` with landscape orientation (`SensorLandscape`), immersive fullscreen, and debug-signed `android-arm64` APK packaging for direct phone sideloading.
  - Persist settings and best runs using the app's Android private storage directory via `UserDataStore`.
- **Build & Publish Script**:
  - Update `./publish.sh` to build `win-x64`, `linux-x64`, and `android-arm64` (outputting the APK to `artifacts/android/`), and accept an optional target filter argument (e.g., `win-x64`, `linux-x64`, `android`, or all by default).
  - Ensure `./scripts/check.sh` continues to validate PC build, formatting, and all `Hunter.Sim` tests cleanly.

## Testing Decisions

- **Good Tests**: Test external behavior through public simulation APIs (`InputRouter.Update`, `OverlayController.Update`, and virtual touch layout/state APIs) without asserting internal private state.
- **Modules Tested**:
  - `InputRouter` (following `InputRouterTests`): `Touch` device activation, `Gamepad` ↔ `Touch` switching, right-stick aim-and-fire deadzone threshold, left-stick horizontal movement and downward drop-through threshold, jump and weapon-cycle pass-through.
  - Virtual touch controller / hit-testing in `Hunter.Sim`: multi-touch pointer assignment (left stick vs right stick vs buttons), safe-margin placement in wide screen coordinates, and screen-to-canvas coordinate mapping for menu taps.
  - `OverlayController` (following `OverlayControllerTests`): **Upgrade Draft** open lockout period, two-tap select-then-confirm flow, direct settings row/slider/toggle taps, `RunOver` tap restart, and hiding PC-only display rows on Android.
- **Verification**: Run `./scripts/check.sh` for all `Hunter.Sim` unit tests and formatting, plus `./publish.sh android` to verify the `android-arm64` APK builds cleanly.

## Out of Scope

- iOS support or App Store packaging.
- Google Play Store release keystore signing, AAB bundle publishing, or Play Games / achievements integration.
- Customizable/repositionable HUD layout editor for touch controls.
- Supporting touch controls on PC touchscreens.

## Further Notes

- Building the Android target requires the .NET `android` workload (`dotnet workload install android`) and Android SDK build tools/platforms in the build environment.
