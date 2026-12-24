# Upgrade Plan: .NET 10.0 & MonoGame 3.8.6.1

This plan upgrades the `KekLib2D` workspace (including its two git submodules) from **.NET 8.0 + MonoGame 3.8.2** to **.NET 10.0 (LTS) + MonoGame 3.8.6.1**, while introducing **Central Package Management (`Directory.Packages.props`)** and a shared **`Directory.Build.props`**.

---

## Summary of Target State

| Area | Current | Target |
| :--- | :--- | :--- |
| .NET Target Framework | `net8.0` (and `net5.0` in `SimpleEcs`) | `net10.0` (LTS, supported until Nov 2028) |
| MonoGame Framework | `3.8.2.1105` (`3.8.1.303` in `Monogame.ImGuiNet`) | `3.8.6.1` (includes DesktopGL scissor fix after `Clear`) |
| Package Version Management | Hardcoded in every `.csproj` | Centralized via `Directory.Packages.props` |
| Library MonoGame References | `<PrivateAssets>All</PrivateAssets>` (except `Monogame.ImGuiNet`) | `<PrivateAssets>All</PrivateAssets>` on **all** libraries |
| Content Pipeline | Legacy `.mgcb` + `.config/dotnet-tools.json` (`3.8.2.1105`) | Legacy `.mgcb` + `.config/dotnet-tools.json` (`3.8.6.1`) *(see Future Follow-Ups for new Content Builder)* |
| Submodules (`Simple-ECS`, `ImGuiNet`) | Standalone repos with own `.csproj` settings | Updated to `net10.0` / `3.8.6.1`, kept **standalone-buildable** |

---

## Implementation Status

- **Phase 0: Prerequisites & Safety Net**
  - [x] .NET 10 SDK installed (`10.0.405`)
  - [x] Created branch `upgrade/net10-mg386` in `KekLib2D`, `src/KekLib.Simple-ECS`, and `src/KekLib.ImGuiNet`
  - [ ] Confirm IDE MonoGame extension (if used) is updated to 3.8.6
- **Phase 1: Root `Directory.Build.props` & `Directory.Packages.props`**
  - [x] Created `Directory.Build.props` (`net10.0`)
  - [x] Created `Directory.Packages.props` (`MonoGame.Framework.DesktopGL` & `MonoGame.Content.Builder.Task` `3.8.6.1`)
- **Phase 2: Main Repo Projects**
  - [x] Updated library `.csproj` files (`KekLib2D.Core`, `KekLib3D`, `KekLib3D.Voxels`)
  - [x] Updated game `.csproj` files (`BoomShot`, `Sandbox`, `SlimeKiller`)
  - [x] Applied Phase 2.3 cleanups (removed stale `KekLib3D.Blocks` ref in `Sandbox.csproj`; aligned `BoomShot/Content/Content.mgcb` to `DesktopGL` and `$(Platform)`)
- **Phase 3: Git Submodules (Standalone-Buildable)**
  - [x] Updated `src/KekLib.Simple-ECS/SimpleEcs.csproj` to `net10.0`
  - [x] Created `src/KekLib.ImGuiNet/Directory.Packages.props` and `src/KekLib.ImGuiNet/.config/dotnet-tools.json` (`3.8.6.1`, for standalone builds); updated `Monogame.ImGuiNet.csproj` (added `<PrivateAssets>All</PrivateAssets>`, removed `MonoGame.Content.Builder.Task` & `RestoreDotnetTools`) and `Monogame.ImGuiNetSamples.csproj`
  - [x] Standalone builds verified (`SimpleEcs.csproj`: 0 warnings, 0 errors; `Monogame.ImGuiNet.sln`: 1 pre-existing `CS0168` warning, 0 errors; `suzanne.fbx` built with MGCB `3.8.6.1`)
- **Phase 4: `.NET` Content Tools (`.config/dotnet-tools.json`)**
  - [x] Updated all 5 tool versions in `.config/dotnet-tools.json` to `3.8.6.1`
  - [x] `dotnet tool restore` completed cleanly (all 5 tools at `3.8.6.1`)
