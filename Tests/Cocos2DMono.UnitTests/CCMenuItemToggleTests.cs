using System;
using Cocos2D;
using Xunit;

namespace Cocos2DMono.UnitTests;

// Tests from the menus' nullable conversion (C2D-299): a toggle made with the parameterless
// constructor had no sub-item list, so AddSubItem and Enabled threw NullReferenceException. And
// regression tests for states that join a toggle after it's made, or through Create (C2D-312).
public class CCMenuItemToggleTests
{
    [Fact]
    public void AddSubItem_OnAToggleMadeWithNew_AddsTheItem()
    {
        var toggle = new CCMenuItemToggle();
        var item = new CCMenuItem();

        toggle.AddSubItem(item);

        Assert.Same(item, Assert.Single(toggle.SubItems));
    }

    [Fact]
    public void Enabled_OnAToggleMadeWithNew_DoesNotThrow()
    {
        var toggle = new CCMenuItemToggle();

        toggle.Enabled = false;

        Assert.False(toggle.Enabled);
    }

    // Made with a selector, an item is anchored in the middle, as labels, fonts and sprites are.
    private static CCMenuItem Item(float width, float height)
    {
        var item = new CCMenuItem(null);
        item.ContentSize = new CCSize(width, height);
        return item;
    }

    [Fact]
    public void AddSubItem_ShowsTheItemOnceItsSelected()
    {
        // AddSubItem only added the item to the list, so it never became the toggle's child, and
        // once it was selected the toggle showed nothing.
        var first = Item(100, 50);
        var second = Item(100, 50);
        var toggle = CCMenuItemToggle.Create(first);

        toggle.AddSubItem(second);

        Assert.Same(toggle, second.Parent);
        Assert.False(second.Visible);

        toggle.Activate();

        Assert.Same(second, toggle.SelectedItem);
        Assert.True(second.Visible);
        Assert.False(first.Visible);
    }

    [Fact]
    public void AddSubItem_GrowsTheToggleToFitTheItem_AndCentresEveryState()
    {
        var first = Item(100, 50);
        var second = Item(160, 40);
        var toggle = CCMenuItemToggle.Create(first);

        toggle.AddSubItem(second);

        Assert.Equal(new CCSize(160, 50), toggle.ContentSize);
        Assert.Equal(CCPoint.AnchorMiddle, second.AnchorPoint);
        Assert.Equal(new CCPoint(80, 25), first.Position);
        Assert.Equal(new CCPoint(80, 25), second.Position);
    }

    [Fact]
    public void AddSubItem_MovesTheOtherStatesWithTheCentre()
    {
        // Growing the toggle moves its centre. A state it already had keeps its place relative to
        // the centre, so one that was moved off the centre isn't put back on it.
        var first = Item(100, 50);
        var toggle = CCMenuItemToggle.Create(first);
        first.Position = new CCPoint(60, 30);

        toggle.AddSubItem(Item(160, 40));

        Assert.Equal(new CCPoint(90, 30), first.Position);
    }

    [Fact]
    public void AddSubItem_WithAnItemThatAlreadyHasAParent_ThrowsAndChangesNothing()
    {
        // Making the item the toggle's child too would leave it in two nodes' children.
        var toggle = CCMenuItemToggle.Create(Item(100, 50));
        var parent = new CCNode();
        var item = Item(160, 40);
        parent.AddChild(item);

        Assert.Throws<ArgumentException>(() => toggle.AddSubItem(item));

        Assert.Single(toggle.SubItems);
        Assert.Same(parent, item.Parent);
        Assert.Equal(new CCSize(100, 50), toggle.ContentSize);
    }

    [Fact]
    public void AddSubItem_WithAnItemThatsAlreadyTheTogglesChild_AddsIt()
    {
        // Code that worked round the bug made a state the toggle's child before adding it, and a
        // state can be listed twice. Neither leaves the item in two nodes' children.
        var first = Item(100, 50);
        var toggle = CCMenuItemToggle.Create(first);
        var second = Item(100, 50);
        toggle.AddChild(second, 0);
        second.Visible = false;

        toggle.AddSubItem(second);
        toggle.AddSubItem(first);
        toggle.Activate();

        Assert.Equal(new[] { first, second, first }, toggle.SubItems);
        Assert.Same(toggle, second.Parent);
        Assert.Same(second, toggle.SelectedItem);
        Assert.True(second.Visible);
        Assert.False(first.Visible);
    }

