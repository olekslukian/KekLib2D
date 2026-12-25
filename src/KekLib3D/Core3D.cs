using KekLib2D.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace KekLib3D;

public class Core3D(string title, int width, int height, bool fullScreen) : Core(title, width, height, fullScreen)
{
    public static BasicEffect BasicEffect { get; private set; }

    protected override void Initialize()
    {
        base.Initialize();

        BasicEffect = new BasicEffect(GraphicsDevice)
        {
            VertexColorEnabled = true,
            TextureEnabled = false,
            LightingEnabled = false,
            Alpha = 1.0f
        };
    }

    protected override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        base.UnloadContent();
        BasicEffect?.Dispose();
        BasicEffect = null;
    }
}