- **Phase 5: Clean, Build & Verify**
  - [x] 5.1 Purged stale `bin/`, `obj/`, `Content/bin/`, and `Content/obj/` under `src/`
  - [x] 5.2 `dotnet restore KekLib2D.sln` and `dotnet build KekLib2D.sln --no-restore` passed (0 warnings, 0 errors; all 9 projects targeting `net10.0`, `.xnb` outputs rebuilt under `Content/bin/DesktopGL`)
  - [x] 5.3 Compile check: `src/KekLib3D/Components/Crosshair.cs` line 22 (`_pixelTexture.SetData([Color]);`) compiled cleanly without modification
  - [x] 5.3 Manual runtime check: `Sandbox` (ImGui window rendering, text input, panel clipping)
  - [x] 5.3 Manual runtime check: `SlimeKiller` (`04B_30.spritefont` spacing/alignment & audio playback)
  - [x] 5.3 Manual runtime check: `BoomShot` (voxel textures, meshing, crosshair, camera/input)
- **Phase 6: Git Commit Order (Submodules First)**
  - [x] Local commit in `src/KekLib.Simple-ECS` (`upgrade/net10-mg386`, `234737a`)
  - [x] Local commit in `src/KekLib.ImGuiNet` (`upgrade/net10-mg386`, `a36f688`)
  - [x] Local commit in `KekLib2D` (`upgrade/net10-mg386`)
  - [x] Pushed `upgrade/net10-mg386` inside-out (`KekLib.Simple-ECS` → `KekLib.ImGuiNet` → `KekLib2D`)

---

## Phase 0: Prerequisites & Safety Net

1. **Install the .NET 10 SDK**
   - MonoGame 3.8.6 officially supports and recommends **.NET 10**.
   - Check what's installed with:
     ```powershell
     dotnet --list-sdks
     ```
   - Install the latest `.NET 10.0.x` SDK from Microsoft if it is not listed (having only the .NET 10 *runtime* is not enough to build `net10.0`).
2. **Update IDE MonoGame Extension (if installed)**
   - If you use Visual Studio's MonoGame extension / templates, update it to 3.8.6 so GUI tooling aligns with the CLI tools.
3. **Create clean git branches**
   - Make sure your working trees are clean (or commit/stash WIP) before starting, and consider creating an upgrade branch (e.g., `upgrade/net10-mg386`) in `KekLib2D` and both submodules.

---

## Phase 1: Add Root `Directory.Build.props` & `Directory.Packages.props`

### 1.1 Create `Directory.Build.props` in the repo root
Centralizes shared MSBuild properties across the main repo projects (`KekLib2D.Core`, `KekLib3D`, `KekLib3D.Voxels`, `BoomShot`, `Sandbox`, `SlimeKiller`):

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
</Project>
```

> **How this interacts with submodules:** `Directory.Build.props` is evaluated *before* each project's `.csproj`. Because the submodules will keep an explicit `<TargetFramework>net10.0</TargetFramework>`, they override this harmlessly inside `KekLib2D` while still compiling cleanly when opened standalone.

### 1.2 Create `Directory.Packages.props` in the repo root
Enables NuGet Central Package Management (CPM) so future MonoGame bumps are a single-file edit:

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="MonoGame.Framework.DesktopGL" Version="3.8.6.1" />
    <PackageVersion Include="MonoGame.Content.Builder.Task" Version="3.8.6.1" />
  </ItemGroup>
</Project>
```

---

## Phase 2: Update Main Repo Projects

For all 6 projects below:
- Remove `<TargetFramework>net8.0</TargetFramework>` (now inherited from root `Directory.Build.props`).
- Remove `Version="3.8.2.1105"` from `<PackageReference>` items (now managed by root `Directory.Packages.props`).

### 2.1 Library Projects — Keep `<PrivateAssets>All</PrivateAssets>`
Keeping `<PrivateAssets>All</PrivateAssets>` keeps your reusable libraries backend-agnostic, so each game can independently pick its MonoGame backend (`DesktopGL`, `DesktopGL4`, `DesktopVK`, `WindowsDX`, etc.) without native DLL conflicts.

- `src/KekLib2D.Core/KekLib2D.Core.csproj`
- `src/KekLib3D/KekLib3D.csproj`
- `src/KekLib3D.Voxels/KekLib3D.Voxels.csproj`

Each library's MonoGame reference should look like:
```xml
<PackageReference Include="MonoGame.Framework.DesktopGL">
  <PrivateAssets>All</PrivateAssets>
</PackageReference>
```

### 2.2 Game Projects — Keep Explicit Backend + Content Builder Task
- `src/Games/BoomShot/BoomShot.csproj`
- `src/Games/Sandbox/Sandbox.csproj`
- `src/Games/SlimeKiller/SlimeKiller.csproj`

Each game's MonoGame references should look like:
```xml
<PackageReference Include="MonoGame.Framework.DesktopGL" />
<PackageReference Include="MonoGame.Content.Builder.Task" />
```

