using System.Runtime.CompilerServices;
using Cocos2D;
using cocos2d.base_nodes;
using Xunit;

namespace Cocos2DMono.UnitTests;

public class CCNodeTests
{
    [Fact]
    public void Construct_Headless_DefaultsAreEmpty()
    {
        // Proves CCNode constructs without a graphics device: its ctor pulls the
        // Scheduler/ActionManager from the lazily-created shared director, which
        // initializes without GL.
        var node = new CCNode();

        Assert.Null(node.Parent);
        Assert.Equal(0, node.ChildrenCount);
    }

    [Fact]
    public void AddChild_SetsParentAndCount()
    {
        var parent = new CCNode();
        var child = new CCNode();

        parent.AddChild(child);

        Assert.Same(parent, child.Parent);
        Assert.Equal(1, parent.ChildrenCount);
    }

    [Fact]
    public void AddChild_WithTag_IsFoundByGetChildByTag()
    {
        var parent = new CCNode();
        var child = new CCNode();

        parent.AddChild(child, 0, 42);

        Assert.Equal(42, child.Tag);
        Assert.Same(child, parent.GetChildByTag(42));
    }

    [Fact]
    public void GetChildByTag_MissingTag_ReturnsNull()
    {
        var parent = new CCNode();
        parent.AddChild(new CCNode(), 0, 1);

        Assert.Null(parent.GetChildByTag(999));
    }

    [Fact]
    public void RemoveChild_ClearsParent_Count_AndTagIndex()
    {
        var parent = new CCNode();
        var child = new CCNode();
        parent.AddChild(child, 0, 7);

        parent.RemoveChild(child);

        Assert.Null(child.Parent);
        Assert.Equal(0, parent.ChildrenCount);
        // The tag index stays in sync: a removed child is no longer resolvable by its tag.
        Assert.Null(parent.GetChildByTag(7));
    }

    [Fact]
    public void RemoveChildByTag_RemovesTheTaggedChild()
    {
        var parent = new CCNode();
        var child = new CCNode();
        parent.AddChild(child, 0, 5);

        parent.RemoveChildByTag(5);

        Assert.Null(child.Parent);
        Assert.Equal(0, parent.ChildrenCount);
        Assert.Null(parent.GetChildByTag(5));
    }

    [Fact]
    public void RemoveAllChildren_EmptiesAndClearsParents()
    {
        var parent = new CCNode();
        var a = new CCNode();
        var b = new CCNode();
        parent.AddChild(a, 0, 1);
        parent.AddChild(b, 0, 2);

        parent.RemoveAllChildren();

        Assert.Equal(0, parent.ChildrenCount);
        Assert.Null(a.Parent);
        Assert.Null(b.Parent);
        Assert.Null(parent.GetChildByTag(1));
        Assert.Null(parent.GetChildByTag(2));
    }

    [Fact]
    public void Tag_ChangeAfterAdd_UpdatesParentIndex()
    {
        // Changing an attached child's Tag must re-register it in the parent's tag index.
        var parent = new CCNode();
        var child = new CCNode();
        parent.AddChild(child, 0, 10);

        child.Tag = 20;

        Assert.Null(parent.GetChildByTag(10));         // old tag no longer resolves
        Assert.Same(child, parent.GetChildByTag(20));  // new tag resolves
    }

    [Fact]
    public void Compare_OrdersByZOrderThenArrival()
    {
        var parent = new CCNode();
        var first = new CCNode();
        var second = new CCNode();
        var back = new CCNode();
        parent.AddChild(first, 1);
        parent.AddChild(second, 1);
        parent.AddChild(back, 0);

        Assert.True(parent.Compare(back, first) < 0);    // lower z sorts first
        Assert.True(parent.Compare(first, second) < 0); // same z: earlier arrival first
        Assert.Equal(0, parent.Compare(first, first));
    }

    [Fact]
    public void Compare_NullArguments_SortFirstInsteadOfThrowing()
    {
        // IComparer<T> allows nulls (C2D-267); they used to throw NullReferenceException.
        var node = new CCNode();

        Assert.Equal(0, node.Compare(null, null));
        Assert.True(node.Compare(null, node) < 0);
        Assert.True(node.Compare(node, null) > 0);
    }

