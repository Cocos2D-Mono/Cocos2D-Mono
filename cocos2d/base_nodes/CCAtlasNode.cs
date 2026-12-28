
using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Cocos2D;

public class CCAtlasNode : CCNode, ICCTextureProtocol
{
    protected bool m_bIsOpacityModifyRGB;

    protected CCTextureAtlas m_pTextureAtlas;
    protected CCBlendFunc m_tBlendFunc;

    protected CCColor3B m_tColorUnmodified;
    protected int m_uItemHeight;
    protected int m_uItemWidth;
    protected int m_uItemsPerColumn;
    protected int m_uItemsPerRow;

    // color uniform
    protected int m_nUniformColor;

    // quads to draw
    protected int m_uQuadsToDraw;

    // This varible is only used for CCLabelAtlas FPS display. So plz don't modify its value.
    protected bool m_bIgnoreContentScaleFactor;

    // The colour that a parent with colour cascading on last passed to this node. It's kept so that
    // the premultiplied colour can be worked out again when the displayed opacity changes (C2D-392).
    private CCColor3B _parentColor = CCTypes.CCWhite;

    public CCTextureAtlas TextureAtlas
    {
        get { return m_pTextureAtlas; }
        set { m_pTextureAtlas = value; }
    }

    public int QuadsToDraw
    {
        get { return m_uQuadsToDraw; }
        set { m_uQuadsToDraw = value; }
    }

		public bool IsAntialiased
		{
			get { return Texture.IsAntialiased; }

			set { Texture.IsAntialiased = value; }
		}

    #region ICCRGBAProtocol Members

    public override bool IsOpacityModifyRGB
    {
        get { return m_bIsOpacityModifyRGB; }
        set
        {
            CCColor3B oldColor = Color;
            m_bIsOpacityModifyRGB = value;
            Color = oldColor;
        }
    }

    public override byte Opacity
    {
        get { return base.Opacity; }
        set
        {
            base.Opacity = value;

            // special opacity for premultiplied textures. This keeps a tint that a parent passed
            // down, as sprites do. Setting Color here dropped it (C2D-392).
            if (m_bIsOpacityModifyRGB)
            {
                UpdatePremultipliedColor();
            }
            UpdateAtlasValues();
        }
    }

    public override CCColor3B Color
    {
        get
        {
            if (m_bIsOpacityModifyRGB)
            {
                return m_tColorUnmodified;
            }
            return base.Color;
        }
        set
        {
            m_tColorUnmodified = value;

            // The node's own colour replaces a tint that its parent passed down, as it does for
            // sprites. If the node cascades its colour, base.Color passes the parent's colour in again.
            _parentColor = CCTypes.CCWhite;
            base.Color = m_bIsOpacityModifyRGB ? Premultiplied(value) : value;
            UpdateAtlasValues();
        }
    }

    // A parent that cascades its colour or opacity passes it on through these. The node bakes its
    // colour and opacity into its quads, so it recolours them. Without that it went on drawing its
    // own colour (C2D-392).
    public override void UpdateDisplayedColor(CCColor3B parentColor)
    {
        _parentColor = parentColor;
        base.UpdateDisplayedColor(parentColor);
        UpdateQuadColors();
    }

    public override void UpdateDisplayedOpacity(byte parentOpacity)
    {
        base.UpdateDisplayedOpacity(parentOpacity);
        if (m_bIsOpacityModifyRGB)
        {
            UpdatePremultipliedColor();
        }
        UpdateQuadColors();
    }

    // The colour scaled by the displayed opacity, for a texture with premultiplied alpha.
    private CCColor3B Premultiplied(CCColor3B color)
    {
        return new CCColor3B(
            (byte) (color.R * _displayedOpacity / 255),
            (byte) (color.G * _displayedOpacity / 255),
            (byte) (color.B * _displayedOpacity / 255));
    }

    // Works the colour out again after the displayed opacity changes: the node's own colour scaled
    // by the new opacity, then tinted by its parent's colour, as base.UpdateDisplayedColor tints it.
    private void UpdatePremultipliedColor()
    {
        _realColor = Premultiplied(m_tColorUnmodified);
        _displayedColor.R = (byte) (_realColor.R * _parentColor.R / 255.0f);
        _displayedColor.G = (byte) (_realColor.G * _parentColor.G / 255.0f);
        _displayedColor.B = (byte) (_realColor.B * _parentColor.B / 255.0f);
    }

