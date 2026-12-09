using System;
using System.Collections.Generic;

namespace Cocos2D;

public class CCMenuItemToggle : CCMenuItem
{
    // Empty, not null, for a toggle made with the parameterless constructor, so AddSubItem works on it.
    public List<CCMenuItem> m_pSubItems = new List<CCMenuItem>();
    private int _selectedIndex=-1;

    public CCMenuItemToggle()
    {
        InitWithTarget(null);
    }

    public CCMenuItemToggle(Action<CCMenuItem>? selector, params CCMenuItem[] items)
    {
        InitWithTarget(selector, items);
    }

    public int SelectedIndex
    {
        get { return _selectedIndex; }
        set
        {
            if (value != _selectedIndex && m_pSubItems.Count > 0)
            {
                _selectedIndex = value;
                var currentItem = (CCMenuItem?) GetChildByTag(kCurrentItem);
                if (currentItem != null)
                {
                    currentItem.Visible = false;
                    currentItem.Tag = CCNode.kCCNodeTagInvalid;
                }
                CCMenuItem item = m_pSubItems[_selectedIndex];
                if (item.Parent != this)
                {
                    // It was added straight to SubItems, so it isn't a child yet.
                    AdoptSubItems();
                }
                item.Visible = true;
                item.Tag = kCurrentItem;
            }
        }
    }

    public List<CCMenuItem> SubItems
    {
        get { return m_pSubItems; }
        set { m_pSubItems = value; }
    }

    public override bool Enabled
    {
        get { return base.Enabled; }
        set
        {
            base.Enabled = value;
            foreach (CCMenuItem item in m_pSubItems)
            {
                item.Enabled = value;
            }
        }
    }

    public bool InitWithTarget(Action<CCMenuItem>? selector, CCMenuItem[] items)
    {
        base.InitWithTarget(selector);
        CascadeColorEnabled = true;
        CascadeOpacityEnabled = true;
        m_pSubItems = new List<CCMenuItem>();
        float w = float.MinValue;
        float h = float.MinValue;
        foreach (CCMenuItem item in items)
        {
            m_pSubItems.Add(item);
            AddChild(item, 0);
            item.Visible = false;
            if (w < item.ContentSize.Width)
            {
                w = item.ContentSize.Width;
            }
            if (h < item.ContentSize.Height)
            {
                h = item.ContentSize.Height;
            }
            item.AnchorPoint = CCPoint.AnchorMiddle;
        }
        ContentSize = new CCSize(w, h);
        foreach (CCMenuItem item in items)
        {
            item.Position = ContentSize.Center;
        }
        _selectedIndex = int.MaxValue;
        SelectedIndex = 0;
        return true;
    }

    public static CCMenuItemToggle Create(CCMenuItem item)
    {
        var pRet = new CCMenuItemToggle();
        pRet.InitWithItem(item);
        return pRet;
    }

    public bool InitWithItem(CCMenuItem item)
    {
        base.InitWithTarget(null);
        m_pSubItems = new List<CCMenuItem>();
        m_pSubItems.Add(item);
        _selectedIndex = int.MaxValue;
        ContentSize = item.ContentSize;
        AddChild(item, 0);
        item.Visible = true;
        // Laid out as InitWithTarget lays out its items, so the state is drawn over the toggle.
        item.AnchorPoint = CCPoint.AnchorMiddle;
        item.Position = ContentSize.Center;
        SelectedIndex = 0;

        CascadeColorEnabled = true;
        CascadeOpacityEnabled = true;

        return true;
    }

    public void AddSubItem(CCMenuItem item)
    {
        // An item that's already this toggle's child, added with AddChild or listed twice, joins
        // the list as it is.
        if (item.Parent != null && item.Parent != this)
        {
            // Making it this toggle's child too would leave it in two nodes' children.
            throw new ArgumentException("The item is another node's child, so it can't be a state of the toggle.", nameof(item));
        }
        m_pSubItems.Add(item);
        AdoptSubItems();
        if (!HasSelection)
        {
            // A toggle made with no items has no state selected. Show the first, as a toggle made
            // with its items does, so that a menu's taps have a state to work on.
            SelectedIndex = 0;
        }
    }

