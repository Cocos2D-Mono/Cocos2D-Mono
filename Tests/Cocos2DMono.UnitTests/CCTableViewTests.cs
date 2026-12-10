using Cocos2D;
using Xunit;

namespace Cocos2DMono.UnitTests;

// Regression tests for the scroll views' nullable conversion (C2D-305), and for table views that
// are set up more than once (C2D-359).
public class CCTableViewTests
{
    // A table view's only child is its container, which holds the cells.
    private static void AssertTheContainerIsTheOnlyChild(CCTableView table)
    {
        Assert.Equal(1, table.ChildrenCount);
        Assert.Same(table.Container, table.Children![0]);
    }

    private sealed class ThreeCells : ICCTableViewDataSource
    {
        public CCSize TableCellSizeForIndex(CCTableView table, int idx) => new CCSize(50, 20);
        public CCTableViewCell TableCellAtIndex(CCTableView table, int idx) => table.DequeueCell() ?? new CCTableViewCell();
        public int NumberOfCellsInTableView(CCTableView table) => 3;
    }

    private sealed class TouchRecorder : ICCTableViewDelegate
    {
        public CCTableViewCell? Touched;
        public void TableCellTouched(CCTableView table, CCTableViewCell cell) => Touched = cell;
        public void TableCellHighlight(CCTableView table, CCTableViewCell cell) { }
        public void TableCellUnhighlight(CCTableView table, CCTableViewCell cell) { }
        public void TableCellWillRecycle(CCTableView table, CCTableViewCell cell) { }
        public void ScrollViewDidScroll(CCScrollView view) { }
        public void ScrollViewDidZoom(CCScrollView view) { }
    }

    [Fact]
    public void TouchEnded_WithoutAParent_ReportsTheTouchedCell()
    {
        // Converting the bounding box to world space read the missing parent, which threw
        // NullReferenceException.
        var table = new CCTableView(new ThreeCells(), new CCSize(50, 60));
        var recorder = new TouchRecorder();
        table.Delegate = recorder;
        // A touch 10 points up from the table's bottom edge, on the first cell.
        var touch = new CCTouch(1, 25, CCDirector.SharedDirector.WinSize.Height - 10);

        Assert.True(table.TouchBegan(touch));
        table.TouchEnded(touch);

        Assert.NotNull(recorder.Touched);
        Assert.Equal(0, recorder.Touched.Index);
    }

    // CCLayer's constructor sets a table view up as a scroll view, with Init, and the scroll
    // view's constructor did that again before the table view set itself up. Each time added a
    // container, so a new table view had two empty ones besides its own.
    [Theory]
    [InlineData("a data source and a size")]
    [InlineData("a data source, a size and a container")]
    [InlineData("no arguments, then InitWithViewSize")]
    public void Constructor_LeavesOnlyTheContainerAsAChild(string arguments)
    {
        var size = new CCSize(50, 60);
        CCTableView table;
        switch (arguments)
        {
            case "a data source and a size":
                table = new CCTableView(new ThreeCells(), size);
                break;
            case "a data source, a size and a container":
                table = new CCTableView(new ThreeCells(), size, new CCNode());
                break;
            default:
                table = new CCTableView();
                table.InitWithViewSize(size, null);
                break;
        }

        AssertTheContainerIsTheOnlyChild(table);
    }

    [Fact]
    public void InitWithViewSize_OnABuiltTable_ReplacesItsContainer()
    {
        var table = new CCTableView(new ThreeCells(), new CCSize(50, 60));
        CCNode oldContainer = table.Container;
        var container = new CCNode();

        table.InitWithViewSize(new CCSize(50, 60), container);

        Assert.Same(container, table.Container);
        AssertTheContainerIsTheOnlyChild(table);
        Assert.Null(oldContainer.Parent);
    }

    // Set up with the container it already has, the table added it a second time. It now comes
    // off and goes back on, and it isn't cleaned up on the way, so it keeps its actions.
    [Fact]
    public void InitWithViewSize_WithTheTablesOwnContainer_KeepsItOnceWithItsActions()
    {
        var table = new CCTableView(new ThreeCells(), new CCSize(50, 60));
        CCNode container = table.Container;
        container.RunAction(new CCDelayTime(1));

        table.InitWithViewSize(new CCSize(50, 60), container);

        Assert.Same(container, table.Container);
        AssertTheContainerIsTheOnlyChild(table);
        Assert.Equal(1, container.NumberOfRunningActions());
    }
}