    // Writes the displayed colour and opacity into the quads, as UpdateAtlasValues does, without
    // building them again: a tile map released with ReleaseMap has nothing left to build them from,
    // and a fade does this every frame. CCTileMapAtlas also uses it for a released map's own Color
    // and Opacity (C2D-391).
    private protected void UpdateQuadColors()
    {
        var color = new CCColor4B(_displayedColor.R, _displayedColor.G, _displayedColor.B, _displayedOpacity);
        CCRawList<CCV3F_C4B_T2F_Quad> quads = m_pTextureAtlas.m_pQuads;
        CCV3F_C4B_T2F_Quad[] elements = quads.Elements;
        for (int i = 0, count = quads.count; i < count; i++)
        {
            elements[i].TopLeft.Colors = color;
            elements[i].TopRight.Colors = color;
            elements[i].BottomLeft.Colors = color;
            elements[i].BottomRight.Colors = color;
        }
        m_pTextureAtlas.Dirty = true;
    }

    private void UpdateOpacityModifyRgb()
    {
        m_bIsOpacityModifyRGB = m_pTextureAtlas.Texture.HasPremultipliedAlpha;
    }

    #endregion

    #region ICCTextureProtocol Members

    public CCBlendFunc BlendFunc
    {
        get { return m_tBlendFunc; }
        set { m_tBlendFunc = value; }
    }

    public virtual CCTexture2D Texture
    {
        get { return m_pTextureAtlas.Texture; }
        set
        {
            m_pTextureAtlas.Texture = value;
            UpdateBlendFunc();
            UpdateOpacityModifyRgb();
        }
    }

    private void UpdateBlendFunc()
    {
        if (!m_pTextureAtlas.Texture.HasPremultipliedAlpha)
        {
            m_tBlendFunc = CCBlendFunc.NonPremultiplied;
        }
    }

    #endregion

    internal CCAtlasNode()
    {
        // Subclasses using this constructor (CCLabelAtlas, CCTileMapAtlas) call
        // InitWithTileFile or InitWithTexture straight after construction, which set it.
        m_pTextureAtlas = null!;
    }

    public CCAtlasNode(string tile, int tileWidth, int tileHeight, int itemsToRender)
    {
        InitWithTileFile(tile, tileWidth, tileHeight, itemsToRender);
    }

    public CCAtlasNode(CCTexture2D texture, int tileWidth, int tileHeight, int itemsToRender)
    {
        InitWithTexture(texture, tileWidth, tileHeight, itemsToRender);
    }

    [MemberNotNull(nameof(m_pTextureAtlas))]
    public bool InitWithTileFile(string tile, int tileWidth, int tileHeight, int itemsToRender)
    {
        Debug.Assert(tile != null, "title should not be null");
        var texture = CCTextureCache.SharedTextureCache.AddImage(tile)
            ?? throw new ArgumentException("The texture '" + tile + "' couldn't be loaded.", nameof(tile));
        return InitWithTexture(texture, tileWidth, tileHeight, itemsToRender);
    }

    [MemberNotNull(nameof(m_pTextureAtlas))]
    public bool InitWithTexture(CCTexture2D texture, int tileWidth, int tileHeight, int itemsToRender)
    {
        m_uItemWidth = tileWidth;
        m_uItemHeight = tileHeight;

        m_tColorUnmodified = CCTypes.CCWhite;
        m_bIsOpacityModifyRGB = true;

        m_tBlendFunc = CCBlendFunc.AlphaBlend; 

        m_pTextureAtlas = new CCTextureAtlas();
        m_pTextureAtlas.InitWithTexture(texture, itemsToRender);

        UpdateBlendFunc();
        UpdateOpacityModifyRgb();

        CalculateMaxItems();

        m_uQuadsToDraw = itemsToRender;

        return true;
    }

    private void CalculateMaxItems()
    {
        CCSize s = m_pTextureAtlas.Texture.ContentSize;

        if (m_bIgnoreContentScaleFactor)
        {
            s = m_pTextureAtlas.Texture.ContentSizeInPixels;
        }

        m_uItemsPerColumn = (int) (s.Height / m_uItemHeight);
        m_uItemsPerRow = (int) (s.Width / m_uItemWidth);
    }

    public virtual void UpdateAtlasValues()
    {
        Debug.Assert(false, "CCAtlasNode:Abstract updateAtlasValue not overridden");
    }

    public override void Draw()
    {
        CCDrawManager.BlendFunc(m_tBlendFunc);

        m_pTextureAtlas.DrawNumberOfQuads(m_uQuadsToDraw, 0);
    }

    public void SetIgnoreContentScaleFactor(bool bIgnoreContentScaleFactor)
    {
        m_bIgnoreContentScaleFactor = bIgnoreContentScaleFactor;
    }
}