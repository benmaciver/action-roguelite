# 02: Live-reloading HTML preview server

**Spec:** .cursor/specs/hunter-weapon-visuals.md

**What to build:** Add the `preview` subcommand to the standalone asset generator so developers can run a local HTTP server hosting an HTML viewer that watches the recipe parameter file and auto-reloads on save, with view-only controls for zoom, pixel grid overlay, background color toggle, **Hunter** pose selector (`idle`, `run`, `jump`, `fall`), and a 360-degree **Weapon** aim slider.

**Blocked by:** 01: Standalone asset generator and export pipeline

**Status:** ready-for-agent

- [ ] `preview` subcommand starts a local HTTP server (respecting optional `--scale` flag) and serves an interactive HTML viewer.
- [ ] Viewer watches the recipe parameter file and automatically reloads rendered sprites when saved.
- [ ] Viewer exposes controls for zoom, pixel grid overlay, background toggle, pose selector (`idle`, `run`, `jump`, `fall`), and 360-degree **Weapon** aim slider.
- [ ] Automated tests cover the preview endpoint/rendering contract without requiring a live browser.
