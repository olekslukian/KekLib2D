using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace KekLib2D.Core.Base;

public abstract class BaseScene(Core core) : IScene
{
    protected Core Core { get; } = core ?? throw new ArgumentNullException(nameof(core));
    protected ContentManager Content { get; } = new ContentManager(core.Services, Core.Content.RootDirectory);
    protected bool IsDisposed { get; private set; }

    public virtual bool DrawBelow => false;
    public virtual bool UpdateBelow => false;

    public virtual void Initialize()
    {
        LoadContent();
    }

    public virtual void LoadContent()
    {
    }

    public virtual void UnloadContent()
    {
        Content.Unload();
    }

    public virtual void OnEnter()
    {
    }

    public virtual void OnExit()
    {
    }

    public virtual void OnPause()
    {
    }

    public virtual void OnResume()
    {
    }

    public abstract void Update(GameTime gameTime);
    public abstract void Draw(GameTime gameTime);

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (IsDisposed)
        {
            return;
        }

        if (disposing)
        {
            UnloadContent();
            Content.Dispose();
        }

        IsDisposed = true;
    }
}
