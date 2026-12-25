# Sandbox Architecture Map

Sandbox is a MonoGame (DesktopGL) 3D voxel level editor with Minecraft-style flying and block-building controls.

## Running

Run from the repository root:

```bash
dotnet run --project src/Games/Sandbox/Sandbox.csproj
```

> Working directory matters: `Game1` loads and saves `./src/Games/Sandbox/maps/map.json` as a path relative to the current working directory.

## Libraries & Dependencies

Defined in `src/Games/Sandbox/Sandbox.csproj`:

| Project | Path | Role in Sandbox |
| --- | --- | --- |
| `KekLib3D.Voxels` | `src/KekLib3D.Voxels/` | Voxel definitions (`VoxelDataManager`, `Voxel`), runtime texture atlas (`VoxelTextureAtlas`), sparse voxel storage with dirty flag (`VoxelMap`), meshing & GPU rendering (`VoxelMesher`, `VoxelRenderer`), ray-vs-voxel/ground picking (`VoxelPicker`, `PickResult`, `HitType`), JSON DTOs (`MapData`, `MapSize`, `VoxelData`, `Position3D`, `VoxelTexture`), and `Int3` math helpers (`Int3`, `Int3Extensions`). |
| `KekLib3D` | `src/KekLib3D/` | `Core3D` base game class (exposes shared static `BasicEffect`), `FpsCamera`, `ControllablePlayer`, `PlayerWithFpsCamera`, `Raycaster`, and `Crosshair`. |
| `KekLib2D.Core` | `src/KekLib2D.Core/` | `Core` base class (inherited via `Core3D`; owns `InputManager`, `SpriteBatch`, `Content`, `Audio`, and `ExitOnEscape`), plus `IGameObject` and `BaseScene`. |
| `MonoGame.ImGuiNet` | `src/KekLib.ImGuiNet/MonoGame.ImGuiNet/` | `ImGuiRenderer` and `ImGuiNET` used for the `VoxelSelector` UI (and WIP `MainMenuScene`). |
| `Sandbox.Content` | `src/Games/Sandbox.Content/` | Content pipeline builder (`Builder.cs`), hooked in via `src/Games/BuildContent.targets`. Copies `settings.ini` and `voxels.xml` and compiles `voxel_textures/*.png`. |
| `SimpleEcs` | `src/KekLib.Simple-ECS/` | Referenced in `Sandbox.csproj`, but **not currently used** by Sandbox code. |

## Project Structure

