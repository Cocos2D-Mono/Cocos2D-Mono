using Cocos2D;
using Xunit;

namespace Cocos2DMono.UnitTests;

// Regression tests for buttons whose title nodes aren't labels, from the controls' nullable
// conversion (C2D-305), and whose backgrounds aren't nine-slice sprites (C2D-332).
public class CCControlButtonTests
{
    [Fact]
    public void Constructor_WithATitleNodeThatIsNotALabel_UsesItAsTheTitle()
    {
        // Initialising read the node's text as a label's, which threw NullReferenceException.
        // Laying out the button then cast it to a label, which threw InvalidCastException.
        var title = new CCNode();
        var background = new CCNode();

        var button = new CCControlButton(title, background);

        Assert.Same(title, button.TitleLabel);
        Assert.Same(background, button.BackgroundSprite);
        Assert.Equal(string.Empty, button.GetTitleForState(CCControlState.Normal));
    }

    [Fact]
    public void TitleFontMethods_ForAStateWhoseTitleNodeIsNotALabel_TreatItAsHavingNoFont()
    {
        // They cast the state's title node to a label, which threw InvalidCastException.
        var button = new CCControlButton("", "Arial", 12);
        button.SetTitleLabelForState(new CCNode(), CCControlState.Highlighted);

        Assert.Equal(string.Empty, button.GetTitleTtfForState(CCControlState.Highlighted));
        Assert.Equal(string.Empty, button.GetTitleBmFontForState(CCControlState.Highlighted));
        button.SetTitleTtfSizeForState(20, CCControlState.Highlighted);
    }

    // SetBackgroundSpriteForState gives a nine-slice background the button's preferred size. When
    // the preferred width wasn't 0, it cast the background to CCScale9Sprite whatever its type, so
    // any other node threw InvalidCastException.
    [Theory]
    [InlineData(100f, 0f)]
    [InlineData(0f, 50f)]
    [InlineData(100f, 50f)]
    public void SetBackgroundSpriteForState_WithAPreferredSize_ShowsAPlainSprite(
        float width, float height)
    {
        var button = new CCControlButton(new CCNode(), new CCNode());
        button.PreferredSize = new CCSize(width, height);
        var background = new CCSprite();

        button.SetBackgroundSpriteForState(background, CCControlState.Normal);

        Assert.Same(background, button.BackgroundSprite);
        Assert.Same(button, background.Parent);
        Assert.True(background.Visible);
    }

    [Theory]
    [InlineData(100f, 0f)]
    [InlineData(0f, 50f)]
    [InlineData(100f, 50f)]
    public void SetBackgroundSpriteForState_WithAPreferredSize_GivesANineSliceSpriteThatSize(
        float width, float height)
    {
        var button = new CCControlButton(new CCNode(), new CCNode());
        button.PreferredSize = new CCSize(width, height);
        var background = new CCScale9Sprite();

        button.SetBackgroundSpriteForState(background, CCControlState.Normal);

        Assert.Equal(new CCSize(width, height), background.PreferredSize);
    }
}
