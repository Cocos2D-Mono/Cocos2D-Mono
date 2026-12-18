using Cocos2D;
using Xunit;

namespace Cocos2DMono.UnitTests;

// A regression test for CCLayerRGBA's constructor (C2D-403). CCLayer's constructor runs Init, and
// CCLayerRGBA's constructor body ran after it and set the colour, the opacity and cascading back to
// their defaults, so a subclass lost whatever its Init set on them.
public class CCLayerRGBATests
{
    private sealed class TintedLayer : CCLayerRGBA
    {
        public override bool Init()
        {
            if (!base.Init())
            {
                return false;
            }

            CascadeColorEnabled = true;
            CascadeOpacityEnabled = true;
            Color = new CCColor3B(10, 20, 30);
            Opacity = 100;
            return true;
        }
    }

    private sealed class LayerThatSkipsTheBaseInit : CCLayerRGBA
    {
        public override bool Init() => true;
    }

    [Fact]
    public void Constructor_KeepsWhatInitSets()
    {
        var layer = new TintedLayer();

        Assert.True(layer.CascadeColorEnabled);
        Assert.True(layer.CascadeOpacityEnabled);
        Assert.Equal(new CCColor3B(10, 20, 30), layer.Color);
        Assert.Equal(new CCColor3B(10, 20, 30), layer.DisplayedColor);
        Assert.Equal(100, layer.Opacity);
        Assert.Equal(100, layer.DisplayedOpacity);
    }

    // The constructor set these defaults whatever Init did. A layer whose Init doesn't run the
    // base one still starts opaque white, with cascading off.
    [Fact]
    public void ALayerWhoseInitSkipsTheBase_StartsOpaqueWhite()
    {
        var layer = new LayerThatSkipsTheBaseInit();

        Assert.Equal(CCTypes.CCWhite, layer.Color);
        Assert.Equal(CCTypes.CCWhite, layer.DisplayedColor);
        Assert.Equal(255, layer.Opacity);
        Assert.Equal(255, layer.DisplayedOpacity);
        Assert.False(layer.CascadeColorEnabled);
        Assert.False(layer.CascadeOpacityEnabled);
    }
}
