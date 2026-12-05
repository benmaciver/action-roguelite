# Thin-Library Stack Options for Commercial PC 2D Action-Roguelite

Research evaluating thin rendering/input libraries for a commercial, solo-developed PC (Windows/Linux) 2D action-roguelite platforming shooter built from scratch (no full game engines).

---

## Executive Comparison Matrix

| Library (Language) | License | Steamworks Integration | 2D Batching & Rendering | Gamepad / Input / Rumble | Audio Mixing | Solo Ergonomics & PC Packaging |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **SDL3** (+ `SDL3_mixer`) (C/C++) | **zlib** | First-class native C/C++ SDK; `SDL_GetGamepadSteamHandle` bridges Steam Input | Always-on automatic batching in `SDL_Renderer`; `SDL_GPU` for modern shaders | Best-in-class `SDL_Gamepad` mapping DB + `SDL_RumbleGamepad` | `SDL3_mixer` (zlib): multi-track, DSP effects, WAV/OGG/MP3/FLAC/Opus | Low-level C API; requires CMake/vcpkg/packaging discipline on Win/Linux |
| **Raylib 5.5** (C/C++ or bindings) | **zlib** | Native C/C++ Steamworks SDK (`steam_api.h`); no built-in Steam Input bridge | `rlgl` automatic vertex batching (default 8,192 elements), OpenGL | Built-in `IsGamepad*` / `GetGamepadAxisMovement`; `SetGamepadVibration` added in 5.5 (unsupported on default GLFW desktop backend) | `raudio` (`miniaudio`): `Sound` + `LoadSoundAlias` + `Music` streaming; no built-in DSP bus/effect graph | Very fast iteration, single-header-style ergonomics, easy static builds |
| **MonoGame 3.8.2+** (C# / .NET 8) | **Ms-PL** | Mature MIT wrappers (`Steamworks.NET`, `Facepunch.Steamworks`) | `SpriteBatch` with explicit `SpriteSortMode` (`Deferred`, `Texture`, `FrontToBack`, etc.) + HLSL/GLSL shaders | Built-in `GamePad.GetState`, deadzones, `GamePad.SetVibration` | `SoundEffect` / `SoundEffectInstance` (256 desktop voices) + `Song` streaming | Productive C#/.NET 8 tooling; MGCB content pipeline adds build friction; self-contained .NET publish |
| **LÖVE (Love2D)** (LuaJIT) | **zlib** | Proven `luasteam` (MIT) + Valve SDK (e.g., *Balatro*) | Built-in `love.graphics.newSpriteBatch` + GLSL shaders | SDL2-backed `love.joystick` with `SDL_GameControllerDB` + `Joystick:setVibration` | OpenAL Soft `love.audio` + `Source:clone()` + `love.audio.setEffect` (reverb/filters) | Fastest solo prototyping; `.love` fusing to `love.exe` / AppImage; dynamic Lua scaling requires discipline |
| **SFML 3.0** (C++17) | **zlib** | Native C/C++ Steamworks SDK | **No automatic sprite batching**; manual `sf::VertexArray` / `sf::VertexBuffer` required | Raw `sf::Joystick` (no standardized gamepad mapping DB, **no native rumble**) | `sf::Sound` / `sf::Music` on `miniaudio` (replaced OpenAL in SFML 3.0) | Clean C++17 OOP API, but missing batching, gamepad mapping, and rumble create extra work |
| **Rust: `macroquad`** (Rust) | **MIT OR Apache-2.0** | Community `steamworks` crate (`crates.io`, MIT/Apache-2.0) | Automatic 2D geometry batching via `miniquad` | **No built-in gamepad/rumble** in core; requires external `gilrs` or `gamepads` crate | Built-in `quad-snd` module for SFX and music | Zero-friction `cargo build`, single native binary; smaller ecosystem for Steam Input edge cases |
| **Rust: `ggez`** (Rust) | **MIT** | Community `steamworks` crate | `wgpu`-backed rendering; meshes/canvas (`InstanceArray` / draw params) | Built-in `gilrs` event integration | `rodio` audio crate integrated into `AudioContext` | Good Rust ergonomics, heavier `wgpu` dependency tree and slower clean builds |
| **Rust: `sdl2` / `sdl3`** (Rust) | **MIT** (bindings) + **zlib** (SDL) | Community `steamworks` crate + SDL gamepad/Steam Input | SDL `Renderer` always-on batching (`sdl3`) or `Canvas` (`sdl2`) | Full SDL gamepad mapping DB and rumble | `sdl2::mixer` or `rodio` / `kira` | Combines Rust safety with SDL's input/Steam reliability; requires linking C SDL libs |

---

## Detailed Evaluation by Library

### 1. SDL2 / SDL3 (C / C++)

* **Licensing & Commercial / Steamworks:**
  * SDL2, SDL3, and `SDL_mixer` / `SDL3_mixer` are licensed under the permissive **zlib license**, allowing commercial, closed-source distribution and static or dynamic linking without royalties ([SDL License](https://www.libsdl.org/license.php), [SDL3_mixer](https://github.com/libsdl-org/SDL_mixer)).
  * Native C/C++ integration with the Valve Steamworks SDK (`steam_api.h`) is direct. SDL3 provides [`SDL_GetGamepadSteamHandle`](https://wiki.libsdl.org/SDL3/SDL_GetGamepadSteamHandle) to bridge `SDL_Gamepad` with Steam Input virtual controllers and avoid double-input bugs ([SDL3 Wiki](https://wiki.libsdl.org/SDL3/SDL_GetGamepadSteamHandle), [Steamworks Steam Input Docs](https://partner.steamgames.com/doc/features/steam_controller)).
* **2D Rendering & Batching:**
  * In SDL3, the 2D `SDL_Renderer` API **always uses automatic batching** across all backends ([SDL3 Render API](https://wiki.libsdl.org/SDL3/CategoryRender)).
  * SDL3 also introduces [`SDL_GPU`](https://wiki.libsdl.org/SDL3/CategoryGPU), a modern cross-platform GPU API (Vulkan, D3D12, Metal) for custom shaders, post-processing, and high-throughput 2D pipelines without writing separate graphics backends.
* **Input Handling:**
  * Industry-standard keyboard, relative/raw mouse, and `SDL_Gamepad` (backed by `SDL_GameControllerDB`) with hot-plugging and `SDL_RumbleGamepad` (left/right motor rumble) ([SDL3 Gamepad API](https://wiki.libsdl.org/SDL3/SDL_RumbleGamepad)).
* **Audio Mixing:**
  * `SDL3_mixer` (rewritten for SDL3, zlib-licensed) supports multi-channel/track mixing, WAV/OGG/MP3/FLAC/Opus decoding, and DSP effects ([SDL_mixer Repo](https://github.com/libsdl-org/SDL_mixer)).
* **Solo Ergonomics & PC Packaging:**
  * Lower-level C API means writing more boilerplate (asset loading, text/UI, math) than Raylib or LÖVE.
  * CMake + vcpkg/FetchContent on Windows and Linux is standard, producing lean native binaries with minimal runtime dependencies.

---

### 2. Raylib (5.5) (C / C++ or Language Bindings)

* **Licensing & Commercial / Steamworks:**
  * Licensed under **zlib/libpng**, permitting commercial closed-source games with static or dynamic linking ([raylib License](https://github.com/raysan5/raylib/blob/master/LICENSE)).
  * Direct C/C++ linkage to Valve's Steamworks SDK (`steam_api.h`). No built-in Steam Input virtual handle bridge like SDL3, unless compiled with Raylib's optional SDL backend (`PLATFORM_DESKTOP_SDL`).
* **2D Rendering & Batching:**
  * `rlgl` provides an immediate-mode-style 2D/3D API (`DrawTexturePro`, `DrawRectangle`, etc.) that automatically batches vertices into a CPU/GPU buffer (`RL_DEFAULT_BATCH_BUFFER_ELEMENTS`, default 8,192 elements) and flushes on buffer fill or texture/shader/blend state change ([raylib rlgl](https://github.com/raysan5/raylib/blob/master/src/rlgl.h)).
* **Input Handling:**
  * Built-in `IsKey*`, `GetMousePosition`/`GetMouseDelta`, `IsGamepadButton*`, and `GetGamepadAxisMovement` ([raylib.h](https://github.com/raysan5/raylib/blob/master/src/raylib.h)).
  * **Key caveat for action shooters:** `SetGamepadVibration()` was added in Raylib 5.5, but on the default GLFW desktop backend it can report `WARNING: SetGamepadVibration() not available on target platform` ([raylib 5.5 Release / Issues](https://github.com/raysan5/raylib/issues/4613)). Using the SDL desktop backend (`PLATFORM_DESKTOP_SDL`) or external input code is needed for reliable desktop rumble.
* **Audio Mixing:**
  * Built-in `raudio` module powered by `miniaudio` supports WAV, OGG, MP3, FLAC, QOA, XM, and MOD ([raylib raudio](https://github.com/raysan5/raylib/blob/master/src/raudio.c)).
  * Supports overlapping SFX via `LoadSoundAlias()` (sharing decoded audio data) and disk-streamed `Music`, with per-sound volume, pitch, and pan, but no built-in mixer bus/effect graph.
* **Solo Ergonomics & PC Packaging:**
  * Outstanding solo ergonomics: small, flat C API, minimal boilerplate, and straightforward static builds on Windows and Linux.

---

### 3. MonoGame (3.8.2 / 3.8.3, .NET 8) (C#)

* **Licensing & Commercial / Steamworks:**
  * Licensed under the **Microsoft Public License (Ms-PL)**, allowing commercial, closed-source distribution royalty-free ([MonoGame LICENSE](https://github.com/MonoGame/MonoGame/blob/develop/LICENSE.txt)).
  * Mature MIT-licensed C# wrappers exist for Steamworks: [`Steamworks.NET`](https://github.com/rlabrecque/Steamworks.NET) and `Facepunch.Steamworks` ([MonoGame Docs / Steamworks.NET](https://github.com/rlabrecque/Steamworks.NET)).
* **2D Rendering & Batching:**
  * `SpriteBatch` is battle-tested for 2D action games, supporting `SpriteSortMode` (`Deferred`, `Immediate`, `Texture`, `BackToFront`, `FrontToBack`) and custom HLSL/GLSL `Effect` shaders ([MonoGame SpriteSortMode Docs](https://docs.monogame.net/api/Microsoft.Xna.Framework.Graphics.SpriteSortMode.html)).
* **Input Handling:**
  * Built-in `Keyboard`, `Mouse`, and `GamePad` (`GamePad.GetState`, deadzone modes, `GamePad.SetVibration` for rumble) ([MonoGame Input Docs](https://docs.monogame.net/api/Microsoft.Xna.Framework.Input.html)). DesktopGL builds use SDL2 under the hood for controller mapping.
* **Audio Mixing:**
  * `SoundEffect` / `SoundEffectInstance` (up to 256 concurrent instances on Desktop platforms; exceeding throws `InstancePlayLimitException`) with volume, pitch, pan, and looping, plus `MediaPlayer`/`Song` for music ([MonoGame SoundEffectInstance Docs](https://docs.monogame.net/api/Microsoft.Xna.Framework.Audio.SoundEffectInstance.html)).
* **Solo Ergonomics & PC Packaging:**
  * Strong C#/.NET 8 IDE/debugging experience (MonoGame 3.8.2+ targets .NET 8 and makes MGCB a local project tool) ([MonoGame 3.8.2 Release](https://monogame.net/blog/2024-08-16-monogame-382/)).
  * Friction points: MGCB (Content Pipeline) adds asset-build complexity, and shipping requires self-contained .NET 8 runtime publishing (larger package size) or careful NativeAOT trimming configuration.

---

### 4. LÖVE / Love2D (LuaJIT)

* **Licensing & Commercial / Steamworks:**
  * Licensed under the **zlib license**, permitting commercial distribution without royalties ([LÖVE License](https://github.com/love2d/love/blob/main/license.txt)).
  * Proven Steamworks integration via [`luasteam`](https://github.com/uspgamedev/luasteam) (MIT license), used by commercial Steam hits such as *Balatro* ([luasteam Repo](https://github.com/uspgamedev/luasteam)).
* **2D Rendering & Batching:**
  * Built-in `love.graphics.newSpriteBatch` batches thousands of sprites into single GPU draw calls alongside GLSL shader support ([LÖVE SpriteBatch Wiki](https://love2d.org/wiki/SpriteBatch)).
* **Input Handling:**
  * Uses SDL2 internally for `love.keyboard`, `love.mouse` (including relative mode), and `love.joystick` with `SDL_GameControllerDB` mappings and `Joystick:setVibration` rumble ([LÖVE Joystick Wiki](https://love2d.org/wiki/love.joystick), [Joystick:setVibration](https://love2d.org/wiki/Joystick:setVibration)).
* **Audio Mixing:**
  * Built-in OpenAL Soft `love.audio` module supports `Source:clone()` for overlapping SFX, streaming music, pitch/volume/spatialization, and `love.audio.setEffect` for real-time reverb/filter effects ([LÖVE Audio Wiki](https://love2d.org/wiki/love.audio), [love.audio.setEffect](https://love2d.org/wiki/love.audio.setEffect)).
* **Solo Ergonomics & PC Packaging:**
  * Extremely fast solo iteration (hot-reload friendly, zero compile wait).
  * Packaging on Windows/Linux is done by fusing the `.love` zip archive with `love.exe` or shipping an AppImage/tarball ([LÖVE Game Distribution](https://love2d.org/wiki/Game_Distribution)). Trade-off is dynamic typing (Lua) for larger roguelite codebases.

---

### 5. SFML 3.0 (C++17)

* **Licensing & Commercial / Steamworks:**
  * Licensed under **zlib/png**, permitting commercial closed-source distribution ([SFML License](https://github.com/SFML/SFML/blob/master/license.md)).
  * Native C++17 linkage to the Steamworks SDK.
* **2D Rendering & Batching:**
  * **No automatic sprite batching.** Individual `sf::Sprite` draw calls issue separate OpenGL draws. High-count 2D projectiles/particles require manually managing `sf::VertexArray` or `sf::VertexBuffer` ([SFML Graphics](https://www.sfml-dev.org/tutorials/3.0/graphics/vertex-array/)).
* **Input Handling:**
  * `sf::Joystick` exposes raw axes and buttons (up to 8 controllers), **lacks a standardized gamepad mapping database**, and **has no native rumble/vibration API** ([SFML Joystick Tutorial](https://www.sfml-dev.org/tutorials/3.0/window/inputs/)). Supporting Xbox/PlayStation/Steam Deck controllers properly requires integrating SDL or platform APIs alongside SFML.
* **Audio Mixing:**
  * SFML 3.0 replaced OpenAL with `miniaudio` behind `sf::Sound` / `sf::SoundBuffer` and `sf::Music` ([SFML 3.0](https://www.sfml-dev.org/)).
* **Solo Ergonomics & PC Packaging:**
  * Clean C++17 API, but lack of automatic batching, standardized gamepad mapping, and rumble makes it a weaker fit than SDL3 or Raylib for a controller-friendly action shooter.

---

### 6. Rust Options (`macroquad`, `ggez`, `sdl2`/`sdl3`)

* **Licensing & Commercial / Steamworks:**
  * `macroquad` is dual-licensed **MIT OR Apache-2.0** ([macroquad](https://github.com/not-fl3/macroquad)); `ggez` is **MIT** ([ggez](https://github.com/ggez/ggez)); `sdl2` and `sdl3` crates are **MIT** ([rust-sdl2](https://github.com/Rust-SDL2/rust-sdl2), [sdl3 crate](https://crates.io/crates/sdl3)).
  * Steamworks integration uses the community [`steamworks`](https://crates.io/crates/steamworks) crate (MIT OR Apache-2.0) wrapping Valve's C++ SDK.
* **2D Rendering & Batching:**
  * `macroquad`: automatic 2D geometry batching built on `miniquad` ([macroquad README](https://github.com/not-fl3/macroquad)).
  * `ggez`: `wgpu`-backed rendering with meshes, canvases, and instanced drawing ([ggez README](https://github.com/ggez/ggez)).
  * `sdl2` / `sdl3`: wraps SDL's batched 2D renderer.
* **Input & Audio:**
  * `macroquad`: includes `quad-snd` audio, but **no built-in gamepad/rumble** in core—requires adding `gilrs` or `gamepads` ([macroquad / gamepads](https://github.com/not-fl3/macroquad)).
  * `ggez`: integrates `gilrs` for gamepads and `rodio` for audio ([ggez README](https://github.com/ggez/ggez)).
  * `sdl2` / `sdl3`: inherits SDL's full gamepad mapping DB and rumble.
* **Solo Ergonomics & PC Packaging:**
  * `cargo build --release` yields single native binaries on Windows/Linux. `macroquad` has minimal dependencies and fast compiles; `ggez` has heavier `wgpu` compile times; `sdl2`/`sdl3` require bundling or static-linking the C SDL library.

---

## Summary Trade-offs for a Solo PC Action-Roguelite Shooter

1. **Best Overall Technical Foundation (Native/Steam/Input): SDL3 (+ `SDL3_mixer` or `miniaudio`)** — Unmatched gamepad mapping, native rumble, `SDL_GetGamepadSteamHandle` for Steam Input, always-on 2D batching, and `SDL_GPU` headroom, at the cost of writing more C/C++ boilerplate.
2. **Fastest C/C++ Solo Prototyping: Raylib 5.5** — Minimal boilerplate and automatic `rlgl` batching, provided you verify or use the SDL desktop backend if reliable desktop gamepad rumble is required.
3. **Fastest Dynamic Solo Prototyping: LÖVE (Love2D)** — Built-in `SpriteBatch`, SDL2 gamepad/rumble, OpenAL Soft audio effects, and proven commercial Steam packaging via `luasteam`, if you are comfortable structuring a medium-sized roguelite in Lua.
4. **Best Managed/OOP Solo Ergonomics: MonoGame 3.8.2+ (.NET 8)** — Productive C# tooling, `SpriteBatch`, `GamePad` rumble, and `Steamworks.NET`, with MGCB pipeline and .NET runtime packaging as manageable overhead.
5. **Weakest Fit for This Genre: SFML 3.0** — Missing automatic sprite batching, standardized gamepad mapping, and rumble out of the box.
6. **Rust Viability:** Prefer **`sdl3`/`sdl2` bindings** (if SDL's Steam/gamepad reliability is top priority) or **`macroquad` + `gilrs`** (if minimal Cargo-only build friction is top priority).
