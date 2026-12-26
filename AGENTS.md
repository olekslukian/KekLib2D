# KekLib2D — Agent Guide

MonoGame (DesktopGL, `.NET 10`) game development workspace containing reusable 2D/3D/voxel libraries and sample/active games.

## Role & Workflow
- Act as a **full-capability coding agent**: investigate the codebase, plan when needed, implement changes directly, and verify with builds/tests.
- Ground changes in this repo's actual libraries and patterns — check `KekLib2D.Core`, `KekLib3D`, `KekLib3D.Voxels`, and existing games (especially `Sandbox`) before inventing parallel abstractions.
- Verify code changes with `dotnet build` on the affected project(s) or `KekLib2D.sln`, and note anything that requires interactive/visual verification in the game window.
- Do not modify git submodules (`src/KekLib.ImGuiNet`, `src/KekLib.Simple-ECS`) unless explicitly requested.

## Tech Stack & Build
- **Target framework:** `net10.0` (`Directory.Build.props`)
- **Packages:** Centrally managed in `Directory.Packages.props` (`MonoGame.Framework.DesktopGL` / `Content.Pipeline` `3.8.6.1`).
- **Content pipeline:** Each game has a companion `<Game>.Content` project hooked in via `src/Games/BuildContent.targets`. Building or running a game automatically executes its `Builder.cs` against `<Game>.Content/Assets/` and copies compiled assets into `Content/`.
- **Commands (from repo root):**
  - Build all: `dotnet build KekLib2D.sln`
  - Run BoomShot: `dotnet run --project src/Games/BoomShot/BoomShot.csproj`
  - Run Sandbox: `dotnet run --project src/Games/Sandbox/Sandbox.csproj`
  - Run SlimeKiller: `dotnet run --project src/Games/SlimeKiller/SlimeKiller.csproj`

## Architecture Overview

```text
KekLib2D.sln
├── src/
│   ├── KekLib2D.Core/          # Base MonoGame wrapper (Core, scenes, input, 2D graphics, audio)
│   ├── KekLib3D/               # 3D layer depending on KekLib2D.Core (Core3D, FPS camera/player, raycaster)
│   ├── KekLib3D.Voxels/        # Standalone MonoGame voxel engine (data, meshing, rendering, picking, DTOs)
│   ├── KekLib.ImGuiNet/        # [submodule] Dear ImGui integration for MonoGame
│   ├── KekLib.Simple-ECS/      # [submodule] Lightweight ECS library (currently unused by games)
│   └── Games/
│       ├── BuildContent.targets
│       ├── BoomShot/ (+ BoomShot.Content)
│       ├── Sandbox/ (+ Sandbox.Content)
│       └── SlimeKiller/ (+ SlimeKiller.Content)
```

### Dependency Graph
- `KekLib2D.Core` → `MonoGame.Framework.DesktopGL`
- `KekLib3D` → `KekLib2D.Core`, `MonoGame.Framework.DesktopGL`
- `KekLib3D.Voxels` → `MonoGame.Framework.DesktopGL` *(standalone; does not reference `KekLib3D` or `KekLib2D.Core`)*
- `SlimeKiller` → `KekLib2D.Core`
- `BoomShot` → `KekLib2D.Core`, `KekLib3D`, `KekLib3D.Voxels`
- `Sandbox` → `KekLib2D.Core`, `KekLib3D`, `KekLib3D.Voxels`, `MonoGame.ImGuiNet` *(also references `SimpleEcs`, currently unused)*

## Libraries

