using Cocos2D;
using Xunit;

namespace Cocos2DMono.UnitTests;

// Regression tests for buttons whose title nodes aren't labels, from the controls' nullable
// conversion (C2D-305), whose backgrounds aren't nine-slice sprites (C2D-332), and that are set
// up more than once (C2D-333).
public class CCControlButtonTests
{
    // The button's only children are its title and its background, once each.
    private static void AssertChildrenAreTheTitleAndBackground(CCControlButton button)
    {
        Assert.Equal(2, button.ChildrenCount);
        Assert.Contains(button.TitleLabel!, button.Children!);
        Assert.Contains(button.BackgroundSprite!, button.Children!);
    }

    // CCLayer's constructor runs Init, which sets the button up with an empty label and sprite.
    // The constructors that take a title or a background then set it up again, and the first
    // pass's label and sprite stayed on the button as hidden children.
    [Theory]
    [InlineData("no arguments")]
    [InlineData("a title node and a background")]
    [InlineData("a title, a font name and a size")]
    [InlineData("a background")]
    public void Constructor_LeavesOnlyTheTitleAndTheBackgroundAsChildren(string arguments)
    {
        CCControlButton button = arguments switch
        {
            "no arguments" => new CCControlButton(),
            "a title node and a background" => new CCControlButton(new CCNode(), new CCNode()),
            "a title, a font name and a size" => new CCControlButton("Play", "Arial", 12),
            _ => new CCControlButton(new CCNode()),
        };

        AssertChildrenAreTheTitleAndBackground(button);
    }

    [Fact]
    public void InitWithLabelAndBackgroundSprite_OnABuiltButton_ReplacesItsTitleAndBackground()
    {
        var oldTitle = new CCNode();
        var oldBackground = new CCNode();
        var button = new CCControlButton(oldTitle, oldBackground);
        var title = new CCNode();
        var background = new CCNode();

        button.InitWithLabelAndBackgroundSprite(title, background);

        Assert.Same(title, button.TitleLabel);
        Assert.Same(background, button.BackgroundSprite);
        AssertChildrenAreTheTitleAndBackground(button);
        Assert.Null(oldTitle.Parent);
        Assert.Null(oldBackground.Parent);
    }

    // Set up with the nodes it already has, the button added them a second time. They now come
    // off and go back on, and they aren't cleaned up on the way, so they keep their actions.
    [Fact]
    public void InitWithLabelAndBackgroundSprite_WithTheButtonsOwnNodes_KeepsThemOnceWithTheirActions()
    {
        var title = new CCNode();
        var background = new CCNode();
        var button = new CCControlButton(title, background);
        title.RunAction(new CCDelayTime(1));
        background.RunAction(new CCDelayTime(1));

        button.InitWithLabelAndBackgroundSprite(title, background);

        AssertChildrenAreTheTitleAndBackground(button);
        Assert.Equal(1, title.NumberOfRunningActions());
        Assert.Equal(1, background.NumberOfRunningActions());
    }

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
