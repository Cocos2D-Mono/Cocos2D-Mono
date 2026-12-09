using Cocos2D;
using Xunit;

namespace Cocos2DMono.UnitTests;

// Regression tests for scroll views that didn't clip their content (C2D-353), and that are set up
// more than once (C2D-359).
public class CCScrollViewTests
{
    private sealed class OneCell : ICCTableViewDataSource
    {
        public CCSize TableCellSizeForIndex(CCTableView table, int idx) => new CCSize(50, 20);
        public CCTableViewCell TableCellAtIndex(CCTableView table, int idx) => table.DequeueCell() ?? new CCTableViewCell();
        public int NumberOfCellsInTableView(CCTableView table) => 1;
    }

    private sealed class InitCountingScrollView : CCScrollView
    {
        public int InitCalls { get; private set; }

        public override bool Init()
        {
            InitCalls++;
            return base.Init();
        }
    }

    // A scroll view's only child is its container, which holds what's added to the view.
    private static void AssertTheContainerIsTheOnlyChild(CCScrollView view)
    {
        Assert.Equal(1, view.ChildrenCount);
        Assert.Same(view.Container, view.Children![0]);
    }

    // CCLayer's constructor sets a scroll view up with Init, and the constructors that take a size
    // set it up again. Each time added a container, so the first one stayed on the view, empty.
    [Theory]
    [InlineData("no arguments")]
    [InlineData("a size")]
    [InlineData("a size and a container")]
    public void Constructor_LeavesOnlyTheContainerAsAChild(string arguments)
    {
        CCScrollView view = arguments switch
        {
            "no arguments" => new CCScrollView(),
            "a size" => new CCScrollView(new CCSize(100, 100)),
            _ => new CCScrollView(new CCSize(100, 100), new CCNode()),
        };

        AssertTheContainerIsTheOnlyChild(view);
    }

    // The parameterless constructor ran Init again, after CCLayer's constructor had, so an Init
    // override ran twice.
    [Fact]
    public void Constructor_WithNoArguments_RunsInitOnce()
    {
        var view = new InitCountingScrollView();

        Assert.Equal(1, view.InitCalls);
    }

    // Initialising a scroll view set the field behind ClippingToBounds, which skipped the setter
    // that turns clipping on. The property read true while the view drew outside itself.
    [Fact]
    public void ANewScrollView_ClipsToItsView()
    {
        var view = new CCScrollView(new CCSize(100, 100));

        Assert.True(view.ClippingToBounds);
        Assert.Equal(CCClipMode.Bounds, view.ChildClippingMode);
    }

    [Fact]
    public void AScrollViewMadeWithoutASize_ClipsToItsView()
    {
        Assert.Equal(CCClipMode.Bounds, new CCScrollView().ChildClippingMode);
    }

    [Fact]
    public void ANewTableView_ClipsToItsView()
    {
        var table = new CCTableView(new OneCell(), new CCSize(50, 60));

        Assert.True(table.ClippingToBounds);
        Assert.Equal(CCClipMode.Bounds, table.ChildClippingMode);
    }

    [Fact]
    public void ClippingToBounds_False_TurnsClippingOff()
    {
        var view = new CCScrollView(new CCSize(100, 100)) { ClippingToBounds = false };

        Assert.False(view.ClippingToBounds);
        Assert.Equal(CCClipMode.None, view.ChildClippingMode);
    }
}
