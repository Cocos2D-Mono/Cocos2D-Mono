using System.Reflection;
using Cocos2D;
using Microsoft.Xna.Framework;
using Xunit;

namespace Cocos2DMono.UnitTests;

// CCAtlasNode bakes its colour and opacity into its quads. A parent with cascading on passes its
// colour and opacity down through UpdateDisplayedColor and UpdateDisplayedOpacity, which
// CCAtlasNode didn't override, so a CCLabelAtlas or CCTileMapAtlas went on drawing its own colour
// when such a parent was tinted or faded: a menu, for instance (C2D-392).
public class CCAtlasNodeCascadeTests
{
    private static readonly CCColor3B Red = new CCColor3B(255, 0, 0);

    [Theory]
    [InlineData(false, 255)]
    [InlineData(true, 128)] // with premultiplied alpha, the opacity scales the colour too
    public void TileMap_UnderAParentThatCascadesItsOpacity_DrawsTheFade(bool premultipliedAlpha, byte rgb)
    {
        var map = TileMap(premultipliedAlpha);
        CCNode parent = CascadingParent(map);

        parent.Opacity = 128;

        AssertEveryCorner(new CCColor4B(rgb, rgb, rgb, 128), map);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TileMap_UnderAParentThatCascadesItsColor_DrawsTheTint(bool premultipliedAlpha)
    {
        var map = TileMap(premultipliedAlpha);
        CCNode parent = CascadingParent(map);

        parent.Color = Red;

        AssertEveryCorner(new CCColor4B(255, 0, 0, 255), map);
    }

    // With premultiplied alpha the fade scales the tinted colour, whichever comes first.
    [Theory]
    [InlineData(false, false, 255)]
    [InlineData(false, true, 255)]
    [InlineData(true, false, 128)]
    [InlineData(true, true, 128)]
    public void TileMap_UnderAParentThatTintsAndFades_DrawsBoth(bool premultipliedAlpha, bool fadeFirst, byte red)
    {
        var map = TileMap(premultipliedAlpha);
        CCNode parent = CascadingParent(map);

        if (fadeFirst)
        {
            parent.Opacity = 128;
            parent.Color = Red;
        }
        else
        {
            parent.Color = Red;
            parent.Opacity = 128;
        }

        AssertEveryCorner(new CCColor4B(red, 0, 0, 128), map);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TileMap_TakesTheParentsTintOnItsOwnColor(bool premultipliedAlpha)
    {
        var map = TileMap(premultipliedAlpha);
        map.Color = new CCColor3B(255, 255, 0);
        CCNode parent = CascadingParent(map);

        parent.Color = new CCColor3B(0, 255, 255);

        AssertEveryCorner(new CCColor4B(0, 255, 0, 255), map);
    }

    // The quads are recoloured, not built again, so a map released with ReleaseMap, which has
    // nothing left to build them from, still follows its parent.
    [Theory]
    [InlineData(false, 255)]
    [InlineData(true, 128)]
    public void TileMap_ReleasedWithReleaseMap_StillFollowsItsParentsFade(bool premultipliedAlpha, byte rgb)
    {
        var map = TileMap(premultipliedAlpha);
        CCNode parent = CascadingParent(map);
        map.ReleaseMap();

        parent.Opacity = 128;

        AssertEveryCorner(new CCColor4B(rgb, rgb, rgb, 128), map);
    }

    // SetTile builds the tile's quad from the node's displayed colour and opacity, so a tile set
    // under a faded parent is faded like the others.
    [Theory]
    [InlineData(false, 255)]
    [InlineData(true, 128)]
    public void TileMap_TileSetUnderAFadedParent_IsFadedToo(bool premultipliedAlpha, byte rgb)
    {
        var map = TileMap(premultipliedAlpha);
        CCNode parent = CascadingParent(map);
        parent.Opacity = 128;

        map.SetTile(new Color(3, 0, 0), new CCGridSize(0, 0));

        AssertEveryCorner(new CCColor4B(rgb, rgb, rgb, 128), map);
    }

    // The Opacity setter went through the Color setter for a premultiplied texture, which dropped
    // the parent's tint. A sprite keeps it.
    [Fact]
    public void TileMap_OwnOpacitySetUnderATintingParent_KeepsTheTintAsASpriteDoes()
    {
        var map = TileMap(premultipliedAlpha: true);
        var sprite = new CCSprite();
        CCNode parent = CascadingParent(map);
        parent.AddChild(sprite);
        parent.Color = Red;

        map.Opacity = 128;
        sprite.Opacity = 128;

        Assert.Equal(new CCColor4B(128, 0, 0, 128), sprite.Quad.TopLeft.Colors);
        AssertEveryCorner(new CCColor4B(128, 0, 0, 128), map);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TileMap_UnderAParentThatDoesntCascade_KeepsItsColor(bool premultipliedAlpha)
    {
        var map = TileMap(premultipliedAlpha);
        var parent = new CCNode();
        parent.AddChild(map);

        parent.Color = Red;
        parent.Opacity = 128;

        AssertEveryCorner(new CCColor4B(255, 255, 255, 255), map);
    }

    // Setting the node's own colour drops a tint that its parent passed down, as it does for a
    // sprite, and a fade that the parent passes down afterwards doesn't bring the tint back.
    [Fact]
    public void TileMap_OwnColorSetUnderATintingParent_DropsTheTintAsASpriteDoes()
    {
        var map = TileMap(premultipliedAlpha: true);
        var sprite = new CCSprite();
        CCNode parent = CascadingParent(map);
        parent.AddChild(sprite);
        parent.Color = Red;

        map.Color = CCTypes.CCWhite;
        sprite.Color = CCTypes.CCWhite;
        parent.Opacity = 128;

        Assert.Equal(new CCColor4B(128, 128, 128, 128), sprite.Quad.TopLeft.Colors);
        AssertEveryCorner(new CCColor4B(128, 128, 128, 128), map);
    }

    // A menu and its label items cascade both by default, so the label takes the menu's fade and
    // the item's colour.
    [Fact]
    public void LabelAtlas_InAMenuItem_FadesWithTheMenuAndTakesTheItemsColor()
    {
        CCLabelAtlas label = LabelAtlas("0123", premultipliedAlpha: true);
        var item = new CCMenuItemLabel(label);
        var menu = new CCMenu(item);

        menu.Opacity = 128;
        item.Color = new CCColor3B(200, 200, 255);

        // 128 × 200 / 255 is 100.4, and 128 × 255 / 255 is 128.
        AssertEveryCorner(new CCColor4B(100, 100, 128, 128), label);
    }

    // Setting the text builds the quads from the label's displayed colour and opacity, so a counter
    // under a faded parent stays faded as it changes.
    [Theory]
    [InlineData(false, 255)]
    [InlineData(true, 128)]
    public void LabelAtlas_TextSetUnderAFadedParent_IsFadedToo(bool premultipliedAlpha, byte rgb)
    {
        CCLabelAtlas label = LabelAtlas("0", premultipliedAlpha);
        CCNode parent = CascadingParent(label);
        parent.Opacity = 128;

        label.Text = "4242";

        AssertEveryCorner(new CCColor4B(rgb, rgb, rgb, 128), label);
    }

    private static CCTileMapAtlas TileMap(bool premultipliedAlpha) =>
        new CCTileMapAtlasTests.InMemoryTileMap(CCTileMapAtlasTests.TwoTiles(), premultipliedAlpha);

    private static CCNode CascadingParent(CCNode child)
    {
        var parent = new CCNode { CascadeColorEnabled = true, CascadeOpacityEnabled = true };
        parent.AddChild(child);
        return parent;
    }

    // CCLabelAtlas's constructors load the character map from a file and give the texture atlas a
    // vertex buffer, which needs a graphics device. This makes a label with its internal constructor
    // and sets the fields that InitWithString would, for 16×16 characters from '0' on a 160×16
    // texture. Setting the text then builds the quads, as InitWithString does.
    private static CCLabelAtlas LabelAtlas(string text, bool premultipliedAlpha)
    {
        var label = (CCLabelAtlas) Activator.CreateInstance(typeof(CCLabelAtlas), nonPublic: true)!;
        SetField(label, "m_pTextureAtlas", new CCTextureAtlas
        {
            Texture = new CCTexture2D { PixelsWide = 160, PixelsHigh = 16, HasPremultipliedAlpha = premultipliedAlpha },
            m_pQuads = new CCRawList<CCV3F_C4B_T2F_Quad>(8),
        });
        SetField(label, "m_uItemWidth", 16);
        SetField(label, "m_uItemHeight", 16);
        SetField(label, "m_uItemsPerRow", 10);
        SetField(label, "m_uItemsPerColumn", 1);
        SetField(label, "m_cMapStartChar", '0');
        SetField(label, "m_tColorUnmodified", CCTypes.CCWhite);
        SetField(label, "m_bIsOpacityModifyRGB", premultipliedAlpha);
        label.Text = text;
        return label;
    }

    private static void SetField(CCLabelAtlas label, string name, object value)
    {
        FieldInfo field = typeof(CCLabelAtlas).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("CCLabelAtlas has no field " + name + ".");
        field.SetValue(label, value);
    }

    // Checks every corner of every quad the node has built.
    private static void AssertEveryCorner(CCColor4B expected, CCAtlasNode node)
    {
        var colors = new List<CCColor4B>();
        CCRawList<CCV3F_C4B_T2F_Quad> quads = node.TextureAtlas.m_pQuads;
        for (int i = 0; i < quads.Count; i++)
        {
            CCV3F_C4B_T2F_Quad quad = quads[i];
            colors.AddRange([quad.TopLeft.Colors, quad.TopRight.Colors, quad.BottomLeft.Colors, quad.BottomRight.Colors]);
        }
        Assert.NotEmpty(colors);
        Assert.Equal(Enumerable.Repeat(expected, colors.Count), colors);
    }
}
