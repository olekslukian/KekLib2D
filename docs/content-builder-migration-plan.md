# Migration Plan: Legacy MGCB → MonoGame 3.8.6 Code-First Content Builder

This plan migrates the three main games in `KekLib2D` (`BoomShot`, `Sandbox`, and `SlimeKiller`) from MonoGame's legacy `.mgcb` + `MonoGame.Content.Builder.Task` + `.config/dotnet-tools.json` workflow to MonoGame **3.8.6.1**'s code-first **Content Builder** project model (`MonoGame.Framework.Content.Pipeline`).

It keeps `Monogame.ImGuiNetSamples` (inside the `src/KekLib.ImGuiNet` submodule) unbroken and introduces explicit `<MonoGamePlatform>` forwarding so future backend experiments (`DesktopVK`, `DesktopGL4`) can be switched per game without editing content definitions.

---

## Summary of Target State

| Area | Current | Target |
| :--- | :--- | :--- |
| Content Pipeline Package | `MonoGame.Content.Builder.Task` (`3.8.6.1`) in root `Directory.Packages.props` | `MonoGame.Framework.Content.Pipeline` (`3.8.6.1`) in root `Directory.Packages.props` |
| Content Definition | `src/Games/<Game>/Content/Content.mgcb` | Sibling `src/Games/<Game>.Content/` projects with `Builder.cs`, `BuildContent.targets`, and `Assets/` |
| Game Project Integration | `MonoGame.Content.Builder.Task` (+ `RestoreDotnetTools` in `Sandbox` & `SlimeKiller`) | `<MonoGamePlatform>DesktopGL</MonoGamePlatform>` + `<Import Project="..\<Game>.Content\BuildContent.targets" />` |
| Local CLI Tools | Root `.config/dotnet-tools.json` (5 `3.8.6.1` tools) | Root `.config/dotnet-tools.json` removed *only after* handling the `src/KekLib.ImGuiNet` submodule dependency |
| Submodule `src/KekLib.ImGuiNet` | `Monogame.ImGuiNetSamples` inherits root `.config/dotnet-tools.json` | Kept standalone-buildable and green in `KekLib2D.sln` (see Phase 5) |

---

## Agent Execution Guidelines & Guardrails

- **Branch isolation:** Work on a clean branch (e.g., `migrate/code-first-content-builder`) created from `upgrade/net10-mg386` (or `main` once merged).
- **Verify exact API & CLI flags first:** Before authoring `Builder.cs` or `BuildContent.targets`, verify MonoGame `3.8.6.1`'s exact `ContentBuilder` CLI arguments, `ContentBuilderParams` properties, and `ContentCollection` overloads (Phase 0).
- **One game at a time:** Complete and verify each game in order (`BoomShot` → `Sandbox` → `SlimeKiller`) before starting the next.
- **No premature deletion:** Do **not** delete a game's legacy `Content/Content.mgcb` (or `Content/` folder) until its new `<Game>.Content` project builds cleanly and produces the exact expected `.xnb` and copied files under `bin/Debug/net10.0/Content/`.
- **Preserve runtime paths & maps:** Never modify `src/Games/Sandbox/maps/map.json` and do **not** move existing game `.csproj` files — keeping them in place preserves all `<ProjectReference>` paths and `Sandbox`'s relative `./src/Games/Sandbox/maps/map.json` lookup in `Game1.cs`.
- **Why sibling `src/Games/<Game>.Content/` projects (not nested inside `Content/`):** SDK-style game `.csproj` files recursively glob `**/*.cs`. Nesting `Builder.cs` inside `src/Games/<Game>/Content/` would cause the game project itself to compile `Builder.cs` (and fail on pipeline-only namespaces) unless manually excluded with `<Compile Remove=... />`. Sibling folders avoid that coupling entirely.
- **Submodule discipline:** `src/KekLib.ImGuiNet` is a separate git repository. If Phase 5 adds `.config/dotnet-tools.json` inside the submodule, commit inside `src/KekLib.ImGuiNet` first before committing the updated pointer in `KekLib2D`.

---

## Implementation Status

- **Phase 0: Prerequisites, Branch & Template / API Verification**
  - [x] Clean working tree confirmed and branch `migrate/code-first-content-builder` created
  - [x] Verified MonoGame `3.8.6.1` `ContentBuilder` CLI flags, `Builder.cs` API, and `BuildContent.targets` template conventions *(verified: importers live in `Microsoft.Xna.Framework.Content.Pipeline`, `ConversionQuality` in `...Pipeline.Audio`, `*.Content.csproj` also needs `MonoGame.Framework.DesktopGL` for `Color`/`MonoGame.Framework` types, CLI uses `build -s -o -i -p -g Reach`)*