### `KekLib2D.Core` (`src/KekLib2D.Core/`)
Base game framework modeled on the MonoGame 2D starter tutorial:
- **`Core`** (`Core.cs`): `Microsoft.Xna.Framework.Game` base class exposing static services (`Instance`, `Graphics`, `GraphicsDevice`, `SpriteBatch`, `Content`, `Input`, `Audio`, `SceneManager`, `ExitOnEscape`).
- **`Base/`**: Stack-based `SceneManager` (deferred `Push`/`Pop`/`Replace`, `UpdateBelow`/`DrawBelow` overlay support), `IScene`, `BaseScene` (scene-scoped `ContentManager`), `IGameObject`, `IGameObject2D`, `IDrawable`, `ControllableGameObject`.
- **`Input/`**: `InputManager` wrapping `KeyboardInfo`, `MouseInfo`, `GamePadInfo`.
- **`Graphics/`**: `Sprite`, `AnimatedSprite`, `Animation`, `TextureAtlas`, `TextureRegion`, `Tilemap`, `Tileset`.
- **`Audio/`** & **`Collision/`**: `AudioController`, `Circle`.

### `KekLib3D` (`src/KekLib3D/`)
General 3D utilities on top of `KekLib2D.Core`:
- **`Core3D`** (`Core3D.cs`): Inherits `Core`, owns and disposes a shared static `BasicEffect`.
- **`Base/`**: `IGameObject3D`, `ControllablePlayer` (WASD + Space/LeftShift movement), `PlayerWithFpsCamera` (links player, camera, mouse-look, and `BasicEffect`).
- **`Graphics/`**: `FpsCamera` (perspective view/projection, yaw/pitch), `Raycaster` (ray construction).
- **`Components/`**: `Crosshair` (2D screen-center HUD crosshair).

### `KekLib3D.Voxels` (`src/KekLib3D.Voxels/`)
Standalone voxel engine:
- **Definitions & Atlas**: `Voxel`, `VoxelDataManager` (loads `voxels.xml`), `VoxelTextureAtlas` (packs `voxel_textures/*.png` into a runtime atlas).
- **Storage, Meshing & Rendering**: `VoxelMap` (sparse dictionary with `IsDirty` flag and `Changed` event), `VoxelMesher` (CPU face-culled mesh builder), `VoxelRenderer` (disposable GPU vertex/index buffer uploader & drawer).
- **Picking**: `VoxelPicker` (ray-vs-voxel and ground picking).
- **Serialization & Math**: `MapData`, `MapSize`, `VoxelData`, `Position3D`, `VoxelTexture`, `Int3`, `Int3Extensions`.

## Games

### BoomShot (`src/Games/BoomShot/`)
Voxel-terrain FPS rogue-lite (active development).
- Currently a single `Game1 : Core3D` loop with procedural terrain (`MapGenerator`), `PlayerWithFpsCamera`, `VoxelMap`/`VoxelRenderer`, `Crosshair`, and `GameSettings`.
- Shares the voxel pipeline (`voxels.xml`, `VoxelDataManager`, `VoxelTextureAtlas`, `VoxelMap`, `VoxelRenderer`) with `Sandbox`.

### Sandbox (`src/Games/Sandbox/`)
3D voxel map editor with Dear ImGui UI, stack-based scene flow (`MainMenuScene`, `MapLoadingScene`, `EditorScene`, `PauseMenuScene`), async map loading/meshing, and JSON map storage (`src/Games/Sandbox/maps/*.json`).
- Full architecture reference: [src/Games/Sandbox/ARCHITECTURE.md](src/Games/Sandbox/ARCHITECTURE.md)

### SlimeKiller (`src/Games/SlimeKiller/`)
2D starter game built on `KekLib2D.Core` (tilemap, animated player/slime entities, audio, score HUD).

## Known Quirks & Notes
- `VoxelTextureAtlas` exposes its atlas texture via the property `AltasTexture` (note the `Altas` spelling).
- `Core.ExitOnEscape` defaults to `true`; games that handle `Escape` themselves (such as `Sandbox` for its pause menu) set `ExitOnEscape = false`.
- Check `src/Games/<Game>.Content/Builder.cs` when adding new asset types or raw files (such as `.ini`, `.xml`, `.png`) to ensure they are copied or compiled into `Content/`.
