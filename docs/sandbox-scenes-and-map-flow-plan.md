# Sandbox Scenes & Map Flow Implementation Plan

## Implementation Progress

- [x] **Branch setup:** Reset/create `feature/scenes` from `main`
- [x] **Phase 0: Prerequisite fixes** (`IScene`, `BaseScene`, `PlayerWithFpsCamera`, `Core3D`, `Crosshair`, `VoxelRenderer`, `VoxelMap`) — also fixed `Crosshair.Dispose()` disposing the borrowed shared `Core.SpriteBatch`
- [x] **Phase 1: Stack-based scene system** (`SceneManager`, `Core` integration)
- [x] **Phase 2: Sandbox context, storage & ImGui bridge** (`MapStorage`, `VoxelMapSerializer`, `SandboxContext`, `SandboxScene`, `Game1`, `MapListModal`)
- [x] **Phase 3: Sandbox scenes** (`MainMenuScene`, `LoadingScene` + `ImGuiWidgets.Spinner`, `EditorScene`, `PauseMenuScene`)
- [x] **Phase 4: Docs, verification & local commit** (`ARCHITECTURE.md`, solution build check passed with 0 errors, committed on `feature/scenes` without push)

## 1. Overview & Target User Flow

Sandbox currently auto-loads `./src/Games/Sandbox/maps/map.json` on launch and overwrites it on `Enter`. This plan replaces that with a reusable, stack-based scene architecture in `KekLib2D.Core` and a complete map lifecycle in Sandbox:

1. **Launch** → `MainMenuScene`
   - **New Map**: define map name and size (width × height in blocks), then open `EditorScene`.
   - **Load Map**: browse and select an existing `*.json` map from the `maps/` folder, then open `EditorScene`.
   - **Exit**: quit the application.
2. **Edit** → `EditorScene`
   - Minecraft-style flying and voxel placement/removal.
   - `Tab` toggles the ImGui `VoxelSelector`.
   - Quick-save (`Enter` or `Ctrl+S`) saves to `<mapsFolder>/<mapName>.json`.
   - `Esc` opens `PauseMenuScene` overlaid on top of the frozen 3D world.
3. **Pause** → `PauseMenuScene` (`DrawBelow = true`, `UpdateBelow = false`)
   - **Resume** (`Esc` or button): pops back to `EditorScene`.
   - **Save Map**: saves current map and clears unsaved status.
   - **Load Map**: opens map picker; guards against unsaved changes before replacing the scene.
   - **Main Menu**: guards against unsaved changes, then returns to `MainMenuScene`.
   - **Exit App**: guards against unsaved changes, then exits the application.
4. **Unsaved Changes Guard**
   - Triggered before **Load Map**, **Main Menu**, or **Exit App** when `HasUnsavedChanges` is `true`.
   - Offers **Save & Continue**, **Discard & Continue**, and **Cancel**.

```text
                       ┌──────────────────┐
         Launch ──────►│  MainMenuScene   │◄────────────────────┐
                       │ (New / Load /    │                     │
                       │  Exit)           │                     │
                       └────────┬─────────┘                     │
                                │ Replace                       │ Replace
                                ▼                               │ (if unsaved:
                       ┌──────────────────┐                     │  warn first)
                 ┌────►│   EditorScene    │                     │
                 │     │ (3D edit + Tab   │                     │
             Pop │     │  + quick-save)   │                     │
          (Resume)     └────────┬─────────┘                     │
                 │              │ Push (Esc)                    │
                 │              ▼                               │
                 │     ┌──────────────────┐                     │
                 └─────┤  PauseMenuScene  ├─────────────────────┘
                       │ (DrawBelow=true) │
                       │ (Save / Load /   ├───► Unsaved Changes Modal
                       │  Main Menu /     │     (Save & Continue /
                       │  Exit App)       │      Discard & Continue /
                       └────────┬─────────┘      Cancel)
                                │ Exit App (if unsaved: warn first)
                                ▼
                           Core.Exit()
```

## 2. Agreed Design Decisions

