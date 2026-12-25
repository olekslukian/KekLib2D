# Sandbox Architecture Map

Sandbox is a MonoGame (DesktopGL) 3D voxel level editor with a stack-based scene flow, Minecraft-style flying, and block-building controls.

## Running

Run from the repository root:

```bash
dotnet run --project src/Games/Sandbox/Sandbox.csproj
```

> `MapStorage` resolves the maps directory automatically in this order:
> 1. `<cwd>/src/Games/Sandbox/maps` (if it exists — picks up the repo maps when running from the repo root)
> 2. `<cwd>/maps` (if it exists — running from `src/Games/Sandbox/`)
> 3. `<AppContext.BaseDirectory>/maps` (fallback for standalone/published builds, created if missing)

## Libraries & Dependencies

Defined in `src/Games/Sandbox/Sandbox.csproj`:

| Project | Path | Role in Sandbox |
| --- | --- | --- |
| `KekLib3D.Voxels` | `src/KekLib3D.Voxels/` | Voxel definitions (`VoxelDataManager`, `Voxel`), runtime texture atlas (`VoxelTextureAtlas`), sparse voxel storage with mesh-dirty flag and `Changed` event (`VoxelMap`), meshing & disposable GPU rendering (`VoxelMesher`, `VoxelRenderer`), ray-vs-voxel/ground picking (`VoxelPicker`, `PickResult`, `HitType`), JSON DTOs (`MapData`, `MapSize`, `VoxelData`, `Position3D`, `VoxelTexture`), and `Int3` math helpers (`Int3`, `Int3Extensions`). |
| `KekLib3D` | `src/KekLib3D/` | `Core3D` base game class (owns and disposes shared static `BasicEffect`), `FpsCamera`, `ControllablePlayer`, `PlayerWithFpsCamera`, `Raycaster`, and `Crosshair`. |
| `KekLib2D.Core` | `src/KekLib2D.Core/` | `Core` base class (inherited via `Core3D`; owns `InputManager`, `SpriteBatch`, `Content`, `Audio`, `SceneManager`, and `ExitOnEscape`), plus `IGameObject`, `IScene`, `BaseScene` (scene-scoped `ContentManager`), and stack-based `SceneManager`. |
| `MonoGame.ImGuiNet` | `src/KekLib.ImGuiNet/MonoGame.ImGuiNet/` | `ImGuiRenderer` and `ImGuiNET` used for the menus, modals, HUD indicator, and `VoxelSelector` UI. |
| `Sandbox.Content` | `src/Games/Sandbox.Content/` | Content pipeline builder (`Builder.cs`), hooked in via `src/Games/BuildContent.targets`. Copies `settings.ini` and `voxels.xml` and compiles `voxel_textures/*.png`. |
| `SimpleEcs` | `src/KekLib.Simple-ECS/` | Referenced in `Sandbox.csproj`, but **not currently used** by Sandbox code. |

## Project Structure

```text
src/Games/Sandbox/
├── Program.cs                        # Entry point: creates Sandbox.Game1 and calls Run()
├── Game1.cs                          # Thin host (inherits Core3D): ExitOnEscape=false, SandboxContext, single ImGui pass
├── SandboxContext.cs                 # Long-lived shared services (Settings, VoxelDataManager, TextureAtlas, MapStorage)
├── GameSettings.cs                   # Settings model & INI loader for settings.ini (FOV, speed, sensitivity, crosshair)
├── VoxelController.cs                # Raycasting, voxel picking, highlight updates, LMB place / RMB remove (0.12s delay)
├── Rendering/
│   ├── SandboxGrid.cs                # Wireframe ground grid (LineList) + BoundingBox used to gate raycasts
│   └── VoxelHighlight.cs             # YellowGreen wireframe outline on targeted block face or ground cell
├── UI/
│   ├── UIController.cs               # Toggles IsMenuShown on Tab
│   ├── VoxelSelector.cs              # ImGui window with radio buttons for voxel IDs from VoxelDataManager
│   ├── MapListModal.cs               # Reusable ImGui map picker modal (shared by MainMenuScene & PauseMenuScene)
│   └── ImGuiWidgets.cs               # Reusable ImGui helpers (DrawList spinner)
├── Serialization/
│   ├── VoxelMapSerializer.cs         # System.Text.Json LoadMap/SaveMap between VoxelMap and MapData
│   └── MapStorage.cs                 # Maps directory resolution, *.json discovery, filename validation
├── Scenes/
│   ├── SandboxScene.cs               # Abstract BaseScene subclass adding virtual DrawImGui(GameTime)
│   ├── MainMenuScene.cs              # Launch menu: New Map modal, Load Map modal, Exit
│   ├── MapLoadingScene.cs            # Background JSON load + CPU meshing with ImGui spinner & error fallback
│   ├── EditorScene.cs                # 3D voxel editor loop, HasUnsavedChanges tracking, HUD badge, Esc & quick-save
│   └── PauseMenuScene.cs             # Overlay pause menu (DrawBelow=true) + unified unsaved-changes confirmation modal
└── maps/
    └── *.json                        # Saved maps available via Load Map (e.g., map.json)

src/Games/Sandbox.Content/
├── Builder.cs                        # MonoGame content builder configuration
└── Assets/
    ├── settings.ini                  # Editor/camera/crosshair settings
    ├── voxels.xml                    # Voxel IDs and per-face/default texture mappings
    └── voxel_textures/*.png          # Source textures packed into the runtime atlas
```