- **Phase 1: Central Package Management (`Directory.Packages.props`)**
  - [x] Added `MonoGame.Framework.Content.Pipeline` (`3.8.6.1`) to root `Directory.Packages.props`
- **Phase 2: Pilot Migration — `BoomShot`**
  - [x] Created `src/Games/BoomShot.Content/` (`BoomShot.Content.csproj`, `Builder.cs`, `BuildContent.targets`, `Assets/`)
  - [x] Updated `src/Games/BoomShot/BoomShot.csproj` and registered `BoomShot.Content.csproj` in `KekLib2D.sln`
  - [x] Verified `BoomShot` build output under `bin/Debug/net10.0/Content/` and removed legacy `src/Games/BoomShot/Content/`
- **Phase 3: Migrate `Sandbox`**
  - [x] Created `src/Games/Sandbox.Content/` (`Sandbox.Content.csproj`, `Builder.cs`, `BuildContent.targets`, `Assets/`)
  - [x] Updated `src/Games/Sandbox/Sandbox.csproj` and registered `Sandbox.Content.csproj` in `KekLib2D.sln`
  - [x] Verified `Sandbox` build output under `bin/Debug/net10.0/Content/` and removed legacy `src/Games/Sandbox/Content/`
- **Phase 4: Migrate `SlimeKiller`**
  - [x] Created `src/Games/SlimeKiller.Content/` (`SlimeKiller.Content.csproj`, `Builder.cs`, `BuildContent.targets`, `Assets/`; added direct `MonoGame.Tool.FFmpeg` & `MonoGame.Tool.FFprobe` refs `7.0.0.11` so their `build/*.targets` copy native binaries)
  - [x] Updated `src/Games/SlimeKiller/SlimeKiller.csproj` and registered `SlimeKiller.Content.csproj` in `KekLib2D.sln`
  - [x] Verified `SlimeKiller` build output under `bin/Debug/net10.0/Content/` and removed legacy `src/Games/SlimeKiller/Content/`
- **Phase 5: Legacy Cleanup & Submodule Safety**
  - [x] Removed `MonoGame.Content.Builder.Task` from root `Directory.Packages.props`
  - [x] Resolved `src/KekLib.ImGuiNet` `.config/dotnet-tools.json` dependency *(already present in submodule; root `.config/dotnet-tools.json` removed)*
  - [x] Checked `.gitignore` and removed obsolete `docs/upgrade-plan.md`
- **Phase 6: Full Solution Verification & Commit**
  - [x] Clean rebuild of `KekLib2D.sln` passes (all 12 projects, 0 errors)
  - [x] `dotnet publish src/Games/BoomShot/BoomShot.csproj -c Release` includes `Content/` assets
  - [ ] Manual runtime checks passed for `BoomShot`, `Sandbox`, and `SlimeKiller`
  - [ ] Committed changes (submodule first if modified, then root repo)

---

## Phase 0: Prerequisites, Branch & Template / API Verification

1. **Create a clean migration branch**
   - Verify `git status` is clean in `KekLib2D` and both submodules.
   - Create and switch to `migrate/code-first-content-builder` from `upgrade/net10-mg386` (or `main` if already merged).

2. **Verify exact MonoGame `3.8.6.1` Content Builder API & `BuildContent.targets` conventions**
   Use either option below before writing the builder files:
   - **Option A (Recommended — Official Template Check):**
     In a temporary scratch folder outside the repo, install the template and generate a reference project:
     ```powershell
     dotnet new install MonoGame.Templates.CSharp::3.8.6.1
     dotnet new mgcb -n RefContent -o <scratch-dir>/RefContent
     ```
     *(If `3.8.6.1` is not a template package version on NuGet, try `3.8.6`.)*
     Inspect the generated `Builder.cs`, `BuildContent.targets`, and `.csproj` to confirm MonoGame `3.8.6`'s verbatim CLI flags (`build`, `-s`, `-o`, `-i`, `-p`, etc.) and MSBuild hook names. Delete the scratch folder afterward.
   - **Option B (Package Inspection After Phase 1):**
     Once `MonoGame.Framework.Content.Pipeline` `3.8.6.1` is restored in Phase 1, create the minimal `BoomShot.Content.csproj` + `Builder.cs` skeleton and run:
     ```powershell
     dotnet run --project src/Games/BoomShot.Content -- --help
     ```
     Confirm exact CLI flag names and check the XML documentation in the NuGet cache (`~/.nuget/packages/monogame.framework.content.pipeline/3.8.6.1/`) for exact `ContentBuilderParams` and `ContentCollection.Include` / `IncludeCopy` / `Exclude` signatures.