### 2.3 Optional Cleanups Spotted in Main Repo
While editing these files, consider fixing two minor pre-existing quirks:
- **`src/Games/Sandbox/Sandbox.csproj`**: Remove the stale duplicate `<ProjectReference Include="..\..\KekLib3D.Blocks\KekLib3D.Voxels.csproj" />` (the valid `KekLib3D.Voxels` reference is already on line 30).
- **`src/Games/BoomShot/Content/Content.mgcb`**: Align `/platform:Windows`, `/outputDir:bin`, and `/intermediateDir:obj` with `Sandbox` and `SlimeKiller` (`/platform:DesktopGL`, `/outputDir:bin/$(Platform)`, `/intermediateDir:obj/$(Platform)`).

---

## Phase 3: Update Git Submodules (Standalone-Buildable)

> **Why submodules need special care with CPM:**
> MSBuild searches upward from a `.csproj` and stops at the **first** `Directory.Packages.props` it finds. If a submodule has no `Directory.Packages.props` of its own, it inherits `KekLib2D/Directory.Packages.props`—causing NuGet error **`NU1008`** if it still specifies `Version="..."`, or breaking standalone builds if you remove `Version="..."`.
>
> Giving `src/KekLib.ImGuiNet` its **own** `Directory.Packages.props` solves both problems cleanly: it builds standalone *and* builds inside `KekLib2D` with zero conflicts.

