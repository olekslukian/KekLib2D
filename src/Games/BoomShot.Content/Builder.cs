using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content.Pipeline;
using Microsoft.Xna.Framework.Content.Pipeline.Processors;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Framework.Content.Pipeline.Builder;

var contentCollectionArgs = new ContentBuilderParams()
{
    Mode = ContentBuilderMode.Builder,
    WorkingDirectory = $"{AppContext.BaseDirectory}../../../",
    SourceDirectory = "Assets",
    Platform = TargetPlatform.DesktopGL,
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

return builder.FailedToBuild > 0 ? -1 : 0;

public class Builder : ContentBuilder
{
    public override IContentCollection GetContentCollection()
    {
        var contentCollection = new ContentCollection();

        contentCollection.IncludeCopy<WildcardRule>("settings.ini");
        contentCollection.IncludeCopy<WildcardRule>("voxels.xml");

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
