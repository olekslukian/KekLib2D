using KekLib2D.Core.Base;
using Microsoft.Xna.Framework;

namespace Sandbox.Scenes;

public abstract class SandboxScene(Game1 game, SandboxContext context) : BaseScene(game)
{
    protected Game1 Game { get; } = game;
    protected SandboxContext Context { get; } = context;

    public virtual void DrawImGui(GameTime gameTime)
    {
    }
}
