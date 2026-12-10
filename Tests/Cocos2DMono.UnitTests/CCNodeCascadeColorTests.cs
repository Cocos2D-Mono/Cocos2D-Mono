using Cocos2D;
using Xunit;

namespace Cocos2DMono.UnitTests;

// Regression tests for colour cascading (C2D-349). CCNode and CCLayerRGBA each have their own
// UpdateDisplayedColor, and each passed its colour to its children only when opacity cascading
// was on too.
public class CCNodeCascadeColorTests
{
    private static readonly CCColor3B Red = new CCColor3B(255, 0, 0);

    // "node" runs CCNode's UpdateDisplayedColor, and "layer" runs CCLayerRGBA's.
    private static CCNode MakeNode(string kind) => kind == "node" ? new CCNode() : new CCLayerRGBA();

    [Theory]
    [InlineData("node")]
    [InlineData("layer")]
    public void Color_WithOnlyColorCascading_TintsTheChildren(string kind)
    {
        var parent = MakeNode(kind);
        parent.CascadeColorEnabled = true;
        var child = new CCNode();
        parent.AddChild(child);

        parent.Color = Red;

        Assert.Equal(Red, child.DisplayedColor);
    }

    // The colour a node gets from its parent goes on to its own children too.
    [Theory]
    [InlineData("node")]
    [InlineData("layer")]
    public void Color_WithOnlyColorCascadingInTheMiddle_ReachesTheGrandchildren(string kind)
    {
        var parent = new CCNode { CascadeColorEnabled = true, CascadeOpacityEnabled = true };
        var middle = MakeNode(kind);
        middle.CascadeColorEnabled = true;
        var grandchild = new CCNode();
        parent.AddChild(middle);
        middle.AddChild(grandchild);

        parent.Color = Red;

        Assert.Equal(Red, middle.DisplayedColor);
        Assert.Equal(Red, grandchild.DisplayedColor);
    }

    // What a game sees: tinting a colour layer tints what's on it.
    [Fact]
    public void TintTo_OnALayerWithOnlyColorCascading_TintsTheChildren()
    {
        var layer = new CCLayerColor(new CCColor4B(255, 255, 255, 255));
        layer.CascadeColorEnabled = true;
        var sprite = new CCSprite();
        layer.AddChild(sprite);
        var tint = new CCTintTo(1f, 255, 0, 0);
        try
        {
            layer.RunAction(tint);
            tint.Update(1f);

            Assert.Equal(Red, sprite.DisplayedColor);
        }
        finally
        {
            layer.StopAllActions();
        }
    }
}