```text
src/Games/Sandbox/
├── Program.cs                        # Entry point: creates Sandbox.Game1 and calls Run()
├── Game1.cs                          # Main game loop (inherits Core3D): startup, update, draw, mode switching, map load/save
├── GameSettings.cs                   # Settings model & INI loader for settings.ini (FOV, speed, sensitivity, crosshair)
├── VoxelController.cs                # Raycasting, voxel picking, highlight updates, LMB place / RMB remove (0.12s delay)
├── Rendering/
│   ├── SandboxGrid.cs                # Wireframe ground grid (LineList) + BoundingBox used to gate raycasts
│   └── VoxelHighlight.cs             # YellowGreen wireframe outline on targeted block face or ground cell
├── UI/
│   ├── UIController.cs               # Toggles IsMenuShown on Tab
│   └── VoxelSelector.cs              # ImGui window with radio buttons for voxel IDs from VoxelDataManager
├── Serialization/
│   └── VoxelMapSerializer.cs         # System.Text.Json LoadMap/SaveMap between VoxelMap and MapData
├── Scenes/
│   └── MainMenuScene.cs              # WIP / unused (extends BaseScene; not wired into Game1)
└── maps/
    └── map.json                      # Default map auto-loaded on startup and overwritten on Enter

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
   - Collects unique texture names via `GetAllUniqueTextureNames()` and builds a runtime `VoxelTextureAtlas` (32x32 tiles from `voxel_textures`).
2. **`Initialize`**:
   - Sets default depth stencil state and counter-clockwise backface culling.
   - Creates `UIController`, `ImGuiRenderer` (rebuilds font atlas), and `VoxelSelector`.
   - Creates `FpsCamera`, `ControllablePlayer`, and `PlayerWithFpsCamera` (starting position `(0, 10, 0)`, mouse ungrabbed and controls disabled initially until `Update` runs `CheckIfMenuOpen`).
   - Automatically loads `./src/Games/Sandbox/maps/map.json` via `VoxelMapSerializer.LoadMap`.
   - Creates `SandboxGrid` using `mapData.MapSize.Width` / `Height` (spacing `1f`, `Color.Gray`).
   - Creates `VoxelMap` and populates it via `VoxelMap.FromMapData(mapData)` (which marks `IsDirty = true`).
   - Creates `VoxelRenderer`, `VoxelHighlight`, `VoxelController`, and `Crosshair`.

### Update Loop (`Game1.Update`)

1. **`_menuController.Update()`** — toggles `IsMenuShown` on `Keys.Tab`.
2. **`CheckIfMenuOpen()`** — switches between two modes:
   - **Edit mode** (`IsMenuShown == false`): mouse hidden & grabbed, player controls enabled, `VoxelController.IsEnabled = true`.
   - **Menu mode** (`IsMenuShown == true`): mouse visible & ungrabbed, player controls disabled, `VoxelController.IsEnabled = false`.
3. **`_player.Update(gameTime)`** — applies camera-relative flying movement and mouse look.
4. **`_voxelController.Update(gameTime, selectedVoxelId)`**:
   - Casts a ray from screen center using `Raycaster.CastRay(_graphicsDevice, _camera)`.
   - Checks `ray.Intersects(_grid.Bounds)`; hides highlight and returns early if outside grid bounds.
   - Calls `VoxelPicker.Pick(ray, _voxelMap)` to hit either an existing voxel face (`HitType.Block`) or the `Y = 0` ground plane (`HitType.Ground`).
   - Updates `_voxelHighlight.ShowAt(placePosition, faceNormal)` or hides it.
   - Left mouse button places `selectedVoxelId` at `PlacePosition` if empty; right mouse button removes `HitVoxel`. Both share `InteractionDelay = 0.12f` seconds.
5. **Mesh rebuild** — if `_voxelMap.IsDirty`, calls `_voxelRenderer.Build(_voxelMap, _voxelDataManager, _voxelTextureAtlas)` (runs `VoxelMesher.Build` and uploads vertex/index buffers) and `_voxelMap.ClearDirty()`.
6. **Save map** — on `Keys.Enter`, writes `./src/Games/Sandbox/maps/map.json` via `VoxelMapSerializer.SaveMap`. (Currently passes a hardcoded `new Vector2(100, 100)` as `mapSize`.)
7. **`base.Update(gameTime)`** — updates `InputManager` and `AudioController`, and exits on `Keys.Escape` (`ExitOnEscape = true`).

### Render Pipeline (`Game1.Draw`)

1. Clear color (`Color.Black`) and depth buffers; set `DepthStencilState.Default` and `SamplerState.PointClamp`.
2. Apply camera view/projection matrices via `_player.Draw(gameTime)`.
3. **Textured 3D voxel pass**: enable textures, disable vertex colors, bind `_voxelTextureAtlas.AltasTexture` to `BasicEffect.Texture`, and draw `_voxelRenderer.Draw()`.
4. **Untextured 3D line pass**: disable lighting and textures, enable vertex colors, draw `_grid.Draw(BasicEffect)` and `_voxelHighlight.Draw()`.
5. **2D HUD pass**: draw `_crosshair.Draw()` (via `SpriteBatch`).
6. **ImGui overlay pass**: `_imGuiRenderer.BeginLayout(gameTime)` → `_voxelSelector.Draw()` → `_imGuiRenderer.EndLayout()`.

## Controls

| Input | Action | Handled In |
| --- | --- | --- |
| `W` / `A` / `S` / `D` | Move horizontally relative to camera | `KekLib3D/Base/ControllablePlayer.cs` |
| `Space` / `LeftShift` | Fly up / down | `KekLib3D/Base/ControllablePlayer.cs` |
| `Mouse` | Look around (when menu is closed) | `KekLib3D/Base/PlayerWithFpsCamera.cs` |
| `LMB` | Place selected voxel | `VoxelController.cs` |
| `RMB` | Remove targeted voxel | `VoxelController.cs` |
| `Tab` | Toggle Voxel Selector ImGui window | `UI/UIController.cs` |
| `Enter` | Save current map to `maps/map.json` | `Game1.cs` |
| `Esc` | Exit application | `KekLib2D.Core/Core.cs` (`ExitOnEscape`) |

## Data Formats & Content

- **`src/Games/Sandbox/maps/map.json`** — serialized `MapData` containing:
  - `MapSize`: `{ Width, Height }` (controls grid dimensions on load).
  - `Voxels`: array of `{ Position: { X, Y, Z }, Id, Texture: { Default, Top, Bottom, Left, Right, Front, Back } }`.
- **`src/Games/Sandbox.Content/Assets/voxels.xml`** — defines each `<Voxel id="...">` with `<Texture side="..." name="..." />` entries (`default`, `top`, `bottom`, `left`, `right`, `front`, `back`).
- **`src/Games/Sandbox.Content/Assets/settings.ini`** — `[Settings]` keys for `FOV`, `SPEED`, `MOUSE_SENSITIVITY`, `CROSSHAIR_SIZE`, `CROSSHAIR_THICKNESS`, and `CROSSHAIR_COLOR`.

> Known quirks in current code:
> - `GameSettings.FromFile` checks `trimmed.StartsWith(']') && trimmed.EndsWith(']')` instead of `'['`, so `[Settings]` is skipped and defaults are used at runtime.
> - `Game1.Update` saves with a hardcoded `mapSize` of `new Vector2(100, 100)` instead of the loaded `mapData.MapSize`.
> - `VoxelTextureAtlas` exposes the texture via `AltasTexture` (spelled `Altas`).

## Where to Look (Agent Navigation Guide)

| Task / Area | Sandbox File | Underlying Library File(s) |
| --- | --- | --- |
| Startup, loop, save trigger, render passes | `Game1.cs` | `KekLib3D/Core3D.cs`, `KekLib2D.Core/Core.cs` |
| Block placement / removal / interaction delay | `VoxelController.cs` | `KekLib3D/Graphics/Raycaster.cs`, `KekLib3D.Voxels/VoxelPicker.cs` |
| Voxel storage & dirty flag | `Game1.cs`, `VoxelController.cs` | `KekLib3D.Voxels/Rendering/VoxelMap.cs` |
| Voxel meshing & draw call | `Game1.cs` | `KekLib3D.Voxels/Rendering/VoxelMesher.cs`, `KekLib3D.Voxels/Rendering/VoxelRenderer.cs` |
| Voxel definitions & texture atlas | `Game1.cs`, `Sandbox.Content/Assets/voxels.xml` | `KekLib3D.Voxels/VoxelDataManager.cs`, `KekLib3D.Voxels/Voxel.cs`, `KekLib3D.Voxels/Rendering/VoxelTextureAtlas.cs` |
| Camera & flying movement | `Game1.cs` | `KekLib3D/Base/ControllablePlayer.cs`, `KekLib3D/Base/PlayerWithFpsCamera.cs`, `KekLib3D/Graphics/FpsCamera.cs` |
| Grid & raycast bounds | `Rendering/SandboxGrid.cs` | — |
| Block/ground selection outline | `Rendering/VoxelHighlight.cs` | `KekLib3D.Voxels/Utils/Int3.cs` |
| JSON map load / save | `Serialization/VoxelMapSerializer.cs` | `KekLib3D.Voxels/Serialization/*.cs` |
| ImGui menu toggle & voxel picker UI | `UI/UIController.cs`, `UI/VoxelSelector.cs` | `KekLib.ImGuiNet/MonoGame.ImGuiNet/` |
| Crosshair HUD | `Game1.cs` | `KekLib3D/Components/Crosshair.cs` |
| Runtime settings | `GameSettings.cs`, `Sandbox.Content/Assets/settings.ini` | — |
| Unwired main menu scene | `Scenes/MainMenuScene.cs` | `KekLib2D.Core/Base/BaseScene.cs` |
| Content pipeline assets | `Sandbox.Content/Builder.cs` | `src/Games/BuildContent.targets` |
