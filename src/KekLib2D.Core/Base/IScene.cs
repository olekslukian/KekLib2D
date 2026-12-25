using System;
using Microsoft.Xna.Framework;

namespace KekLib2D.Core.Base;

public interface IScene : IDisposable
{
    bool DrawBelow { get; }
    bool UpdateBelow { get; }

    void Initialize();
    void LoadContent();
    void UnloadContent();
    void OnEnter();
    void OnExit();
    void OnPause();
    void OnResume();
    void Update(GameTime gameTime);
    void Draw(GameTime gameTime);
}