    // Whether SelectedIndex names a sub-item. Until a state is selected it's -1, or int.MaxValue
    // for a toggle made with no items.
    private bool HasSelection => _selectedIndex >= 0 && _selectedIndex < m_pSubItems.Count;

    // Makes each sub-item that has no parent a hidden child of this toggle, anchored in the middle,
    // as InitWithTarget does with its items, and grows the toggle to fit it. Items reach the list
    // without becoming children through AddSubItem, or when they're added straight to SubItems.
    // One that's another node's child stays there.
    private void AdoptSubItems()
    {
        // A toggle made with no items starts with a content size of float.MinValue.
        var oldSize = new CCSize(Math.Max(ContentSize.Width, 0), Math.Max(ContentSize.Height, 0));
        CCSize size = oldSize;
        var adopted = new HashSet<CCMenuItem>();
        foreach (CCMenuItem item in m_pSubItems)
        {
            if (item.Parent != null)
            {
                continue;
            }
            AddChild(item, 0);
            item.Visible = false;
            item.AnchorPoint = CCPoint.AnchorMiddle;
            size.Width = Math.Max(size.Width, item.ContentSize.Width);
            size.Height = Math.Max(size.Height, item.ContentSize.Height);
            adopted.Add(item);
        }
        if (adopted.Count == 0)
        {
            return;
        }
        ContentSize = size;
        // Growing moves the toggle's centre. Its other states move with it, so each keeps its
        // place relative to the centre, and the new ones go in the centre.
        var shift = new CCPoint((size.Width - oldSize.Width) / 2, (size.Height - oldSize.Height) / 2);
        var placed = new HashSet<CCMenuItem>();
        foreach (CCMenuItem item in m_pSubItems)
        {
            // Skip another node's child, and an item listed twice.
            if (item.Parent != this || !placed.Add(item))
            {
                continue;
            }
            item.Position = adopted.Contains(item) ? size.Center : item.Position + shift;
        }
    }

    public CCMenuItem SelectedItem
    {
        get { return m_pSubItems[_selectedIndex]; }
    }

    public override void Activate()
    {
        // update index
        if (m_bIsEnabled)
        {
            // With no state selected, go to the first. Adding 1 to the int.MaxValue that a toggle
            // made with no items starts with would wrap round to a negative index.
            bool hasNext = HasSelection && _selectedIndex < m_pSubItems.Count - 1;
            SelectedIndex = hasNext ? _selectedIndex + 1 : 0;
        }
        base.Activate();
    }

    /// <summary>
    /// Set this to true if you want to zoom-in/out on the button image like the CCMenuItemLabel works.
    /// </summary>
    public bool ZoomBehaviorOnTouch { get; set; }
    private float _originalScale = 0f;

    public override void Selected()
    {
        base.Selected();
        // A menu calls this on touch-down or a game pad press, which can come before any state is
        // selected.
        if (!HasSelection)
        {
            return;
        }
        m_pSubItems[_selectedIndex].Selected();
        if (ZoomBehaviorOnTouch)
        {
            CCAction? action = m_pSubItems[_selectedIndex].GetAction(unchecked((int)kZoomActionTag));
            if (action != null)
            {
                StopAction(action);
            }
            else
            {
                _originalScale = Scale;
            }

            CCAction zoomAction = new CCScaleTo(0.1f, _originalScale * 1.2f);
            zoomAction.Tag = unchecked((int)kZoomActionTag);
            m_pSubItems[_selectedIndex].RunAction(zoomAction);
        }
    }

    public override void Unselected()
    {
        base.Unselected();
        if (!HasSelection)
        {
            return;
        }
        m_pSubItems[_selectedIndex].Unselected();
        if (ZoomBehaviorOnTouch)
        {
            m_pSubItems[_selectedIndex].StopAction(unchecked((int)kZoomActionTag));
            CCAction zoomAction = new CCScaleTo(0.1f, _originalScale);
            zoomAction.Tag = unchecked((int)kZoomActionTag);
            m_pSubItems[_selectedIndex].RunAction(zoomAction);
        }
    }
}