# Separate Android Head Project and Shared Game Layer

We keep the PC desktop project (`Hunter.Game`, `net8.0`, `MonoGame.Framework.DesktopGL`, `Steamworks.NET`) and add a thin Android head project (`Hunter.Android`, `net8.0-android`, `MonoGame.Framework.Android`) that shares rendering, audio, and input-sampling code with `Hunter.Game`, while keeping `Hunter.Sim` pure .NET with no MonoGame or platform dependencies.

## Considered Options

- **Multi-target `Hunter.Game` (`net8.0;net8.0-android`)**: Rejected because DesktopGL and Android require different MonoGame NuGet packages, different entry points (`Main` vs `AndroidGameActivity`), and DesktopGL-only dependencies (`Steamworks.NET`, desktop message boxes) that clutter conditional compilation.
- **Move MonoGame rendering into `Hunter.Sim`**: Rejected because `Hunter.Sim` must remain a pure, fast, headless simulation library testable without graphics or platform SDKs.

## Consequences

- `Hunter.Sim` holds all testable touch-input routing (`InputRouter`), virtual control geometry/state, and touch overlay hit-testing/lockout logic.
- Both `Hunter.Game` and `Hunter.Android` compile the shared MonoGame shell and differ only in platform bootstrap, lifecycle, and build/packaging configuration.
