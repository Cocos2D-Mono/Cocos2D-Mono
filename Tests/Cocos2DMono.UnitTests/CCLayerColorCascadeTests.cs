using System;
using Cocos2D;
using Microsoft.Xna.Framework;
using Xunit;

namespace Cocos2DMono.UnitTests;

// Regression tests for colour layers under a parent that cascades its colour or opacity (C2D-404).
// CCLayerColor bakes its colour and opacity into the vertices of its square, and only its own Color
// and Opacity setters rebuilt them. A parent passes its colour and opacity on through
// UpdateDisplayedColor and UpdateDisplayedOpacity, which changed the layer's DisplayedColor and
// DisplayedOpacity but not what it drew. CCLayerGradient is a CCLayerColor, so it had the same gap.
public class CCLayerColorCascadeTests
{
    private static readonly CCColor3B Red = new CCColor3B(255, 0, 0);
    private static readonly CCColor4B OpaqueWhite = new CCColor4B(255, 255, 255, 255);

    private sealed class VertexLayer : CCLayerColor
    {
        public VertexLayer(CCColor4B color) : base(color)
        {
        }

        public Color Vertex(int index) => m_pSquareVertices[index].Color;
    }

    private sealed class VertexGradient : CCLayerGradient
    {
        public VertexGradient(CCColor4B start, CCColor4B end) : base(start, end)
        {
        }

        public Color Vertex(int index) => m_pSquareVertices[index].Color;
    }

    // "node" passes its colour and opacity on with CCNode's UpdateDisplayedColor and
    // UpdateDisplayedOpacity, and "layer" with CCLayerRGBA's.
    private static CCNode MakeParent(string kind, bool cascadeColor, bool cascadeOpacity)
    {
        CCNode parent = kind == "node" ? new CCNode() : new CCLayerRGBA();
        parent.CascadeColorEnabled = cascadeColor;
        parent.CascadeOpacityEnabled = cascadeOpacity;
        return parent;
    }

    // The vertex colour CCLayerColor makes of a displayed colour and opacity.
    private static Color LayerVertex(byte r, byte g, byte b, byte a) =>
        new Color(r / 255.0f, g / 255.0f, b / 255.0f, a / 255.0f);

    private static void AssertEveryVertex(Color expected, Func<int, Color> vertex)
    {
        for (int i = 0; i < 4; i++)
        {
            Assert.Equal(expected, vertex(i));
        }
    }

    [Theory]
    [InlineData("node")]
    [InlineData("layer")]
    public void ColorLayer_UnderAParentThatCascadesItsColor_DrawsTheTint(string kind)
    {
        var parent = MakeParent(kind, cascadeColor: true, cascadeOpacity: false);
        var layer = new VertexLayer(OpaqueWhite);
        parent.AddChild(layer);

        parent.Color = Red;

        AssertEveryVertex(LayerVertex(255, 0, 0, 255), layer.Vertex);
    }

    [Theory]
    [InlineData("node")]
    [InlineData("layer")]
    public void ColorLayer_UnderAParentThatCascadesItsOpacity_DrawsTheFade(string kind)
    {
        var parent = MakeParent(kind, cascadeColor: false, cascadeOpacity: true);
        var layer = new VertexLayer(OpaqueWhite);
        parent.AddChild(layer);

        parent.Opacity = 128;

        AssertEveryVertex(LayerVertex(255, 255, 255, 128), layer.Vertex);
    }

    // The parent's colour multiplies the layer's own, and the layer's own comes back with white.
    [Fact]
    public void ColorLayer_TakesTheParentsTintOnItsOwnColor_AndLosesItWithWhite()
    {
        var parent = MakeParent("node", cascadeColor: true, cascadeOpacity: true);
        var layer = new VertexLayer(new CCColor4B(200, 100, 50, 255));
        parent.AddChild(layer);

        parent.Color = Red;
        AssertEveryVertex(LayerVertex(200, 0, 0, 255), layer.Vertex);

        parent.Color = CCTypes.CCWhite;
        AssertEveryVertex(LayerVertex(200, 100, 50, 255), layer.Vertex);
    }

