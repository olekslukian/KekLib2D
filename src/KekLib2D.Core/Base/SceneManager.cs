using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace KekLib2D.Core.Base;

public sealed class SceneManager : IDisposable
{
    private enum TransitionType
    {
        Push,
        Pop,
        Replace
    }

    private readonly record struct PendingTransition(TransitionType Type, IScene Scene);

    private readonly List<IScene> _scenes = [];
    private readonly Queue<PendingTransition> _pendingTransitions = new();
    private readonly List<IScene> _visibleBuffer = [];

    public IScene ActiveScene => _scenes.Count > 0 ? _scenes[^1] : null;
    public int Count => _scenes.Count;

    public void Push(IScene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        _pendingTransitions.Enqueue(new PendingTransition(TransitionType.Push, scene));
    }

    public void Pop()
    {
        _pendingTransitions.Enqueue(new PendingTransition(TransitionType.Pop, null));
    }

    public void Replace(IScene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        _pendingTransitions.Enqueue(new PendingTransition(TransitionType.Replace, scene));
    }

    public void Update(GameTime gameTime)
    {
        FlushTransitions();

        for (int i = _scenes.Count - 1; i >= 0; i--)
        {
            var scene = _scenes[i];
            scene.Update(gameTime);

            if (!scene.UpdateBelow || _pendingTransitions.Count > 0)
            {
                break;
            }
        }
    }

    public void Draw(GameTime gameTime)
    {
        var visibleScenes = GetVisibleScenes();
        for (int i = 0; i < visibleScenes.Count; i++)
        {
            visibleScenes[i].Draw(gameTime);
        }
    }

    public IReadOnlyList<IScene> GetVisibleScenes()
    {
        _visibleBuffer.Clear();

        if (_scenes.Count == 0)
        {
            return _visibleBuffer;
        }

        int startIndex = _scenes.Count - 1;
        while (startIndex > 0 && _scenes[startIndex].DrawBelow)
        {
            startIndex--;
        }

        for (int i = startIndex; i < _scenes.Count; i++)
        {
            _visibleBuffer.Add(_scenes[i]);
        }

        return _visibleBuffer;
    }

    public void Clear()
    {
        while (_pendingTransitions.Count > 0)
        {
            var transition = _pendingTransitions.Dequeue();
            transition.Scene?.Dispose();
        }

        _visibleBuffer.Clear();

        for (int i = _scenes.Count - 1; i >= 0; i--)
        {
            var scene = _scenes[i];
            _scenes.RemoveAt(i);
            scene.OnExit();
            scene.Dispose();
        }
    }

    public void Dispose()
    {
        Clear();
    }

    private void FlushTransitions()
    {
        while (_pendingTransitions.Count > 0)
        {
            var transition = _pendingTransitions.Dequeue();
            switch (transition.Type)
            {
                case TransitionType.Push:
                    ExecutePush(transition.Scene);
                    break;
                case TransitionType.Pop:
                    ExecutePop();
                    break;
                case TransitionType.Replace:
                    ExecuteReplace(transition.Scene);
                    break;
            }
        }
    }

    private void ExecutePush(IScene next)
    {
        if (_scenes.Count > 0)
        {
            _scenes[^1].OnPause();
        }

        _scenes.Add(next);
        next.Initialize();
        next.OnEnter();
    }

    private void ExecutePop()
    {
        if (_scenes.Count == 0)
        {
            return;
        }

        var top = _scenes[^1];
        _scenes.RemoveAt(_scenes.Count - 1);
        top.OnExit();
        top.Dispose();

        if (_scenes.Count > 0)
        {
            _scenes[^1].OnResume();
        }
    }

    private void ExecuteReplace(IScene next)
    {
        for (int i = _scenes.Count - 1; i >= 0; i--)
        {
            var scene = _scenes[i];
            _scenes.RemoveAt(i);
            scene.OnExit();
            scene.Dispose();
        }

        _scenes.Add(next);
        next.Initialize();
        next.OnEnter();
    }
}
