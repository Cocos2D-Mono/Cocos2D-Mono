using Cocos2D;
using Xunit;

namespace Cocos2DMono.UnitTests;

// Regression tests for CCLayerColor's constructors, which ran a subclass's Init twice (C2D-403).
// CCLayer's constructor runs Init, and CCLayerColor's constructors ran it again, so a subclass that
// adds its content in Init got two copies of it. CCLayerGradient's constructors go through
// CCLayerColor's, so gradients did the same.
public class CCLayerColorTests
{
    // Sets its colour up, then adds its content, as layers ported from cocos2d-x do in init.
    private sealed class LayerWithContent : CCLayerColor
    {
        public int InitCalls { get; private set; }

        public LayerWithContent()
        {
        }

        public LayerWithContent(CCColor4B color) : base(color)
        {
        }

        public LayerWithContent(CCColor4B color, float width, float height) : base(color, width, height)
        {
        }

        public override bool Init()
        {
            InitCalls++;
            if (!base.Init())
            {
                return false;
            }

            AddChild(new CCNode());
            return true;
        }
    }

    private sealed class GradientWithContent : CCLayerGradient
    {
        public int InitCalls { get; private set; }

        public GradientWithContent()
        {
        }

        public GradientWithContent(CCColor4B start, CCColor4B end) : base(start, end)
        {
        }

        public override bool Init()
        {
            InitCalls++;
            if (!base.Init())
            {
                return false;
            }

            AddChild(new CCNode());
            return true;
        }
    }

    [Theory]
    [InlineData("no arguments")]
    [InlineData("a colour")]
    [InlineData("a colour and a size")]
    public void Constructor_RunsInitOnce(string arguments)
    {
        LayerWithContent layer = arguments switch
        {
            "no arguments" => new LayerWithContent(),
            "a colour" => new LayerWithContent(new CCColor4B(10, 20, 30, 40)),
            _ => new LayerWithContent(new CCColor4B(10, 20, 30, 40), 100, 50),
        };

        Assert.Equal(1, layer.InitCalls);
        Assert.Equal(1, layer.ChildrenCount);
    }

    [Theory]
    [InlineData("no arguments")]
    [InlineData("two colours")]
    public void GradientConstructor_RunsInitOnce(string arguments)
    {
        GradientWithContent gradient = arguments == "no arguments"
            ? new GradientWithContent()
            : new GradientWithContent(new CCColor4B(10, 20, 30, 40), new CCColor4B(50, 60, 70, 80));

        Assert.Equal(1, gradient.InitCalls);
        Assert.Equal(1, gradient.ChildrenCount);
    }

    // CCLayerRGBA's constructor set the colour back to opaque white after the first Init call, and
    // the second call put the layer's own colour back. With neither, a new layer is still
    // transparent black.
    [Fact]
    public void ANewLayer_IsTransparentBlack()
    {
        var layer = new CCLayerColor();

        Assert.Equal(new CCColor3B(0, 0, 0), layer.Color);
        Assert.Equal(new CCColor3B(0, 0, 0), layer.DisplayedColor);
        Assert.Equal(0, layer.Opacity);
        Assert.Equal(0, layer.DisplayedOpacity);
    }

    [Fact]
    public void ALayerMadeWithAColour_HasThatColourAndSize()
    {
        var layer = new CCLayerColor(new CCColor4B(10, 20, 30, 40), 100, 50);

        Assert.Equal(new CCColor3B(10, 20, 30), layer.Color);
        Assert.Equal(40, layer.Opacity);
        Assert.Equal(new CCSize(100, 50), layer.ContentSize);
    }

    [Fact]
    public void ANewGradient_GoesFromOpaqueBlackToOpaqueBlack()
    {
        var gradient = new CCLayerGradient();

        Assert.Equal(new CCColor3B(0, 0, 0), gradient.StartColor);
        Assert.Equal(255, gradient.StartOpacity);
        Assert.Equal(new CCColor3B(0, 0, 0), gradient.EndColor);
        Assert.Equal(255, gradient.EndOpacity);
    }
}