    // What a game sees: a popup that cascades its opacity fades out with its dimmed backdrop.
    [Fact]
    public void FadeOut_OnAPopupThatCascadesItsOpacity_FadesItsBackdrop()
    {
        var popup = MakeParent("node", cascadeColor: false, cascadeOpacity: true);
        var backdrop = new VertexLayer(new CCColor4B(0, 0, 0, 128));
        popup.AddChild(backdrop);
        var fade = new CCFadeOut(1f);
        try
        {
            popup.RunAction(fade);
            fade.Update(1f);

            AssertEveryVertex(LayerVertex(0, 0, 0, 0), backdrop.Vertex);
        }
        finally
        {
            popup.StopAllActions();
        }
    }

    // A parent that doesn't cascade leaves the layer's colour alone.
    [Fact]
    public void ColorLayer_UnderAParentThatDoesntCascade_KeepsItsColor()
    {
        var parent = MakeParent("node", cascadeColor: false, cascadeOpacity: false);
        var layer = new VertexLayer(OpaqueWhite);
        parent.AddChild(layer);

        parent.Color = Red;
        parent.Opacity = 128;

        AssertEveryVertex(LayerVertex(255, 255, 255, 255), layer.Vertex);
    }

    [Fact]
    public void Gradient_UnderAParentThatCascadesItsOpacity_FadesBothEnds()
    {
        var parent = MakeParent("node", cascadeColor: false, cascadeOpacity: true);
        var gradient = new VertexGradient(OpaqueWhite, OpaqueWhite);
        parent.AddChild(gradient);

        parent.Opacity = 128;

        // CCLayerGradient scales each end's opacity by the displayed opacity like this.
        byte alpha = (byte) (255 * (128 / 255.0f));
        AssertEveryVertex(new Color(255, 255, 255, (int) alpha), gradient.Vertex);
    }

    // The tint reaches both ends, so a white-to-white gradient under a red parent is red all over.
    [Fact]
    public void Gradient_UnderAParentThatCascadesItsColor_TintsBothEnds()
    {
        var parent = MakeParent("node", cascadeColor: true, cascadeOpacity: false);
        var gradient = new VertexGradient(OpaqueWhite, OpaqueWhite);
        parent.AddChild(gradient);

        parent.Color = Red;

        AssertEveryVertex(new Color(255, 0, 0, 255), gradient.Vertex);
    }

    // An end colour set later takes the parent's tint as well.
    [Fact]
    public void Gradient_EndColorSetUnderATintingParent_TakesTheTint()
    {
        var parent = MakeParent("node", cascadeColor: true, cascadeOpacity: false);
        var gradient = new VertexGradient(OpaqueWhite, new CCColor4B(0, 0, 0, 255));
        parent.AddChild(gradient);
        parent.Color = Red;

        gradient.EndColor = CCTypes.CCWhite;

        AssertEveryVertex(new Color(255, 0, 0, 255), gradient.Vertex);
    }

    // Setting a node's own colour while its cascading is off drops its parent's tint, as CCNode and
    // CCLayerRGBA do. A gradient drops it from both ends, not just the start.
    [Theory]
    [InlineData("StartColor")]
    [InlineData("Color")]
    public void Gradient_StartColorSetWithItsCascadingOff_DropsTheTintFromBothEnds(string property)
    {
        var parent = MakeParent("node", cascadeColor: true, cascadeOpacity: false);
        var gradient = new VertexGradient(OpaqueWhite, OpaqueWhite);
        parent.AddChild(gradient);
        parent.Color = Red;

        if (property == "StartColor")
        {
            gradient.StartColor = CCTypes.CCWhite;
        }
        else
        {
            gradient.Color = CCTypes.CCWhite;
        }

        Assert.Equal(CCTypes.CCWhite, gradient.DisplayedColor);
        AssertEveryVertex(new Color(255, 255, 255, 255), gradient.Vertex);
    }

    // Initialising the layer again sets its start colour straight, so the end colour drops the
    // tint as well.
    [Fact]
    public void Gradient_InitialisedAgainUnderATintingParent_DropsTheTintFromBothEnds()
    {
        var parent = MakeParent("node", cascadeColor: true, cascadeOpacity: false);
        var gradient = new VertexGradient(OpaqueWhite, OpaqueWhite);
        parent.AddChild(gradient);
        parent.Color = Red;

        gradient.InitWithColor(OpaqueWhite, 100, 50);

        AssertEveryVertex(new Color(255, 255, 255, 255), gradient.Vertex);
    }
}
