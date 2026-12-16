using Cocos2D;
using Microsoft.Xna.Framework;
using Xunit;

namespace Cocos2DMono.UnitTests;

// Each test runs a scene with one layer through the shared director, and takes it off again in
// Dispose. The director's Update makes the pushed scene the running one. The constructor calls it
// while the director is paused, so that it doesn't also tick the shared scheduler.
public class CCDirectorResumeTests : IDisposable
{
    private readonly CCDirector _director = CCDirector.SharedDirector;
    private readonly CCScene _scene = new CCScene();
    private readonly CountingLayer _layer = new CountingLayer();

    public CCDirectorResumeTests()
    {
        _layer.KeypadEnabled = true;
        _scene.AddChild(_layer);
        _director.RunWithScene(_scene);
        _director.Pause();
        _director.Update(new GameTime());
        _director.Resume();
    }

    public void Dispose()
    {
        _director.Resume();
        _scene.OnExitTransitionDidStart();
        _scene.OnExit();
        _scene.Cleanup();
        _director.ResetSceneStack();
    }

    [Fact]
    public void ResumeFromBackground_DoesNotEnterTheRunningSceneAgain()
    {
        PauseThenResumeFromBackground();
        PauseThenResumeFromBackground();

        Assert.Equal(1, _layer.Entered);
        Assert.Equal(0, _layer.Exited);
    }

    [Fact]
    public void ResumeFromBackground_KeepsOneKeypadHandlerPerNode()
    {
        PauseThenResumeFromBackground();
        PauseThenResumeFromBackground();

        _director.KeypadDispatcher.DispatchKeypadMsg(CCKeypadMSGType.BackClicked);

        Assert.Equal(1, _layer.BackClicks);
    }

    [Fact]
    public void ResumeFromBackground_LeavesANodeTheGamePausedPaused()
    {
        _layer.ScheduleUpdate();
        _layer.PauseSchedulerAndActions();

        PauseThenResumeFromBackground();

        Assert.True(_director.Scheduler.IsTargetPaused(_layer));
    }

    [Fact]
    public void ResumeFromBackground_ResumesTheDirector()
    {
        PauseThenResumeFromBackground();

        Assert.False(_director.IsPaused);
    }

    private void PauseThenResumeFromBackground()
    {
        _director.Pause();
        Assert.True(_director.IsPaused);
#pragma warning disable CS0618 // The obsolete method is the one under test.
        _director.ResumeFromBackground();
#pragma warning restore CS0618
    }

    private sealed class CountingLayer : CCLayer
    {
        public int Entered { get; private set; }

        public int Exited { get; private set; }

        public int BackClicks { get; private set; }

        public override void OnEnter()
        {
            base.OnEnter();
            Entered++;
        }

        public override void OnExit()
        {
            Exited++;
            base.OnExit();
        }

        public override void KeyBackClicked() => BackClicks++;
    }
}