### 3.1 Submodule: `src/KekLib.Simple-ECS`
1. In `src/KekLib.Simple-ECS/SimpleEcs.csproj`:
   - Change `<TargetFramework>net5.0</TargetFramework>` → `<TargetFramework>net10.0</TargetFramework>` (keep it explicit so the submodule builds standalone).
   - *(No NuGet packages exist in `SimpleEcs.csproj`, so it doesn't need its own `Directory.Packages.props`.)*
2. Verify standalone build from `src/KekLib.Simple-ECS`:
   ```powershell
   dotnet build
   ```

### 3.2 Submodule: `src/KekLib.ImGuiNet`
1. **Create `src/KekLib.ImGuiNet/Directory.Packages.props`** so the submodule manages its own package versions centrally and stops MSBuild from inheriting `KekLib2D/Directory.Packages.props`:
   ```xml
   <Project>
     <PropertyGroup>
       <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
     </PropertyGroup>
     <ItemGroup>
       <PackageVersion Include="ImGui.NET" Version="1.90.1.1" />
       <PackageVersion Include="MonoGame.Framework.DesktopGL" Version="3.8.6.1" />
       <PackageVersion Include="MonoGame.Content.Builder.Task" Version="3.8.6.1" />
     </ItemGroup>
   </Project>
   ```
   *(Keep `ImGui.NET` at `1.90.1.1` for now so you don't mix an ImGui API migration with the MonoGame/.NET upgrade.)*

2. **Update `src/KekLib.ImGuiNet/MonoGame.ImGuiNet/Monogame.ImGuiNet.csproj`**:
   - Change `<TargetFramework>net8.0</TargetFramework>` → `<TargetFramework>net10.0</TargetFramework>` (keep explicit for standalone builds).
   - Remove `Version="..."` from `ImGui.NET` and `MonoGame.Framework.DesktopGL`.
   - Add `<PrivateAssets>All</PrivateAssets>` to `MonoGame.Framework.DesktopGL` so this library matches your other libraries and doesn't leak `DesktopGL` into consuming games:
     ```xml
     <PackageReference Include="ImGui.NET" />
     <PackageReference Include="MonoGame.Framework.DesktopGL">
       <PrivateAssets>All</PrivateAssets>
     </PackageReference>
     ```
   - Remove `MonoGame.Content.Builder.Task` (and optionally the `RestoreDotnetTools` target) from `Monogame.ImGuiNet.csproj`—it is a class library with no `.mgcb` content.

3. **Update `src/KekLib.ImGuiNet/Monogame.ImGuiNetSamples/Monogame.ImGuiNetSamples.csproj`**:
   - Change `<TargetFramework>net8.0</TargetFramework>` → `<TargetFramework>net10.0</TargetFramework>`.
   - Remove `Version="..."` from `MonoGame.Framework.DesktopGL` and `MonoGame.Content.Builder.Task`.

4. **Verify standalone build** from `src/KekLib.ImGuiNet`:
   ```powershell
   dotnet build Monogame.ImGuiNet.sln
   ```
   *(Note: if building `Monogame.ImGuiNetSamples` completely outside `KekLib2D` fails on `dotnet tool restore`, you can also add a `.config/dotnet-tools.json` with `3.8.6.1` tools inside `src/KekLib.ImGuiNet`.)*

---

## Phase 4: Update `.NET` Content Tools (`.config/dotnet-tools.json`)

1. In `.config/dotnet-tools.json`, update all 5 tool versions from `3.8.2.1105` to `3.8.6.1`:
   - `dotnet-mgcb`
   - `dotnet-mgcb-editor`
   - `dotnet-mgcb-editor-linux`
   - `dotnet-mgcb-editor-windows`
   - `dotnet-mgcb-editor-mac`
2. Restore the updated local tools from the repo root:
   ```powershell
   dotnet tool restore
   ```

---

## Phase 5: Clean, Build & Verify

### 5.1 Purge stale build & content caches
Delete old `bin/`, `obj/`, `Content/bin/`, and `Content/obj/` directories across `src/` so all `.xnb` assets rebuild cleanly with the 3.8.6.1 content pipeline (FreeType/FreeImage and texture/font processors were updated between 3.8.2 and 3.8.6).

### 5.2 Restore & build the full solution
From the repo root:
```powershell
dotnet restore KekLib2D.sln
dotnet build KekLib2D.sln
```

### 5.3 Repo-Specific Watchlist (Compile & Runtime Checks)
- **`src/KekLib3D/Components/Crosshair.cs` (line 22)**:
  - `_pixelTexture.SetData([Color]);` uses a collection expression. MonoGame 3.8.6 added `Span`-based `Texture2D.SetData` overloads—if C# reports overload ambiguity or generic type inference errors on `[Color]`, change it to an explicit array (e.g. `new[] { Color }`) or specify the type argument (`SetData<Color>(...)`).
- **`Sandbox` (`ImGuiRenderer.cs`)**:
  - Run `Sandbox` and check ImGui window rendering, text input, and panel clipping (`ScissorRectangle` behavior changed in 3.8.6 and was patched in 3.8.6.1).
- **`SlimeKiller` (`Content/Fonts/04B_30.spritefont` & audio)**:
  - Run `SlimeKiller` and check text spacing/alignment (3.8.6 fixed `SpriteFont` spacing/whitespace when kerning is disabled) plus `.wav`/`.ogg` audio playback.
- **`BoomShot`**:
  - Run `BoomShot` and verify voxel textures, meshing, crosshair rendering, and camera/input behavior.

---

## Phase 6: Git Commit Order (Submodules First!)

Because `KekLib.Simple-ECS` and `KekLib.ImGuiNet` are git submodules, always commit and push from the inside out:

1. **Inside `src/KekLib.Simple-ECS`**: commit and push the `net10.0` upgrade.
2. **Inside `src/KekLib.ImGuiNet`**: commit and push `Directory.Packages.props` + `net10.0` / `3.8.6.1` updates.
3. **In `KekLib2D` (root repo)**: stage `docs/upgrade-plan.md`, `Directory.Build.props`, `Directory.Packages.props`, `.config/dotnet-tools.json`, the updated `.csproj` files, and the two updated submodule pointers, then commit and push.

---

## Future Follow-Ups (Not Part of This Upgrade)

- **Migrate from `.mgcb` to MonoGame 3.8.6's Code-First Content Builder Project**:
  - MonoGame 3.8.6 officially recommends replacing legacy `.mgcb` files + `MonoGame.Content.Builder.Task` + `.config/dotnet-tools.json` with a dedicated C# Content Builder project (`Builder.cs` + `BuildContent.targets`).
  - Doing that as a separate step *after* this upgrade keeps variables isolated—once everything builds and runs cleanly on `.NET 10` + `3.8.6.1`, you can migrate one game's content (e.g. `BoomShot`) first to learn the new workflow before converting `Sandbox` and `SlimeKiller`.
- **Experiment with new 3.8.6 native backends (`DesktopGL4`, `DesktopVK`, `WindowsDX12`)**:
  - Because `<PrivateAssets>All</PrivateAssets>` is preserved on all library projects, you can later test switching a single game (e.g. `BoomShot`) to `DesktopGL4` or `DesktopVK` without touching `KekLib2D.Core`, `KekLib3D`, or `KekLib3D.Voxels`.
- **Update `ImGui.NET`** (in `src/KekLib.ImGuiNet`):
  - Track separately from this upgrade so any Dear ImGui API changes are isolated.
