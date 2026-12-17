using Cocos2D;
using Xunit;

namespace Cocos2DMono.UnitTests;

// Regression tests for CCLabelTTF's constructor with no arguments (C2D-403). CCSprite's constructor
// runs Init, and CCLabelTTF's ran it again, so an Init override ran twice.
public class CCLabelTTFTests
{
    private sealed class InitCountingLabel : CCLabelTTF
    {
        public int InitCalls { get; private set; }

        public override bool Init()
        {
            InitCalls++;
            return base.Init();
        }
    }

    [Fact]
    public void Constructor_WithNoArguments_RunsInitOnce()
    {
        var label = new InitCountingLabel();

        Assert.Equal(1, label.InitCalls);
    }

    // The constructor cleared the font before it ran Init again, so the second call is what set
    // it. With neither, a new label still has no text, in Helvetica at size 12, aligned left and
    // to the top.
    [Fact]
    public void ANewLabel_UsesHelveticaAtSize12()
    {
        var label = new CCLabelTTF();

        Assert.Equal(string.Empty, label.Text);
        Assert.Equal("Helvetica", label.FontName);
        Assert.Equal(12f, label.FontSize);
        Assert.Equal(CCTextAlignment.Left, label.HorizontalAlignment);
        Assert.Equal(CCVerticalTextAlignment.Top, label.VerticalAlignment);
    }
}
