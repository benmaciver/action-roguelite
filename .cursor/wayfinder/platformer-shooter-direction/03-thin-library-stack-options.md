# 03: Thin-library stack options for commercial PC

**Type:** research
**Status:** resolved
**Blocked by:** None

## Question

Which thin rendering/input libraries (such as Raylib, SDL2/SDL3, MonoGame, Love2D, macroquad/ggez, SFML) best support a commercial PC 2D action roguelite built from scratch? Evaluate against primary sources: Steamworks/PC distribution, controller and mouse input, audio mixing, 2D rendering performance, licensing, and solo-developer ergonomics.

## Answer

All evaluated libraries use permissive licenses (`zlib`, `Ms-PL`, `MIT`, or `Apache-2.0`) that allow commercial PC and Steamworks distribution without royalties. For a 2D action-roguelite shooter:

- **SDL3 (+ `SDL3_mixer`)** gives the strongest input, rumble, `SDL_GetGamepadSteamHandle` Steam Input integration, always-on 2D batching, and `SDL_GPU` headroom, with more C/C++ setup work.
- **Raylib 5.5** gives fast C/C++ iteration and automatic `rlgl` batching, but desktop gamepad rumble requires the SDL desktop backend instead of the default GLFW backend.
- **LÖVE (Love2D)** gives built-in `SpriteBatch`, SDL2 gamepad/rumble, OpenAL Soft audio effects, and proven Steamworks shipping via `luasteam`, using dynamic Lua.
- **MonoGame 3.8.2+ (.NET 8)** gives productive C# tooling, `SpriteBatch`, `GamePad` rumble, and `Steamworks.NET`, with MGCB asset pipeline and .NET runtime packaging overhead.
- **Rust (`sdl2`/`sdl3` or `macroquad` + `gilrs`)** gives single-binary Cargo builds and `steamworks` crate support; `macroquad` needs external `gilrs` for gamepads.
- **SFML 3.0** is the weakest fit because it lacks automatic sprite batching, standardized gamepad mapping, and native rumble.

See the full comparison and primary-source citations in [03-thin-library-stack-options.md](./research/03-thin-library-stack-options.md).
