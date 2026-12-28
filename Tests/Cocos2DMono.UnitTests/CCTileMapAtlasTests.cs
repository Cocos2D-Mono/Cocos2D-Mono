using Cocos2D;
using Microsoft.Xna.Framework;
using Xunit;

namespace Cocos2DMono.UnitTests;

// CCAtlasNode's Color and Opacity setters rebuild a tile map's quads with UpdateAtlasValues.
// CCTileMapAtlas recorded each tile's quad there with Dictionary.Add, so every pass after the one
// that built the map threw ArgumentException for a tile that pass had added (C2D-313). After
// ReleaseMap there was no map left to rebuild them from, so both setters threw
// NullReferenceException (C2D-391).
public class CCTileMapAtlasTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Color_SetAfterTheMapIsBuilt_TintsEveryTile(bool premultipliedAlpha)
    {
        var map = new InMemoryTileMap(TwoTiles(), premultipliedAlpha);

        map.Color = new CCColor3B(255, 0, 0);

        Assert.Equal(EveryCorner(new CCColor4B(255, 0, 0, 255)), CornerColors(map));
    }

    [Theory]
    [InlineData(false, 255)]
    [InlineData(true, 128)] // with premultiplied alpha, the opacity scales the colour too
    public void Opacity_SetAfterTheMapIsBuilt_FadesEveryTile(bool premultipliedAlpha, byte rgb)
    {
        var map = new InMemoryTileMap(TwoTiles(), premultipliedAlpha);

        map.Opacity = 128;

        Assert.Equal(EveryCorner(new CCColor4B(rgb, rgb, rgb, 128)), CornerColors(map));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Color_SetAfterReleaseMap_TintsEveryTile(bool premultipliedAlpha)
    {
        var map = new InMemoryTileMap(TwoTiles(), premultipliedAlpha);
        map.ReleaseMap();

        map.Color = new CCColor3B(255, 0, 0);

        Assert.Equal(EveryCorner(new CCColor4B(255, 0, 0, 255)), CornerColors(map));
    }

    [Theory]
    [InlineData(false, 255)]
    [InlineData(true, 128)]
    public void Opacity_SetAfterReleaseMap_FadesEveryTile(bool premultipliedAlpha, byte rgb)
    {
        var map = new InMemoryTileMap(TwoTiles(), premultipliedAlpha);
        map.ReleaseMap();

        map.Opacity = 128;

        Assert.Equal(EveryCorner(new CCColor4B(rgb, rgb, rgb, 128)), CornerColors(map));
    }

    // A released map's quads still show the map as it was released, so only their colour changes:
    // each tile keeps its place and its picture.
    [Fact]
    public void ColorAndOpacity_SetAfterReleaseMap_KeepEachTilesPlaceAndPicture()
    {
        var map = new InMemoryTileMap(TwoTiles(), premultipliedAlpha: true);
        List<(CCVertex3F Place, CCTex2F Picture)> before = CornerPlacesAndPictures(map);
        map.ReleaseMap();

        map.Color = new CCColor3B(255, 0, 0);
        map.Opacity = 128;

        Assert.Equal(before, CornerPlacesAndPictures(map));
        Assert.Null(map.TGAInfo); // and the map stays released
    }

    // A 2×1 map with both tiles set. A tile's red channel is its index in the tile texture, and 0
    // means no tile.
    internal static CCImageTGA TwoTiles() => new()
    {
        width = 2,
        height = 1,
        imageData = [new Color(1, 0, 0), new Color(2, 0, 0)],
    };

    // The colour of each corner of each tile's quad: two tiles with four corners each.
    private static IEnumerable<CCColor4B> EveryCorner(CCColor4B color) => Enumerable.Repeat(color, 8);

    private static List<CCColor4B> CornerColors(CCTileMapAtlas map)
    {
        var colors = new List<CCColor4B>();
        CCRawList<CCV3F_C4B_T2F_Quad> quads = map.TextureAtlas.m_pQuads;
        for (int i = 0; i < quads.Count; i++)
        {
            CCV3F_C4B_T2F_Quad quad = quads[i];
            colors.AddRange([quad.TopLeft.Colors, quad.TopRight.Colors, quad.BottomLeft.Colors, quad.BottomRight.Colors]);
        }
        return colors;
    }

    private static List<(CCVertex3F Place, CCTex2F Picture)> CornerPlacesAndPictures(CCTileMapAtlas map)
    {
        var corners = new List<(CCVertex3F, CCTex2F)>();
        CCRawList<CCV3F_C4B_T2F_Quad> quads = map.TextureAtlas.m_pQuads;
        for (int i = 0; i < quads.Count; i++)
        {
            CCV3F_C4B_T2F_Quad quad = quads[i];
            foreach (CCV3F_C4B_T2F corner in new[] { quad.TopLeft, quad.TopRight, quad.BottomLeft, quad.BottomRight })
            {
                corners.Add((corner.Vertices, corner.TexCoords));
            }
        }
        return corners;
    }

    // Stands in for a map made with CCTileMapAtlas.Create, which loads the map and the tile texture
    // from files and gives the texture atlas a vertex buffer, which needs a graphics device. This
    // sets the fields that Create's initialisation would, for 16×16 tiles on a 64×64 texture. Then
    // it builds the quads with UpdateAtlasValues, as InitWithTileFile does.
    internal sealed class InMemoryTileMap : CCTileMapAtlas
    {
        public InMemoryTileMap(CCImageTGA map, bool premultipliedAlpha)
        {
            TGAInfo = map;
            m_nItemsToRender = map.imageData.Count(tile => tile.R != 0);

            m_uItemWidth = 16;
            m_uItemHeight = 16;
            m_uItemsPerRow = 4;
            m_uItemsPerColumn = 4;
            m_tColorUnmodified = CCTypes.CCWhite;
            m_bIsOpacityModifyRGB = premultipliedAlpha;
            m_pTextureAtlas = new CCTextureAtlas
            {
                Texture = new CCTexture2D { PixelsWide = 64, PixelsHigh = 64, HasPremultipliedAlpha = premultipliedAlpha },
                m_pQuads = new CCRawList<CCV3F_C4B_T2F_Quad>(m_nItemsToRender),
            };
            m_uQuadsToDraw = m_nItemsToRender;

            m_pPosToAtlasIndex = new Dictionary<CCGridSize, int>();
            UpdateAtlasValues();
        }
    }
}