---

## Phase 1: Update Central Package Management (`Directory.Packages.props`)

Add `MonoGame.Framework.Content.Pipeline` to the root [Directory.Packages.props](file:///D:/Gamedev/csharp-gamedev-fun/KekLib2D/Directory.Packages.props):

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="MonoGame.Framework.DesktopGL" Version="3.8.6.1" />
    <PackageVersion Include="MonoGame.Content.Builder.Task" Version="3.8.6.1" />
    <PackageVersion Include="MonoGame.Framework.Content.Pipeline" Version="3.8.6.1" />
  </ItemGroup>
</Project>
```

> **Note:** Keep `MonoGame.Content.Builder.Task` in `Directory.Packages.props` until Phase 5, since `Sandbox` and `SlimeKiller` still reference it during Phases 2–4. Also note that root [Directory.Build.props](file:///D:/Gamedev/csharp-gamedev-fun/KekLib2D/Directory.Build.props) already sets `<TargetFramework>net10.0</TargetFramework>`, so each new `*.Content.csproj` inherits `net10.0` automatically.

---

## Phase 2: Pilot Migration — `BoomShot` (`src/Games/BoomShot.Content/`)

`BoomShot` has the smallest content footprint (2 copied files + 6 PNG textures, zero audio/fonts), making it the ideal pilot to prove the pipeline end-to-end before migrating `Sandbox` and `SlimeKiller`.

### 2.1 Create `src/Games/BoomShot.Content/`

1. **Copy/move raw assets** from `src/Games/BoomShot/Content/` into `src/Games/BoomShot.Content/Assets/`:
   - `settings.ini`
   - `voxels.xml`
   - `voxel_textures/crate_01.png`
   - `voxel_textures/dirt.png`
   - `voxel_textures/error_texture.png`
   - `voxel_textures/grass_side.png`
   - `voxel_textures/grass_top.png`
   - `voxel_textures/stone.png`

   *(Copy during verification if you want to compare old vs. new outputs; delete legacy `src/Games/BoomShot/Content/` only after Step 2.4 passes.)*

2. **Create `src/Games/BoomShot.Content/BoomShot.Content.csproj`:**
   ```xml
   <Project Sdk="Microsoft.NET.Sdk">
     <PropertyGroup>
       <OutputType>Exe</OutputType>
       <ImplicitUsings>enable</ImplicitUsings>
     </PropertyGroup>
     <ItemGroup>
       <PackageReference Include="MonoGame.Framework.Content.Pipeline" />
     </ItemGroup>
   </Project>
   ```
   *(No `Version` attribute — managed by root `Directory.Packages.props`. No `TargetFramework` — inherited from root `Directory.Build.props`.)*

3. **Create `src/Games/BoomShot.Content/Builder.cs`:**
   Matches every rule from `src/Games/BoomShot/Content/Content.mgcb`:
   ```csharp
   using Microsoft.Xna.Framework;
   using Microsoft.Xna.Framework.Content.Pipeline;
   using Microsoft.Xna.Framework.Content.Pipeline.Importers;
   using Microsoft.Xna.Framework.Content.Pipeline.Processors;
   using MonoGame.Framework.Content.Pipeline.Builder;

   var contentCollectionArgs = new ContentBuilderParams()
   {
       Mode = ContentBuilderMode.Builder,
       WorkingDirectory = $"{AppContext.BaseDirectory}../../../",
       SourceDirectory = "Assets",
       Platform = TargetPlatform.DesktopGL
   };

   var builder = new Builder();
   if (args is not null && args.Length > 0)
   {
       builder.Run(args);
   }
   else
   {
       builder.Run(contentCollectionArgs);
   }

   return builder.FailedToBuild > 0 ? -1 : 0;

   public class Builder : ContentBuilder
   {
       public override IContentCollection GetContentCollection()
       {
           var contentCollection = new ContentCollection();

           // Copied raw files
           contentCollection.IncludeCopy<WildcardRule>("settings.ini");
           contentCollection.IncludeCopy<WildcardRule>("voxels.xml");

           // Voxel textures (exact parity with legacy Content.mgcb)
           contentCollection.Include<WildcardRule>(
               "voxel_textures/*.png",
               new TextureImporter(),
               new TextureProcessor
               {
                   ColorKeyColor = new Color(255, 0, 255, 255),
                   ColorKeyEnabled = true,
                   GenerateMipmaps = false,
                   PremultiplyAlpha = true,
                   ResizeToPowerOfTwo = false,
                   MakeSquare = false,
                   TextureFormat = TextureProcessorOutputFormat.Color
               });

           return contentCollection;
       }
   }
   ```
   > **Rule precedence:** In `ContentCollection`, rules are evaluated sequentially and the **last matching rule wins**. Put broad rules first and specific overrides/excludes last. Also verify the exact `WorkingDirectory` relative depth (`../../../` vs `../../`) when running `Builder.cs` directly without CLI args.

4. **Create `src/Games/BoomShot.Content/BuildContent.targets`:**
   Cross-check the exact target hooks and CLI flags against Phase 0's official template output. Key design points:
   - Default `<MonoGamePlatform Condition="'$(MonoGamePlatform)' == ''">DesktopGL</MonoGamePlatform>`.
   - Guard execution with `Condition="'$(WorkflowMode)' != 'true'"` so CI pipelines can skip content rebuilds when pre-built.
   - Hook content compilation before compile (`BeforeTargets="BeforeCompile"` or the official template hook) and invoke `BoomShot.Content.csproj` with:
     - Platform: `-p $(MonoGamePlatform)`
     - Source dir: `-s "$(MSBuildThisFileDirectory)Assets"`
     - Intermediate dir: `-i "$(ProjectDir)$(IntermediateOutputPath)Content"` (or `$(MSBuildThisFileDirectory)obj/$(MonoGamePlatform)/Content`)
     - Output dir: see **`dotnet publish` note** below.
   - **Important `dotnet publish` distinction:**
     - Writing directly into `$(ProjectDir)$(OutputPath)Content` works for `dotnet build` / `dotnet run`, **but `dotnet publish` will NOT automatically include files written outside MSBuild `<Content>` items**.
     - Preferred approach: build into a staging directory (e.g. `$(MSBuildThisFileDirectory)bin/$(MonoGamePlatform)/Content` or `$(ProjectDir)$(IntermediateOutputPath)ContentOutput`) and dynamically register `<Content Include="$(_ContentOutputDir)\**\*">` with `<Link>Content\%(RecursiveDir)%(Filename)%(Extension)</Link>` and `<CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>`.
   - Add an optional `CleanContent` target (`AfterTargets="Clean"`) to purge intermediate and staged content output on `dotnet clean`.
   - **Visual Studio note:** Visual Studio's fast up-to-date check skips building if no `.cs` file changed. If F5 does not pick up asset edits, add `<DisableFastUpToDateCheck>true</DisableFastUpToDateCheck>` inside the game `.csproj` (or rebuild explicitly).

   Illustrative skeleton (adjust CLI flags/paths to match Phase 0 verification):
   ```xml
   <Project>
     <PropertyGroup>
       <MonoGamePlatform Condition="'$(MonoGamePlatform)' == ''">DesktopGL</MonoGamePlatform>
       <_ContentProjectDir>$(MSBuildThisFileDirectory)</_ContentProjectDir>
       <_ContentProject>$(_ContentProjectDir)BoomShot.Content.csproj</_ContentProject>
       <_ContentOutputDir>$(_ContentProjectDir)bin\$(MonoGamePlatform)\Content</_ContentOutputDir>
       <_ContentIntermediateDir>$(_ContentProjectDir)obj\$(MonoGamePlatform)\Content</_ContentIntermediateDir>
     </PropertyGroup>

     <Target Name="BuildContent" BeforeTargets="AssignTargetPaths;BeforeCompile" Condition="'$(WorkflowMode)' != 'true'">
       <Exec Command="dotnet run --project &quot;$(_ContentProject)&quot; -c $(Configuration) --no-restore -- build -s &quot;$(_ContentProjectDir)Assets&quot; -o &quot;$(_ContentOutputDir)&quot; -i &quot;$(_ContentIntermediateDir)&quot; -p $(MonoGamePlatform)" />

       <ItemGroup>
         <Content Include="$(_ContentOutputDir)\**\*">
           <Link>Content\%(RecursiveDir)%(Filename)%(Extension)</Link>
           <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
           <Visible>false</Visible>
         </Content>
       </ItemGroup>
     </Target>

     <Target Name="CleanContent" AfterTargets="Clean">
       <RemoveDir Directories="$(_ContentOutputDir);$(_ContentIntermediateDir)" />
     </Target>
   </Project>
   ```
   *(If `BuildContent` runs with `--no-restore`, make sure `dotnet restore` has restored the content project — e.g., by having `BoomShot.Content.csproj` in `KekLib2D.sln`, or dropping `--no-restore` for single-project builds.)*

### 2.2 Update `src/Games/BoomShot/BoomShot.csproj`

- Add `<MonoGamePlatform>DesktopGL</MonoGamePlatform>` inside the `<PropertyGroup>`.
- Remove `<PackageReference Include="MonoGame.Content.Builder.Task" />`.
- Add `<Import Project="..\BoomShot.Content\BuildContent.targets" />`.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <RollForward>Major</RollForward>
    <PublishReadyToRun>false</PublishReadyToRun>
    <TieredCompilation>false</TieredCompilation>
    <MonoGamePlatform>DesktopGL</MonoGamePlatform>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="MonoGame.Framework.DesktopGL" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\KekLib2D.Core\KekLib2D.Core.csproj" />
    <ProjectReference Include="..\..\KekLib3D\KekLib3D.csproj" />
    <ProjectReference Include="..\..\KekLib3D.Voxels\KekLib3D.Voxels.csproj" />
  </ItemGroup>
  <Import Project="..\BoomShot.Content\BuildContent.targets" />
</Project>
```

### 2.3 Register in `KekLib2D.sln`

Place `BoomShot.Content.csproj` under the existing `src\Games` solution folder:
```powershell
dotnet sln KekLib2D.sln add src\Games\BoomShot.Content\BoomShot.Content.csproj --solution-folder src\Games
```

### 2.4 Verify `BoomShot` & Remove Legacy `Content/`

1. Remove stale `src/Games/BoomShot/bin/`, `src/Games/BoomShot/obj/`, and (once new output is confirmed) legacy `src/Games/BoomShot/Content/`.
2. Restore and build:
   ```powershell
   dotnet restore src/Games/BoomShot.Content/BoomShot.Content.csproj
   dotnet build src/Games/BoomShot/BoomShot.csproj
   ```
3. Confirm the exact output tree under `src/Games/BoomShot/bin/Debug/net10.0/Content/`:
   - `settings.ini`
   - `voxels.xml`
   - `voxel_textures/crate_01.xnb`
   - `voxel_textures/dirt.xnb`
   - `voxel_textures/error_texture.xnb`
   - `voxel_textures/grass_side.xnb`
   - `voxel_textures/grass_top.xnb`
   - `voxel_textures/stone.xnb`
4. Run `BoomShot` and verify `GameSettings.FromFile`, `VoxelDataManager.LoadFromXml`, and `VoxelTextureAtlas` load cleanly and render terrain + crosshair.

---

## Phase 3: Migrate `Sandbox` (`src/Games/Sandbox.Content/`)

Repeat the verified `BoomShot` pattern for `Sandbox`.

### 3.1 Create `src/Games/Sandbox.Content/`

1. **Move raw assets** from `src/Games/Sandbox/Content/` into `src/Games/Sandbox.Content/Assets/`:
   - `settings.ini`
   - `voxels.xml`
   - All 13 PNGs in `voxel_textures/`:
     - `crate_01.png`, `dirt.png`, `error_texture.png`, `grass_side.png`, `grass_top.png`, `grate.png`, `stone.png`
     - `test_texture_back.png`, `test_texture_bottom.png`, `test_texture_front.png`, `test_texture_left.png`, `test_texture_right.png`, `test_texture_top.png`
   - **Do NOT touch** `src/Games/Sandbox/maps/map.json`.
2. Create `Sandbox.Content.csproj`, `Builder.cs` (identical rules to `BoomShot.Content/Builder.cs`), and `BuildContent.targets` (pointing to `Sandbox.Content.csproj`).

### 3.2 Update `src/Games/Sandbox/Sandbox.csproj`

- Add `<MonoGamePlatform>DesktopGL</MonoGamePlatform>` to `<PropertyGroup>`.
- Remove `<PackageReference Include="MonoGame.Content.Builder.Task" />`.
- Remove the legacy `<Target Name="RestoreDotnetTools" BeforeTargets="Restore">...</Target>` block.
- Add `<Import Project="..\Sandbox.Content\BuildContent.targets" />`.

### 3.3 Register in `KekLib2D.sln`

```powershell
dotnet sln KekLib2D.sln add src\Games\Sandbox.Content\Sandbox.Content.csproj --solution-folder src\Games
```

### 3.4 Verify `Sandbox` & Remove Legacy `Content/`

1. Delete stale `src/Games/Sandbox/bin/`, `src/Games/Sandbox/obj/`, and legacy `src/Games/Sandbox/Content/` (after confirming output).
2. Restore and build:
   ```powershell
   dotnet restore src/Games/Sandbox.Content/Sandbox.Content.csproj
   dotnet build src/Games/Sandbox/Sandbox.csproj
   ```
3. Confirm `src/Games/Sandbox/bin/Debug/net10.0/Content/` contains:
   - `settings.ini`
   - `voxels.xml`
   - All 13 `voxel_textures/*.xnb` files.

---

## Phase 4: Migrate `SlimeKiller` (`src/Games/SlimeKiller.Content/`)

`SlimeKiller` exercises audio (`.wav`, `.ogg`), sprite fonts (`.spritefont` + companion `.ttf`), sprite sheets (`.png`), and copied XML definitions.

### 4.1 Create `src/Games/SlimeKiller.Content/`

1. **Move raw assets** from `src/Games/SlimeKiller/Content/` into `src/Games/SlimeKiller.Content/Assets/`:
   - `Audio/bounce.wav`, `Audio/collect.wav`, `Audio/theme.ogg`
   - `Fonts/04B_30.spritefont`, `Fonts/04B_30.ttf`
   - `Sprites/player.png`, `Sprites/slime.png`, `Sprites/test_tileset.png`
   - `Sprites/player-atlas-definitions.xml`, `Sprites/slime-atlas-definitions.xml`, `Sprites/tilemap-definition.xml`

2. Create `SlimeKiller.Content.csproj` and `BuildContent.targets` (pointing to `SlimeKiller.Content.csproj`).

3. **Create `src/Games/SlimeKiller.Content/Builder.cs`:**
   Matches every rule from `src/Games/SlimeKiller/Content/Content.mgcb`:
   ```csharp
   using Microsoft.Xna.Framework;
   using Microsoft.Xna.Framework.Content.Pipeline;
   using Microsoft.Xna.Framework.Content.Pipeline.Importers;
   using Microsoft.Xna.Framework.Content.Pipeline.Processors;
   using MonoGame.Framework.Content.Pipeline.Builder;

   var contentCollectionArgs = new ContentBuilderParams()
   {
       Mode = ContentBuilderMode.Builder,
       WorkingDirectory = $"{AppContext.BaseDirectory}../../../",
       SourceDirectory = "Assets",
       Platform = TargetPlatform.DesktopGL
   };

   var builder = new Builder();
   if (args is not null && args.Length > 0)
   {
       builder.Run(args);
   }
   else
   {
       builder.Run(contentCollectionArgs);
   }

   return builder.FailedToBuild > 0 ? -1 : 0;

   public class Builder : ContentBuilder
   {
       public override IContentCollection GetContentCollection()
       {
           var contentCollection = new ContentCollection();

           // Sound effects
           contentCollection.Include<WildcardRule>(
               "Audio/*.wav",
               new WavImporter(),
               new SoundEffectProcessor { Quality = ConversionQuality.Best });

           // Streaming music
           contentCollection.Include<WildcardRule>(
               "Audio/*.ogg",
               new OggImporter(),
               new SongProcessor { Quality = ConversionQuality.Best });

           // SpriteFont description (references 04B_30.ttf relative to itself)
           contentCollection.Include<WildcardRule>(
               "Fonts/*.spritefont",
               new FontDescriptionImporter(),
               new FontDescriptionProcessor
               {
                   PremultiplyAlpha = true,
                   TextureFormat = TextureProcessorOutputFormat.Compressed
               });

           // Ensure raw TTF source is never built or copied directly
           contentCollection.Exclude<WildcardRule>("Fonts/*.ttf");

           // Sprite textures (exact parity with legacy Content.mgcb)
           contentCollection.Include<WildcardRule>(
               "Sprites/*.png",
               new TextureImporter(),
               new TextureProcessor
               {
                   ColorKeyColor = new Color(255, 0, 255, 255),
                   ColorKeyEnabled = true,
                   GenerateMipmaps = false,
                   PremultiplyAlpha = true,
                   ResizeToPowerOfTwo = false,
                   MakeSquare = false,
                   TextureFormat = TextureProcessorOutputFormat.Color
               });

           // Raw XML atlas & tilemap definitions
           contentCollection.IncludeCopy<WildcardRule>("Sprites/*.xml");

           return contentCollection;
       }
   }
   ```

   > **Critical Pitfall — `Fonts/04B_30.ttf`:**
   > `04B_30.spritefont` declares `<FontName>04B_30.ttf</FontName>`, which is resolved relative to the `.spritefont` file. Keep `04B_30.ttf` inside `Assets/Fonts/` and make sure it is **never** matched by an `Include` rule (the explicit `Exclude<WildcardRule>("Fonts/*.ttf")` protects against accidental future wildcards).

### 4.2 Update `src/Games/SlimeKiller/SlimeKiller.csproj`

- Add `<MonoGamePlatform>DesktopGL</MonoGamePlatform>` to `<PropertyGroup>`.
- Remove `<PackageReference Include="MonoGame.Content.Builder.Task" />`.
- Remove `<ItemGroup><Folder Include="Content\Sprites\" /></ItemGroup>`.
- Remove the legacy `<Target Name="RestoreDotnetTools" BeforeTargets="Restore">...</Target>` block.
- Add `<Import Project="..\SlimeKiller.Content\BuildContent.targets" />`.

### 4.3 Register in `KekLib2D.sln`

```powershell
dotnet sln KekLib2D.sln add src\Games\SlimeKiller.Content\SlimeKiller.Content.csproj --solution-folder src\Games
```

### 4.4 Verify `SlimeKiller` & Remove Legacy `Content/`

1. Delete stale `src/Games/SlimeKiller/bin/`, `src/Games/SlimeKiller/obj/`, and legacy `src/Games/SlimeKiller/Content/` (after confirming output).
2. Restore and build:
   ```powershell
   dotnet restore src/Games/SlimeKiller.Content/SlimeKiller.Content.csproj
   dotnet build src/Games/SlimeKiller/SlimeKiller.csproj
   ```
3. Confirm `src/Games/SlimeKiller/bin/Debug/net10.0/Content/` contains:
   - `Audio/bounce.xnb`, `Audio/collect.xnb`, `Audio/theme.xnb` (plus `Audio/theme.ogg` companion stream emitted by `SongProcessor`)
   - `Fonts/04B_30.xnb`
   - `Sprites/player.xnb`, `Sprites/slime.xnb`, `Sprites/test_tileset.xnb`
   - `Sprites/player-atlas-definitions.xml`, `Sprites/slime-atlas-definitions.xml`, `Sprites/tilemap-definition.xml`
4. **Watchlist (optional cleanup):** `src/Games/SlimeKiller/Game1.cs` line 70 calls `Content.Load<SpriteFont>("fonts/04B_30")` (lowercase `f`) while the folder is `Fonts/` (capital `F`). This works on Windows, but would fail on case-sensitive file systems (Linux/macOS). Fix to `"Fonts/04B_30"` only if doing that cleanup intentionally.

---

## Phase 5: Legacy Cleanup & Submodule Safety (`KekLib.ImGuiNet`)

1. **Remove `MonoGame.Content.Builder.Task` from root [Directory.Packages.props](file:///D:/Gamedev/csharp-gamedev-fun/KekLib2D/Directory.Packages.props)**
   - Double-check that `src/KekLib.ImGuiNet` has its own `Directory.Packages.props` (added in Phase 3 of `docs/upgrade-plan.md`), so removing the package from root `Directory.Packages.props` will not affect `Monogame.ImGuiNetSamples`.

2. **Handle the `.config/dotnet-tools.json` submodule dependency before deleting root `.config/dotnet-tools.json`:**
   - `src/KekLib.ImGuiNet/Monogame.ImGuiNetSamples/Monogame.ImGuiNetSamples.csproj` is part of `KekLib2D.sln` and still uses legacy `MonoGame.Content.Builder.Task` + `RestoreDotnetTools` + `Content/Content.mgcb`.
   - Right now `src/KekLib.ImGuiNet` has **no** `.config/dotnet-tools.json` of its own, so its `RestoreDotnetTools` target inherits root `KekLib2D/.config/dotnet-tools.json`.
   - Choose one option:
     - **Option A (Recommended):** Copy `.config/dotnet-tools.json` to `src/KekLib.ImGuiNet/.config/dotnet-tools.json` (making the submodule self-contained for standalone builds as well), verify `dotnet build src/KekLib.ImGuiNet/Monogame.ImGuiNet.sln`, and **then** delete root `KekLib2D/.config/dotnet-tools.json`.
     - **Option B:** Leave root `KekLib2D/.config/dotnet-tools.json` in place until `Monogame.ImGuiNetSamples` is either migrated or removed from `KekLib2D.sln`.

3. **Check `.gitignore`:**
   - Root `.gitignore` already ignores `bin/` and `obj/`, which automatically covers `src/Games/*.Content/bin/` and `src/Games/*.Content/obj/`.
   - Legacy `*.mgcb.cache`, `Content/bin/`, and `Content/obj/` entries can stay until `Monogame.ImGuiNetSamples` is also migrated.

4. **Remove obsolete `docs/upgrade-plan.md`:**
   - The `.NET 10.0` + `MonoGame 3.8.6.1` upgrade is complete; remove `docs/upgrade-plan.md` now that this migration supersedes its remaining follow-up.

---

## Phase 6: Full Solution Verification & Commit Order

### 6.1 Clean, Build & Publish Spot-Check

Delete stale `bin/` and `obj/` folders across `src/`, then run from the repo root:

```powershell
dotnet restore KekLib2D.sln
dotnet build KekLib2D.sln --no-restore
dotnet publish src/Games/BoomShot/BoomShot.csproj -c Release
```

Expected results:
- `dotnet build KekLib2D.sln --no-restore` succeeds with **0 errors** across all **12 projects**:
  - 6 existing main projects (`KekLib2D.Core`, `KekLib3D`, `KekLib3D.Voxels`, `BoomShot`, `Sandbox`, `SlimeKiller`)
  - 3 new content builder projects (`BoomShot.Content`, `Sandbox.Content`, `SlimeKiller.Content`)
  - 3 submodule projects (`SimpleEcs`, `Monogame.ImGuiNet`, `Monogame.ImGuiNetSamples`)
- Published `BoomShot` output directory contains the `Content/` folder with `settings.ini`, `voxels.xml`, and all 6 `voxel_textures/*.xnb` files.

### 6.2 Manual Runtime Verification Checklist

- **`BoomShot`**: loads `settings.ini`, `voxels.xml`, and all 6 voxel textures; renders voxel terrain and crosshair cleanly.
- **`Sandbox`**: loads `settings.ini`, `voxels.xml`, all 13 voxel textures, `maps/map.json`, and ImGui UI cleanly.
- **`SlimeKiller`**: loads `Audio/theme` (`Song`), `Audio/bounce` & `Audio/collect` (`SoundEffect`), `Fonts/04B_30` (`SpriteFont`), and all 3 sprite atlases/tilemap XMLs + textures cleanly.

### 6.3 Git Commit Order

Same inside-out rule as `docs/upgrade-plan.md`:
1. If Option A was chosen in Phase 5, commit and push `src/KekLib.ImGuiNet/.config/dotnet-tools.json` inside `src/KekLib.ImGuiNet` first.
2. In root `KekLib2D`, commit `docs/content-builder-migration-plan.md`, `Directory.Packages.props`, `KekLib2D.sln`, the 3 new `src/Games/*.Content/` projects, the 3 updated game `.csproj` files, removed legacy `Content/` folders (and `.config/dotnet-tools.json` if removed), plus the submodule pointer if updated.

---

## Future Follow-Ups Unlocked by This Migration

- **Test `DesktopVK` (or `DesktopGL4`) on a single game (`BoomShot`):**
  Because all library projects keep `<PrivateAssets>All</PrivateAssets>` and `BoomShot.Content` reads `<MonoGamePlatform>`, you can test Vulkan on `BoomShot` alone by changing `<MonoGamePlatform>DesktopVK</MonoGamePlatform>` and switching `BoomShot.csproj` to `MonoGame.Framework.Native` + OS-specific `MonoGame.Runtime.*.Vulkan` packages — with zero `.mgcb` edits and without touching `Sandbox` or `SlimeKiller`.
- **Optional MSBuild deduplication:**
  Once all 3 games are stable, consider extracting common logic from the 3 `BuildContent.targets` files into a shared `src/Games/BuildContent.targets` parameterized by a `$(ContentProjectName)` or `$(ContentProjectPath)` property.