    [Fact]
    public void SelectedIndex_ShowsAnItemAddedStraightToSubItems()
    {
        // The test app's menu adds states this way, as cocos2d-x's does. Selecting one made it
        // visible but not a child, so the toggle showed nothing.
        var off = Item(60, 40);
        var toggle = new CCMenuItemToggle(null, off);
        CCMenuItem[] states = [Item(80, 40), Item(90, 40), Item(120, 40)];
        toggle.SubItems.AddRange(states);

        toggle.SelectedIndex = 2;

        Assert.All(states, state => Assert.Same(toggle, state.Parent));
        Assert.True(states[1].Visible);
        Assert.False(off.Visible);
        Assert.False(states[0].Visible);
        Assert.False(states[2].Visible);
        Assert.Equal(new CCSize(120, 40), toggle.ContentSize);
        Assert.All(toggle.SubItems, state => Assert.Equal(new CCPoint(60, 20), state.Position));
    }

    [Fact]
    public void SelectedIndex_LeavesAnItemInSubItemsThatsAnotherNodesChildThere()
    {
        // Making it the toggle's child too would leave it in two nodes' children.
        var toggle = new CCMenuItemToggle(null, Item(60, 40));
        var parent = new CCNode();
        var item = Item(80, 40);
        parent.AddChild(item);
        toggle.SubItems.Add(item);

        toggle.SelectedIndex = 1;

        Assert.Same(parent, item.Parent);
        Assert.Equal(new CCSize(60, 40), toggle.ContentSize);
    }

    // With no items, the constructor that takes a selector starts the index at int.MaxValue, and
    // the parameterless one at -1.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AddSubItem_OnAToggleMadeWithNoItems_ShowsTheFirstState_AndATapMovesOn(bool withSelector)
    {
        // AddSubItem selected no state, so the toggle showed none. Grown to fit its states, it
        // takes taps, and a menu starts a tap with Selected, which then indexed the sub-items with
        // no state selected.
        var toggle = withSelector ? new CCMenuItemToggle(null) : new CCMenuItemToggle();
        CCMenuItem[] states = [Item(100, 50), Item(100, 50), Item(100, 50)];
        foreach (CCMenuItem state in states)
        {
            toggle.AddSubItem(state);
        }

        Assert.Equal(0, toggle.SelectedIndex);
        Assert.True(states[0].Visible);
        Assert.Equal(new CCSize(100, 50), toggle.ContentSize);

        // A tap, in the order CCMenu makes the calls.
        toggle.Selected();
        toggle.Unselected();
        toggle.Activate();

        Assert.Equal(1, toggle.SelectedIndex);
        Assert.True(states[1].Visible);
        Assert.False(states[0].Visible);
    }

    [Fact]
    public void Activate_OnAToggleMadeWithNoItems_SelectsTheFirstStateAddedToSubItems()
    {
        // States added straight to SubItems leave the index at the constructor's int.MaxValue
        // until one is selected. Activate added 1 to it, which wrapped round to a negative index,
        // so with three states it threw ArgumentOutOfRangeException.
        var toggle = new CCMenuItemToggle(null);
        CCMenuItem[] states = [Item(100, 50), Item(100, 50), Item(100, 50)];
        toggle.SubItems.AddRange(states);

        toggle.Activate();

        Assert.Equal(0, toggle.SelectedIndex);
        Assert.Same(toggle, states[0].Parent);
        Assert.True(states[0].Visible);
    }

    [Fact]
    public void SelectedAndUnselected_WithNoStateSelected_DoNotThrow()
    {
        // A menu calls them on touch-down and touch-up. They indexed the sub-items with the
        // constructor's int.MaxValue, before any state was selected.
        var toggle = new CCMenuItemToggle(null);
        toggle.SubItems.Add(Item(100, 50));

        toggle.Selected();
        Assert.True(toggle.IsSelected);

        toggle.Unselected();
        Assert.False(toggle.IsSelected);
    }

    [Fact]
    public void Create_DrawsItsItemOverTheToggle()
    {
        // Create left the item at the toggle's origin, so an item anchored in the middle was drawn
        // half its size below and to the left of where the toggle takes taps.
        var item = Item(100, 50);

        var toggle = CCMenuItemToggle.Create(item);

        Assert.Equal(new CCSize(100, 50), toggle.ContentSize);
        Assert.Equal(new CCRect(0, 0, 100, 50), item.BoundingBox);
    }
}
