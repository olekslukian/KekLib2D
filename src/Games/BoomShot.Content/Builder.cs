using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content.Pipeline;
using Microsoft.Xna.Framework.Content.Pipeline.Processors;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Framework.Content.Pipeline.Builder;

// MonoGame 3.8.6+ code-first Content Builder entry point for BoomShot.
//
// How this replaces legacy Content.mgcb:
// 1. This project compiles to a regular .NET console executable that references
//    MonoGame.Framework.Content.Pipeline directly (no dotnet-mgcb global/local tool needed).
// 2. When BoomShot builds, BuildContent.targets runs this executable with CLI arguments
//    (source/output/intermediate directories, graphics profile, and target platform from
//    $(MonoGamePlatform)), so `builder.Run(args)` handles MSBuild-driven builds.
// 3. When you run BoomShot.Content directly (e.g., `dotnet run --project src/Games/BoomShot.Content`)
//    with no CLI arguments, it falls back to `contentCollectionArgs` below.
var contentCollectionArgs = new ContentBuilderParams()
{
    // ContentBuilderMode.Builder runs the full content build pipeline.
    Mode = ContentBuilderMode.Builder,
    // AppContext.BaseDirectory points to bin/<Config>/<TFM>/, so "../../../" walks back
    // to the BoomShot.Content project directory where Assets/ lives.
    WorkingDirectory = $"{AppContext.BaseDirectory}../../../",
    // Folder (relative to WorkingDirectory) containing the raw source assets.
    SourceDirectory = "Assets",
    // Default platform when invoked standalone (MSBuild overrides this via -p).
    Platform = TargetPlatform.DesktopGL,
    // Matches legacy Content.mgcb (/profile:Reach). Switch to HiDef if you need larger textures/shaders.
    GraphicsProfile = GraphicsProfile.Reach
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

// Returning a non-zero exit code when any asset fails ensures MSBuild stops the game build
// instead of silently producing a broken Content/ folder.
return builder.FailedToBuild > 0 ? -1 : 0;

/// <summary>
/// Defines which raw files from Assets/ are copied or compiled into .xnb assets.
/// Override <see cref="GetContentCollection"/> to declare rules in C# instead of a .mgcb file.
/// </summary>
public class Builder : ContentBuilder
{
    public override IContentCollection GetContentCollection()
    {
        var contentCollection = new ContentCollection();

        // Rules in ContentCollection are evaluated sequentially, and the LAST matching rule wins.
        // Put broad wildcard rules first and more specific overrides or excludes after them.

        // IncludeCopy copies raw files straight to the output Content/ directory without
        // importing, processing, or wrapping them in an .xnb binary.
        contentCollection.IncludeCopy<WildcardRule>("settings.ini");
        contentCollection.IncludeCopy<WildcardRule>("voxels.xml");

        // Include runs each matched file through an Importer (reads source format) and a
        // Processor (transforms/optimizes for the target platform) before writing an .xnb file.
        // Settings below match the legacy BoomShot/Content/Content.mgcb configuration.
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