- **Scene Manager:** Stack-based (`Push` / `Pop` / `Replace`) in `KekLib2D.Core` so overlay scenes (pause menus, modals) are reusable across `Sandbox`, `BoomShot`, and `SlimeKiller`.
- **Map Picker:** Built-in ImGui map list scanning a `maps/` directory for `*.json` files (zero native OS dialog dependencies; works cleanly on DesktopGL).
- **Esc Menu Actions & Warnings:** Offer both **Main Menu** and **Exit App**; trigger the unsaved-changes confirmation modal before **Load Map**, **Main Menu**, and **Exit App**.
- **Saving:** Auto-save to `<mapsFolder>/<mapName>.json` and keep a quick-save shortcut (`Enter` or `Ctrl+S`) in addition to the Esc menu **Save Map** button.

## 3. Target Module & File Architecture

```text
src/KekLib2D.Core/
├── Core.cs                             # [modify] Wire SceneManager into Initialize/Update/Draw/UnloadContent
└── Base/
    ├── IScene.cs                       # [modify] Add DrawBelow, UpdateBelow, OnEnter/OnExit/OnPause/OnResume
    ├── BaseScene.cs                    # [modify] Scene-owned ContentManager, safe Dispose(bool), remove finalizer
    └── SceneManager.cs                 # [add]    Stack-based manager with deferred Push/Pop/Replace

src/KekLib3D/
├── Core3D.cs                           # [modify] Dispose shared BasicEffect in UnloadContent()
└── Base/
    └── PlayerWithFpsCamera.cs          # [modify] Stop disposing borrowed BasicEffect; remove finalizer

src/KekLib3D.Voxels/
└── Rendering/
    ├── VoxelMap.cs                     # [modify] Keep IsDirty for meshing; add event Action Changed
    └── VoxelRenderer.cs                # [modify] Implement IDisposable for VertexBuffer/IndexBuffer

src/Games/Sandbox/
├── Game1.cs                            # [modify] Thin host: ExitOnEscape=false, SandboxContext, single ImGui frame wrapper
├── SandboxContext.cs                   # [add]    Shared long-lived services (Settings, VoxelDataManager, Atlas, MapStorage)
├── Serialization/
│   ├── VoxelMapSerializer.cs           # [keep]   JSON Read/Write between VoxelMap and MapData
│   └── MapStorage.cs                   # [add]    Maps directory resolution, *.json discovery, path sanitization
├── UI/
│   ├── UIController.cs                 # [keep]   Tab toggle for VoxelSelector
│   ├── VoxelSelector.cs                # [keep]   ImGui voxel radio-button selector
│   └── MapListModal.cs                 # [add]    Reusable ImGui map picker modal (shared by MainMenu & PauseMenu)
└── Scenes/
    ├── SandboxScene.cs                 # [add]    BaseScene subclass adding virtual DrawImGui(GameTime)
    ├── MainMenuScene.cs                # [modify] New Map modal, Load Map modal, Exit button
    ├── EditorScene.cs                  # [add]    Editor loop extracted from Game1 + HasUnsavedChanges + Esc/quick-save
    └── PauseMenuScene.cs               # [add]    Overlay pause menu + unified unsaved-changes confirmation modal
```

## 4. Phase 0: Prerequisite Fixes (Recommended Suggested Fixes)

Fix these existing traps before adding scene switching — otherwise transitioning scenes will crash or leak GPU resources.