## How It Works

### Startup (`Game1.LoadContent` & `Game1.Initialize`)

1. **`LoadContent`**:
   - Loads `settings.ini` via `GameSettings.FromFile("settings.ini", Content)`.
   - Loads voxel definitions from `voxels.xml` via `VoxelDataManager.LoadFromXml(Content, "voxels.xml")`.
   - Collects unique texture names via `GetAllUniqueTextureNames()` and builds a runtime `VoxelTextureAtlas` (32×32 tiles from `voxel_textures`).
   - Resolves `MapStorage` and bundles all long-lived services into `SandboxContext`.
2. **`Initialize`**:
   - Sets default depth stencil state and counter-clockwise backface culling.
   - Creates `ImGuiRenderer` and rebuilds its font atlas.
   - Replaces the root scene with `MainMenuScene` via `SceneManager.Replace(...)`.
3. **Render Hosting (`Game1.Draw`)**:
   - Clears color and depth buffers.
   - Calls `base.Draw(gameTime)` so `SceneManager` renders visible scenes bottom-to-top (3D/2D passes).
   - Runs a single `ImGuiRenderer.BeginLayout` / `EndLayout` pass iterating `SceneManager.GetVisibleScenes()` and calling `DrawImGui(gameTime)` on each `SandboxScene`.

### Scene Flow & Lifecycle

`SceneManager` (`src/KekLib2D.Core/Base/SceneManager.cs`) maintains a stack with deferred `Push`, `Pop`, and `Replace` transitions flushed at the start of `Core.Update`:

1. **`MainMenuScene`**:
   - **New Map**: opens `"New Map Settings"` modal with name/width/height validation and overwrite confirmation for existing maps, then replaces into `EditorScene.CreateNew(...)` (`HasUnsavedChanges = true`).
   - **Load Map**: opens `MapListModal` populated from `MapStorage.ListMaps()`, and replaces into `MapLoadingScene`.
   - **Exit**: calls `Core.Exit()`.
2. **`MapLoadingScene`**:
   - Displays a centered ImGui spinner (`ImGuiWidgets.Spinner`) and `"Loading '<mapName>'..."` while running CPU-only work on a background thread (`Task.Run`): JSON load (`VoxelMapSerializer.LoadMap`), size validation, `VoxelMap.FromMapData`, and `VoxelMesher.Build`.
   - Once complete on the main thread, replaces into `EditorScene.FromPreloaded(...)`, which uploads the prebuilt vertex/index buffers via `VoxelRenderer.Upload(...)`.
   - On invalid/corrupt files, displays the error inline with a **Back to Main Menu** button.
3. **`EditorScene`**:
   - Owns camera, player, grid, `VoxelMap`, `VoxelRenderer`, `VoxelHighlight`, `VoxelController`, `Crosshair`, `UIController`, and `VoxelSelector`.
   - Subscribes to `VoxelMap.Changed` (invoked only on actual `Set`/`Remove` mutations, not `FromMapData`) to track `HasUnsavedChanges` independently of `VoxelMap.IsDirty` (which only tracks GPU mesh rebuilds).
   - Prevents camera jumps and click bleed after entering/resuming edit mode or closing the `Tab` selector via a one-frame look suppression and waiting for mouse buttons to release.
   - Saves to `MapFilePath` using the map's actual `MapSize`.
   - Renders a subtle top-left ImGui HUD badge showing `MapName` (with `*` when unsaved), dimensions, and brief `"Saved!"` feedback.
   - Disposes owned GPU resources (`_grid`, `_voxelHighlight`, `_crosshair`, `_voxelRenderer`) and unsubscribes events in `Dispose(bool)`.
4. **`PauseMenuScene`** (`DrawBelow = true`, `UpdateBelow = false`):
   - Overlaid on top of the frozen, visible `EditorScene` with an unlocked cursor.
   - **Resume** (`Esc` or button): pops back to `EditorScene`.
   - **Save Map**: calls `_editor.Save()` and displays brief status feedback.
   - **Load Map**, **Main Menu**, **Exit**: guarded by a unified `"Unsaved Changes"` modal when `_editor.HasUnsavedChanges` is `true`, offering **Save & Continue**, **Discard & Continue**, and **Cancel**.

## Controls

