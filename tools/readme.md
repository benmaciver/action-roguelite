# Tools

The `tools/` directory contains the procedural sprite generator and its test suite.

## Projects

- `tools/Hunter.AssetGen/`: Generates the **Hunter** and **Weapon** sprite sheet and runs a live preview server.
- `tools/Hunter.AssetGen.Tests/`: Runs unit tests for `Hunter.AssetGen`.

## Prerequisites

Set the .NET 8 environment variables before running any command:

```bash
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$HOME/.dotnet:$PATH"
```

## Export sprites

Run the `export` command to generate `hunter-sheet.png` and `hunter-sheet.json`:

```bash
dotnet run --project tools/Hunter.AssetGen -- export
```

By default, `Hunter.AssetGen` reads `tools/Hunter.AssetGen/recipes.json`.
By default, `Hunter.AssetGen` writes outputs to `src/Hunter.Game/Assets`.

### Export options

- `--scale <worldUnitsPerPixel>`: Overrides `worldUnitsPerPixel` from the recipe file.
- `--out <dir>`: Sets the output directory for `hunter-sheet.png` and `hunter-sheet.json`.
- `--recipe <path>`: Sets the path to the recipe JSON file.

## Preview sprites

Run the `preview` command to start a local HTTP server that watches the recipe file:

```bash
dotnet run --project tools/Hunter.AssetGen -- preview
```

Open `http://127.0.0.1:5173/` in a browser to inspect the generated sprites.
Press `Ctrl+C` to stop the server.

### Preview options

- `--scale <worldUnitsPerPixel>`: Overrides `worldUnitsPerPixel` from the recipe file.
- `--recipe <path>`: Sets the path to the recipe JSON file.
- `--port <port>`: Sets the HTTP listener port. The default port is `5173`.

## Run tests

Run the `Hunter.AssetGen.Tests` suite with `dotnet test`:

```bash
dotnet test tools/Hunter.AssetGen.Tests
```