### 0.1 `BaseScene` content ownership & safe disposal
- **File:** `src/KekLib2D.Core/Base/BaseScene.cs`
- **Problem:** `UnloadContent()` calls `Core.Content.Unload()` and `Dispose()` calls `Core.Content.Dispose()`, destroying the global shared `ContentManager` when leaving the first scene. Additionally, the `~BaseScene()` finalizer calls `Dispose()` on the GC thread, which can crash OpenGL/MonoGame calls.
- **Recommended fix:**
  - Give each `BaseScene` its own scene-scoped `ContentManager`:
    ```csharp
    protected ContentManager Content { get; } = new(Core.Content.ServiceProvider, Core.Content.RootDirectory);
    ```
  - Use scene `Content` for scene-local assets and keep `Core.Content` strictly for app-wide assets (such as Sandbox's `VoxelTextureAtlas`).
  - Implement standard `Dispose(bool disposing)` with an `IsDisposed` guard; unload/dispose only `this.Content` when `disposing == true`.
  - Remove the `~BaseScene() => Dispose();` finalizer and let `SceneManager` call `Dispose()` deterministically on the main thread when a scene leaves the stack.

### 0.2 `PlayerWithFpsCamera` disposing borrowed `BasicEffect`
- **Files:** `src/KekLib3D/Base/PlayerWithFpsCamera.cs`, `src/KekLib3D/Core3D.cs`
- **Problem:** `PlayerWithFpsCamera` receives the static `Core3D.BasicEffect` via its constructor (borrows it, does not create it), yet disposes `_effect` in both `Dispose()` and `~PlayerWithFpsCamera()`. Leaving `EditorScene` destroys `BasicEffect` for future maps.
- **Rule of thumb:** Only the object that creates (`new`s) an `IDisposable` owns its lifetime and should dispose it.
- **Recommended fix:**
  - Remove `_effect?.Dispose()` and the `~PlayerWithFpsCamera()` finalizer from `PlayerWithFpsCamera`.
  - Dispose `BasicEffect` once inside `Core3D.UnloadContent()` when the app shuts down.

### 0.3 `VoxelRenderer` GPU buffer disposal
- **File:** `src/KekLib3D.Voxels/Rendering/VoxelRenderer.cs`
- **Problem:** `VoxelRenderer` allocates `_vertexBuffer` and `_indexBuffer` on the GPU, but does not implement `IDisposable`. Creating/closing `EditorScene` repeatedly leaks GPU buffers.
- **Recommended fix:**
  - Implement `IDisposable` on `VoxelRenderer` to dispose `_vertexBuffer` and `_indexBuffer` (and null them out / reset `_primCount = 0`).
  - Call `_voxelRenderer?.Dispose()` in `EditorScene.Dispose()`.

### 0.4 Separate mesh-dirty from unsaved-changes tracking
- **File:** `src/KekLib3D.Voxels/Rendering/VoxelMap.cs`
- **Problem:** `VoxelMap.IsDirty` is cleared every frame right after `_voxelRenderer.Build(...)`, so it tracks *"does the GPU mesh need rebuilding?"*, **not** *"does the map have unsaved changes?"*.
- **Recommended fix:**
  - Keep `IsDirty` / `ClearDirty()` strictly for meshing.
  - Add `public event Action Changed;` to `VoxelMap`.
  - Invoke `Changed?.Invoke()` inside `Set(...)` and `Remove(...)` only when the voxel dictionary actually changes. Do **not** invoke it in `FromMapData(...)`.
  - `EditorScene` subscribes to `_voxelMap.Changed` to set `HasUnsavedChanges = true` (and unsubscribes in `Dispose()`).
  - *Why this approach:* `KekLib3D.Voxels` stays decoupled from editor save logic, and future editing tools (fill, paste, undo/redo) automatically trigger unsaved status when they mutate `VoxelMap`.

### 0.5 `Core.ExitOnEscape` & input update ordering
- **Files:** `src/KekLib2D.Core/Core.cs`, `src/Games/Sandbox/Game1.cs`
- **Problem:** `Core.ExitOnEscape` defaults to `true`, so pressing `Esc` exits Sandbox immediately before `EditorScene` can open `PauseMenuScene`. Also, Sandbox currently calls `base.Update(gameTime)` at the *end* of `Game1.Update`, which updates `Input` *after* reading keys.
- **Recommended fix:**
  - Keep `ExitOnEscape = true` as the default in `Core` so `SlimeKiller` and `BoomShot` keep working unchanged.
  - Set `ExitOnEscape = false;` in Sandbox's `Game1` constructor.
  - Keep `Input.Update(gameTime)` and `Audio.Update()` at the **top** of `Core.Update` *before* calling `SceneManager.Update(gameTime)` so every scene reads fresh input for the current frame.

> **Optional bonus fix (`src/Games/Sandbox/GameSettings.cs`):** Line 44 currently checks `trimmed.StartsWith(']') && trimmed.EndsWith(']')` instead of `'['`, so `[Settings]` in `settings.ini` is skipped and default values are always used. Fix this if you decide to add a maps directory setting to `settings.ini`.

## 5. Phase 1: Stack-Based Scene System in `KekLib2D.Core`

### 1.1 Extend `IScene` & `BaseScene`
- **Files:** `src/KekLib2D.Core/Base/IScene.cs`, `src/KekLib2D.Core/Base/BaseScene.cs`
- Add overlay behavior properties (default `false` in `BaseScene`):
  - `bool DrawBelow { get; }` — `true` for overlays like `PauseMenuScene` so the scene underneath stays visible.
  - `bool UpdateBelow { get; }` — `false` for modal/pause overlays so the scene underneath stays paused.
- Add stack lifecycle hooks (virtual no-ops in `BaseScene`):
  - `void OnEnter()` — called once when the scene enters the stack.
  - `void OnExit()` — called once right before removal/disposal.
  - `void OnPause()` — called when another scene is pushed on top of this scene.
  - `void OnResume()` — called when the scene on top is popped, exposing this scene again.

### 1.2 Create `SceneManager`
- **File:** `src/KekLib2D.Core/Base/SceneManager.cs`
- **Storage:** `List<IScene>` used as a stack (index `0` = bottom/root, `Count - 1` = top/active). A `List<IScene>` makes bottom-to-top rendering straightforward.
- **Deferred transition queue:**
  - `Push(IScene scene)`, `Pop()`, and `Replace(IScene scene)` (clears entire stack, pushes new root scene) enqueue transition requests instead of mutating the list immediately.
  - Flush the queue at the **start** of `Update(GameTime)`.
  - *Why:* prevents `InvalidOperationException` when a scene triggers a transition during its own `Update`, and prevents same-frame key bleed (e.g., pressing `Esc` in `EditorScene` pushing `PauseMenuScene` and that exact same `Esc` press immediately popping it).
- **Exact transition lifecycle order:**
  - **`Push(next)`**:
    1. If stack non-empty: `currentTop.OnPause()`
    2. Add `next` to top
    3. `next.Initialize()` (which calls `LoadContent()` in `BaseScene`)
    4. `next.OnEnter()`
  - **`Pop()`**:
    1. If stack empty: no-op
    2. Remove `top`
    3. `top.OnExit()`
    4. `top.Dispose()`
    5. If stack non-empty: `newTop.OnResume()`
  - **`Replace(next)`**:
    1. Pop every existing scene from top to bottom (calling `OnExit()` then `Dispose()` on each; no `OnResume()` calls needed on intermediate scenes being discarded)
    2. Add `next`
    3. `next.Initialize()`
    4. `next.OnEnter()`
- **`Update(GameTime gameTime)`**:
  1. Flush pending transitions.
  2. Walk from top (`Count - 1`) downward, calling `scene.Update(gameTime)`, stopping as soon as `!scene.UpdateBelow`.
  - *(Note: consider breaking early if a transition is queued during an `Update` step when `UpdateBelow == true`, so lower scenes don't run unnecessarily after a transition request.)*
- **`Draw(GameTime gameTime)`**:
  1. Walk downward from the top to find `startIndex`, the lowest index that must be drawn (keep decrementing while `stack[i].DrawBelow` is `true` and `i > 0`).
  2. Iterate from `startIndex` **up** to `Count - 1`, calling `scene.Draw(gameTime)`.
- **`GetVisibleScenes()`**:
  - Returns `IEnumerable<IScene>` (or `IReadOnlyList<IScene>`) in the same bottom-to-top visible range `[startIndex .. Count - 1]`.
  - Lets games like Sandbox run a separate ImGui overlay pass without coupling `KekLib2D.Core` to ImGui.
- **`Clear()` / `Dispose()`**:
  - Calls `OnExit()` and `Dispose()` on all remaining scenes from top to bottom during shutdown.

### 1.3 Wire `SceneManager` into `Core.cs`
- **File:** `src/KekLib2D.Core/Core.cs`
- Add `public static SceneManager SceneManager { get; private set; }` (matching the existing static property convention in `Core`).
- Instantiate `SceneManager = new SceneManager();` in `Core.Initialize()`.
- In `Core.Update(GameTime gameTime)`:
  1. `Input.Update(gameTime);`
  2. `Audio.Update();`
  3. Check `ExitOnEscape && Input.Keyboard.IsKeyPressed(Keys.Escape)` → `Exit()`.
  4. `SceneManager.Update(gameTime);`
  5. `base.Update(gameTime);`
- In `Core.Draw(GameTime gameTime)`:
  1. `SceneManager.Draw(gameTime);`
  2. `base.Draw(gameTime);`
- In `Core.UnloadContent()`:
  - Call `SceneManager?.Clear();` before disposing `Audio`.
- *Compatibility:* `SlimeKiller` and `BoomShot` don't push any scenes yet, so an empty `SceneManager` is a safe no-op.

## 6. Phase 2: Sandbox Shared Context, Map Storage & ImGui Bridge

### 2.1 `MapStorage`
- **File:** `src/Games/Sandbox/Serialization/MapStorage.cs`
- Replaces hardcoded `./src/Games/Sandbox/maps/map.json` paths across Sandbox.
- Resolves a consistent maps directory (e.g., `Path.Combine(AppContext.BaseDirectory, "maps")`, or configurable via `settings.ini`, or a repo-relative path during development) and calls `Directory.CreateDirectory(...)` if missing.
  - *Tip:* pick one canonical location and document it in `ARCHITECTURE.md` so maps saved while running `dotnet run` are easy to find and don't silently disappear after a clean build.
- Methods:
  - `string MapsDirectory { get; }`
  - `IReadOnlyList<string> ListMaps()` — returns map names (filenames without `.json`) sorted alphabetically.
  - `string GetMapPath(string mapName)` — strips/rejects invalid filename characters and returns `<MapsDirectory>/<safeName>.json`.
  - `bool MapExists(string mapName)` — used by the New Map modal to warn before overwriting an existing map.
- Actual JSON serialization/deserialization stays in `VoxelMapSerializer.cs`.

### 2.2 `SandboxContext`
- **File:** `src/Games/Sandbox/SandboxContext.cs`
- Holds long-lived services loaded **once** in `Game1.LoadContent()`:
  - `GameSettings Settings`
  - `VoxelDataManager VoxelDataManager`
  - `VoxelTextureAtlas TextureAtlas`
  - `MapStorage MapStorage`
- Prevents creating/loading maps from reloading textures or rebuilding the texture atlas.

### 2.3 `SandboxScene`
- **File:** `src/Games/Sandbox/Scenes/SandboxScene.cs`
- Abstract subclass of `BaseScene` tailored for Sandbox:
  - Exposes `protected Game1 Game { get; }` and `protected SandboxContext Context { get; }`.
  - Adds `public virtual void DrawImGui(GameTime gameTime) { }`.
- Keeps `KekLib2D.Core` completely unaware of ImGui while letting `Game1` run one `BeginLayout` / `EndLayout` pair per frame across stacked scenes.

### 2.4 Refactor `Game1.cs` into a Thin Host
- **File:** `src/Games/Sandbox/Game1.cs`
- Constructor: set `ExitOnEscape = false;`.
- `LoadContent()`: load `GameSettings`, `VoxelDataManager`, `VoxelTextureAtlas`, `MapStorage` into `SandboxContext`.
- `Initialize()`:
  - Call `base.Initialize()`.
  - Set up `ImGuiRenderer` and rebuild font atlas.
  - Call `SceneManager.Replace(new MainMenuScene(this, _context))` (or `Push`).
- `Draw(GameTime gameTime)`:
  1. Clear color + depth buffers.
  2. Call `base.Draw(gameTime)` (executes `SceneManager.Draw` for 3D/2D passes bottom-to-top).
  3. Run a single ImGui pass over all visible `SandboxScene`s in bottom-to-top order:
     ```csharp
     _imGuiRenderer.BeginLayout(gameTime);
     foreach (var scene in SceneManager.GetVisibleScenes())
     {
         if (scene is SandboxScene sandboxScene)
             sandboxScene.DrawImGui(gameTime);
     }
     _imGuiRenderer.EndLayout();
     ```
- Remove all editor fields (`_camera`, `_player`, `_grid`, `_voxelMap`, `_voxelRenderer`, `_voxelHighlight`, `_voxelController`, `_crosshair`, `_menuController`, `_voxelSelector`) from `Game1` — they move into `EditorScene`.

### 2.5 Reusable `MapListModal`
- **File:** `src/Games/Sandbox/UI/MapListModal.cs`
- Shared ImGui modal component used by both `MainMenuScene` and `PauseMenuScene`:
  - Refreshes the list from `MapStorage.ListMaps()` when opened.
  - Shows a selectable list of map names (with empty-state text if none exist).
  - Returns the selected map name via callback (`Action<string> onMapSelected`) when **Load** is clicked; handles **Cancel** cleanly.

## 7. Phase 3: Sandbox Scenes

### 3.1 `MainMenuScene`
- **File:** `src/Games/Sandbox/Scenes/MainMenuScene.cs`
- `OnEnter()`: set `Core.IsMouseVisible = true;`.
- `Draw(GameTime)`: no 3D world to render (screen is already cleared by `Game1`).
- `DrawImGui(GameTime)`: centered ImGui window (`AlwaysAutoResize | NoMove`) with:
  - **New Map** → opens `"New Map Settings"` modal:
    - Fields: `Name`, `Width`, `Height`.
    - Validation: non-empty sanitized name, `Width > 0`, `Height > 0`.
    - If `Context.MapStorage.MapExists(name)` is `true`, display an overwrite warning or require confirmation.
    - **Create** → `Core.SceneManager.Replace(EditorScene.CreateNew(Game, Context, name, width, height))`.
  - **Load Map** → opens `MapListModal`.
    - On map selected → loads `MapData` via `VoxelMapSerializer.LoadMap(path)` and calls `Core.SceneManager.Replace(EditorScene.FromLoaded(Game, Context, mapName, path, mapData))`.
    - Handle missing/corrupt JSON gracefully with an inline error message instead of crashing.
  - **Exit** → `Core.Exit()`.

### 3.2 `EditorScene`
- **File:** `src/Games/Sandbox/Scenes/EditorScene.cs`
- **Factory methods:**
  - `EditorScene.CreateNew(Game1 game, SandboxContext context, string mapName, int width, int height)` — starts with empty `VoxelMap`, `MapFilePath = context.MapStorage.GetMapPath(mapName)`, `HasUnsavedChanges = true`.
  - `EditorScene.FromLoaded(Game1 game, SandboxContext context, string mapName, string filePath, MapData mapData)` — populates `VoxelMap.FromMapData(mapData)`, preserves actual `mapData.MapSize`, `HasUnsavedChanges = false`.
- **Owned state & objects:**
  - Metadata: `MapName`, `MapFilePath`, `MapSize` (fixes the old hardcoded `new Vector2(100, 100)` save bug).
  - `public bool HasUnsavedChanges { get; private set; }`
  - `FpsCamera`, `PlayerWithFpsCamera`, `SandboxGrid`, `VoxelMap`, `VoxelRenderer`, `VoxelHighlight`, `VoxelController`, `Crosshair`, `UIController`, `VoxelSelector`.
- **Lifecycle:**
  - `Initialize()`: builds camera, player, grid, renderer, highlight, controller, crosshair, UI, and subscribes `_voxelMap.Changed += OnVoxelMapChanged;`.
  - `OnEnter()`: syncs cursor & controls to edit mode (`SyncInputMode()`).
  - `OnPause()`: releases mouse grab, disables player & voxel controls, shows cursor (`Core.IsMouseVisible = true`).
  - `OnResume()`: calls `SyncInputMode()` so cursor/controls reflect `_menuController.IsMenuShown` (and note: consider resetting/ignoring stale mouse delta on the first frame after resuming so the camera doesn't jump).
  - `Dispose(bool disposing)`: unsubscribes `_voxelMap.Changed -= OnVoxelMapChanged;` and disposes `_grid`, `_voxelHighlight`, `_crosshair`, and `_voxelRenderer`.
- **Saving:**
  - `public void Save()` calls `VoxelMapSerializer.SaveMap(MapFilePath, _voxelMap, Context.VoxelDataManager, new Vector2(MapSize.Width, MapSize.Height))` and sets `HasUnsavedChanges = false`.
- **Update:**
  - If `Esc` pressed:
    - *UX choice (pick whichever feels best):* either open `PauseMenuScene` directly, or if `_menuController.IsMenuShown` (`Tab` selector open), close the selector first and open pause on the next `Esc`.
    - Push `new PauseMenuScene(Game, Context, this)`.
  - Quick-save (`Keys.Enter` or `Ctrl+S`) calls `Save()`.
  - Update `_menuController`, `SyncInputMode()`, `_player`, `_voxelController`, and rebuild `_voxelRenderer` when `_voxelMap.IsDirty` (then `_voxelMap.ClearDirty()`).
- **Draw & DrawImGui:**
  - `Draw(GameTime)`: same 3D voxel pass, grid/highlight line pass, and `Crosshair` HUD pass currently in `Game1.Draw`.
  - `DrawImGui(GameTime)`: calls `_voxelSelector.Draw()` (and optionally a subtle HUD indicator showing `MapName` + `*` when `HasUnsavedChanges`).

### 3.3 `PauseMenuScene`
- **File:** `src/Games/Sandbox/Scenes/PauseMenuScene.cs`
- **Overlay flags:**
  - `public override bool DrawBelow => true;`
  - `public override bool UpdateBelow => false;`
- Holds reference to the underlying `EditorScene _editor`.
- **Update:**
  - Pressing `Keys.Escape` when neither `MapListModal` nor the unsaved-changes modal is open calls `Core.SceneManager.Pop()`.
- **Unified unsaved-changes guard pattern:**
  ```csharp
  private Action _pendingAction;
  private bool _openUnsavedModal;

  private void TryLeave(Action action)
  {
      if (!_editor.HasUnsavedChanges)
      {
          action();
          return;
      }

      _pendingAction = action;
      _openUnsavedModal = true;
  }
  ```
- **ImGui menu buttons:**
  - **Resume** → `Core.SceneManager.Pop()`.
  - **Save Map** → `_editor.Save()` (show brief `"Saved!"` feedback message).
  - **Load Map** → opens `MapListModal`; when user selects a map, calls `TryLeave(() => LoadAndReplace(mapName))`.
  - **Main Menu** → `TryLeave(() => Core.SceneManager.Replace(new MainMenuScene(Game, Context)))`.
  - **Exit App** → `TryLeave(() => Core.Exit())`.
- **Unsaved Changes modal** (centered ImGui popup modal):
  - **Save & Continue** → `_editor.Save(); var action = _pendingAction; _pendingAction = null; action?.Invoke();`
  - **Discard & Continue** → `var action = _pendingAction; _pendingAction = null; action?.Invoke();`
  - **Cancel** → `_pendingAction = null; ImGui.CloseCurrentPopup();`

## 8. Phase 4: Post-Implementation & Future Extensions

- **Update `src/Games/Sandbox/ARCHITECTURE.md`** once implemented to document `SceneManager`, the three scenes, `MapStorage`, `SandboxContext`, and the new controls (`Esc` pause menu, `Enter`/`Ctrl+S` quick-save).
- **Async `LoadingScene` (implemented):** Added `LoadingScene` and `ImGuiWidgets.Spinner` to display a centered ImGui spinner while reading/deserializing `map.json`, populating `VoxelMap`, and running `VoxelMesher.Build` on a background thread (`Task.Run`). On completion, `EditorScene.FromPreloaded(...)` uploads GPU buffers (`VoxelRenderer.Upload`) on the **main thread**; invalid/corrupt files show an inline error with a **Back to Main Menu** button.

## 9. Verification Checklist

- [ ] **Startup:** Launching Sandbox opens `MainMenuScene` with a visible mouse cursor and no auto-loaded map.
- [ ] **New Map creation:** Creating a map with custom name and non-100×100 size (e.g., `20 × 15`) opens `EditorScene` with a matching grid and `HasUnsavedChanges == true`.
- [ ] **New Map validation:** Empty name, non-positive width/height, or invalid filename characters are rejected; existing map name triggers warning.
- [ ] **Pause & Resume:** Pressing `Esc` in `EditorScene` opens `PauseMenuScene` over the visible, frozen 3D world with an unlocked cursor. Pressing `Esc` or **Resume** returns cleanly without jumping the camera or immediately re-opening pause.
- [ ] **Save & Reload roundtrip:** Placing/removing blocks, saving (via Pause menu or quick-save), and reloading via **Load Map** preserves all blocks and exact `MapSize`.
- [ ] **Unsaved guard (Exit App):** Editing a map and clicking **Exit App** shows the modal. Test all three buttons (**Cancel** stays in menu, **Discard & Continue** exits, **Save & Continue** saves then exits).
- [ ] **Unsaved guard (Main Menu):** Same 3-button check for **Main Menu**.
- [ ] **Unsaved guard (Load Map):** Same 3-button check when selecting another map from **Load Map**.
- [ ] **Clean exit after Save:** Saving and immediately clicking **Main Menu** or **Exit App** skips the warning modal.
- [ ] **Repeated scene transitions:** Switch Main Menu ↔ Editor (multiple maps, New + Load) several times and verify textures (`VoxelTextureAtlas`) and `Core3D.BasicEffect` remain valid with no `ObjectDisposedException`.
- [~] **Sibling games regression check:** Full solution build (`dotnet build KekLib2D.sln`) succeeded with 0 errors for `SlimeKiller`, `BoomShot`, and `Sandbox`. *(Runtime interactive checks above still need manual verification in the game window.)*