| Input | Action | Handled In |
| --- | --- | --- |
| `W` / `A` / `S` / `D` | Move horizontally relative to camera | `KekLib3D/Base/ControllablePlayer.cs` |
| `Space` / `LeftShift` | Fly up / down | `KekLib3D/Base/ControllablePlayer.cs` |
| `Mouse` | Look around (when menu is closed) | `KekLib3D/Base/PlayerWithFpsCamera.cs` |
| `LMB` | Place selected voxel | `VoxelController.cs` |
| `RMB` | Remove targeted voxel | `VoxelController.cs` |
| `Tab` | Toggle Voxel Selector ImGui window | `UI/UIController.cs` |
| `Enter` / `Ctrl+S` | Quick-save current map to `<mapsDir>/<mapName>.json` | `Scenes/EditorScene.cs` |
| `Esc` | Open Pause Menu (in Editor) / close modal or Resume (in Pause Menu) | `Scenes/EditorScene.cs`, `Scenes/PauseMenuScene.cs` |

## Data Formats & Content

- **`src/Games/Sandbox/maps/*.json`** — serialized `MapData` containing:
  - `MapSize`: `{ Width, Height }` (controls grid dimensions on load and preserved on save).
  - `Voxels`: array of `{ Position: { X, Y, Z }, Id, Texture: { Default, Top, Bottom, Left, Right, Front, Back } }`.
- **`src/Games/Sandbox.Content/Assets/voxels.xml`** — defines each `<Voxel id="...">` with `<Texture side="..." name="..." />` entries (`default`, `top`, `bottom`, `left`, `right`, `front`, `back`).
- **`src/Games/Sandbox.Content/Assets/settings.ini`** — `[Settings]` keys for `FOV`, `SPEED`, `MOUSE_SENSITIVITY`, `CROSSHAIR_SIZE`, `CROSSHAIR_THICKNESS`, and `CROSSHAIR_COLOR`.

> Known quirks in current code:
> - `GameSettings.FromFile` checks `trimmed.StartsWith(']') && trimmed.EndsWith(']')` instead of `'['`, so `[Settings]` is skipped and defaults are used at runtime (left unchanged intentionally because `settings.ini` has `SPEED=150`, far above the default `8f`).
> - `VoxelTextureAtlas` exposes the texture via `AltasTexture` (spelled `Altas`).

## Where to Look (Agent Navigation Guide)

| Task / Area | Sandbox File | Underlying Library File(s) |
| --- | --- | --- |
| Thin host, shared context, ImGui pass | `Game1.cs`, `SandboxContext.cs` | `KekLib3D/Core3D.cs`, `KekLib2D.Core/Core.cs` |
| Scene stack & transitions | `Scenes/SandboxScene.cs` | `KekLib2D.Core/Base/SceneManager.cs`, `BaseScene.cs`, `IScene.cs` |
| Launch menu & New Map modal | `Scenes/MainMenuScene.cs` | `KekLib.ImGuiNet/MonoGame.ImGuiNet/` |
| Async map loading & spinner | `Scenes/MapLoadingScene.cs`, `UI/ImGuiWidgets.cs` | `KekLib3D.Voxels/Rendering/VoxelMesher.cs`, `VoxelRenderer.cs` |
| Editor loop, HUD, quick-save, unsaved state | `Scenes/EditorScene.cs` | `KekLib3D.Voxels/Rendering/VoxelMap.cs`, `VoxelRenderer.cs` |
| Pause overlay & unsaved-changes guard | `Scenes/PauseMenuScene.cs` | `UI/MapListModal.cs` |
| Maps directory & filename validation | `Serialization/MapStorage.cs` | — |
| JSON map load / save | `Serialization/VoxelMapSerializer.cs` | `KekLib3D.Voxels/Serialization/*.cs` |
| Block placement / removal / interaction delay | `VoxelController.cs` | `KekLib3D/Graphics/Raycaster.cs`, `KekLib3D.Voxels/VoxelPicker.cs` |
| Voxel definitions & texture atlas | `SandboxContext.cs`, `Sandbox.Content/Assets/voxels.xml` | `KekLib3D.Voxels/VoxelDataManager.cs`, `VoxelTextureAtlas.cs` |
| Camera & flying movement | `Scenes/EditorScene.cs` | `KekLib3D/Base/ControllablePlayer.cs`, `PlayerWithFpsCamera.cs`, `FpsCamera.cs` |
| Grid & raycast bounds | `Rendering/SandboxGrid.cs` | — |
| Block/ground selection outline | `Rendering/VoxelHighlight.cs` | `KekLib3D.Voxels/Utils/Int3.cs` |
| ImGui menu toggle & voxel picker UI | `UI/UIController.cs`, `UI/VoxelSelector.cs` | `KekLib.ImGuiNet/MonoGame.ImGuiNet/` |
| Crosshair HUD | `Scenes/EditorScene.cs` | `KekLib3D/Components/Crosshair.cs` |
| Runtime settings | `GameSettings.cs`, `Sandbox.Content/Assets/settings.ini` | — |
| Content pipeline assets | `Sandbox.Content/Builder.cs` | `src/Games/BuildContent.targets` |
