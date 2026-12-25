using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content.Pipeline;
using Microsoft.Xna.Framework.Content.Pipeline.Audio;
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

        contentCollection.Include<WildcardRule>(
            "Audio/*.wav",
            new WavImporter(),
            new SoundEffectProcessor { Quality = ConversionQuality.Best });

        contentCollection.Include<WildcardRule>(
            "Audio/*.ogg",
            new OggImporter(),
            new SongProcessor { Quality = ConversionQuality.Best });

        contentCollection.Include<WildcardRule>(
            "Fonts/*.spritefont",
            new FontDescriptionImporter(),
            new FontDescriptionProcessor
            {
                PremultiplyAlpha = true,
                TextureFormat = TextureProcessorOutputFormat.Compressed
            });

        contentCollection.Exclude<WildcardRule>("Fonts/*.ttf");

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

        contentCollection.IncludeCopy<WildcardRule>("Sprites/*.xml");

        return contentCollection;
    }
}