    [Fact]
    public void SortAllChildren_ReorderFlagWithNoChildren_DoesNotThrow()
    {
        // The reorder flag can be set on a node with no children (it is deserialized).
        var node = new ProbeNode();
        node.MarkReorderDirty();

        Assert.Null(Record.Exception(() => node.SortAllChildren()));
    }

    [Fact]
    public void UpdateZOrderRange_WithNoChildren_DoesNotThrow()
    {
        var node = new ProbeNode();

        Assert.Null(Record.Exception(() => node.RecomputeZOrderRange()));
    }

    [Fact]
    public void TapNode_RefreshContentSize_WithNoChildren_IsZero()
    {
        var node = new ProbeTapNode { ContentSize = new CCSize(10, 10) };

        node.Refresh();

        Assert.Equal(0, node.ContentSize.Width);
        Assert.Equal(0, node.ContentSize.Height);
    }

    [Fact]
    public void OnEnterAndOnExit_AGamePadNodeWithoutAnApplication_RunAndStop()
    {
        // Entering and exiting subscribed to the application's game pad events without checking
        // that there is an application, which a CCGameView doesn't have, so they threw
        // NullReferenceException (C2D-303). Enabling a node's game pad enables the director's.
        CCDirector director = CCDirector.SharedDirector;
        bool directorGamePad = director.GamePadEnabled;
        try
        {
            var node = new CCNode { GamePadEnabled = true };

            node.OnEnter();
            Assert.True(node.IsRunning);
            node.OnExit();
            Assert.False(node.IsRunning);
        }
        finally
        {
            director.GamePadEnabled = directorGamePad;
        }
    }

    // The tests below come from C2D-365. CCNode had a finalizer that called Cleanup, so once the
    // GC collected a node, Cleanup ran on the finalizer thread, alongside the game thread. That
    // happened to every node, cleaned up or not, and a subclass's override ran in full each time.
    // Each test checks that the node was collected, so a finalizer would have run.
    [Fact]
    public void ANodeCleanedUpAndDropped_IsCleanedUpOnlyOnce()
    {
        var cleanups = new List<int>();

        WeakReference node = CleanUpAndDrop(cleanups);
        Collect();

        Assert.False(node.IsAlive);
        Assert.Equal([Environment.CurrentManagedThreadId], cleanups);
    }

    [Fact]
    public void AChildRemovedWithCleanupAndDropped_IsCleanedUpOnlyOnce()
    {
        var parent = new CCNode();
        var cleanups = new List<int>();

        WeakReference child = AddThenRemoveWithCleanup(parent, cleanups);
        Collect();

        Assert.False(child.IsAlive);
        Assert.Equal([Environment.CurrentManagedThreadId], cleanups);
        GC.KeepAlive(parent); // the parent outlives the child, as a scene does
    }

    [Fact]
    public void ANodeDroppedWithoutCleanup_IsNotCleanedUpWhenCollected()
    {
        var cleanups = new List<int>();

        WeakReference node = Drop(cleanups);
        Collect();

        Assert.False(node.IsAlive);
        Assert.Empty(cleanups);
    }

    // Not inlined, so no local in a test refers to the node.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CleanUpAndDrop(List<int> cleanups)
    {
        var node = new CleanupRecordingNode(cleanups);
        node.Cleanup();
        return new WeakReference(node);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddThenRemoveWithCleanup(CCNode parent, List<int> cleanups)
    {
        var child = new CleanupRecordingNode(cleanups);
        parent.AddChild(child);
        parent.RemoveChild(child, true);
        return new WeakReference(child);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference Drop(List<int> cleanups) =>
        new WeakReference(new CleanupRecordingNode(cleanups));

    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    // Records the thread that each Cleanup call runs on.
    private sealed class CleanupRecordingNode(List<int> cleanups) : CCNode
    {
        public override void Cleanup()
        {
            lock (cleanups)
            {
                cleanups.Add(Environment.CurrentManagedThreadId);
            }
            base.Cleanup();
        }
    }

    private sealed class ProbeNode : CCNode
    {
        public void MarkReorderDirty() => m_bReorderChildDirty = true;

        public void RecomputeZOrderRange() => UpdateZOrderRange();
    }

    private sealed class ProbeTapNode : CCTapNode<string>
    {
        public void Refresh() => RefreshContentSize();
    }
}
