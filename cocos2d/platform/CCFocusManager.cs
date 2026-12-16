using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Cocos2D;

public delegate void CCFocusChangeDelegate(ICCFocusable? prev, ICCFocusable current);

public class CCFocusManager
{
    public event CCFocusChangeDelegate? OnFocusChanged;

    /// <summary>
    /// The list of nodes that can receive focus
    /// </summary>
    private LinkedList<ICCFocusable> _FocusList = new LinkedList<ICCFocusable>();
    /// <summary>
    /// The current node with focus
    /// </summary>
    private LinkedListNode<ICCFocusable>? _Current = null;

    /// <summary>
    /// Removes the given item. If it has the focus, it loses it, and no item has the focus until
    /// the focus moves again or an item with the focus is added.
    /// </summary>
    /// <param name="f"></param>
    public void Remove(ICCFocusable f)
    {
        if (!_FocusList.Remove(f))
        {
            return;
        }
        if (_Current != null && _Current.List != _FocusList)
        {
            _Current = null;
        }
        if (f.HasFocus)
        {
            f.HasFocus = false;
        }
    }

    /// <summary>
    /// Adds the given item to the end of the list. If it has the focus, it becomes the item with
    /// the focus, unless an item in the list has the focus already: then the given item loses it.
    /// </summary>
    /// <param name="f"></param>
    public void Add(ICCFocusable f)
    {
        LinkedListNode<ICCFocusable>? focused = FocusedNode();
        LinkedListNode<ICCFocusable> i = _FocusList.AddLast(f);
        if (f.HasFocus)
        {
            if (focused == null)
            {
                _Current = i;
            }
            else
            {
                f.HasFocus = false;
            }
        }
    }

    // The node of the item with the focus. The manager's record of it can fall behind, because an
    // item can be given the focus directly, as CCMenu.HasFocus gives it to the menu's first item,
    // or lose it. So the record counts only while its item is in the list and has the focus.
    // Otherwise it's the first item in the list whose HasFocus is true, if there is one. When more
    // than one item has the focus, the record wins while its item still has it.
    private LinkedListNode<ICCFocusable>? FocusedNode()
    {
        if (_Current != null && _Current.List == _FocusList && _Current.Value.HasFocus)
        {
            return _Current;
        }
        for (LinkedListNode<ICCFocusable>? node = _FocusList.First; node != null; node = node.Next)
        {
            if (node.Value.HasFocus)
            {
                return node;
            }
        }
        return null;
    }

    /// <summary>
    /// When true, the d-pad on each game pad moves the focus: left and up to the previous item,
    /// and right and down to the next. A press moves it once, and holding the button moves it
    /// again every <see cref="MenuScrollDelay"/> milliseconds. False by default.
    /// </summary>
    public bool Enabled
    {
        get
        {
            return _enabled;
        }
        set
        {
            if (!value)
            {
                // A button that's down when the manager is enabled again counts as a new press,
                // even if its pad sends no update in between. Setting true doesn't clear the
                // holds, because a game may set it on every frame.
                Array.Clear(_dPadHolds);
            }
            _enabled = value;
        }
    }

    private bool _enabled;

    /// <summary>
    /// Moves the focus to the next item that can receive focus, going round to the first item
    /// after the last. It starts from <see cref="ItemWithFocus"/>, so from an item given the focus
    /// directly too. With no item focused, the first item that can receive focus gets it. When no
    /// other item can receive focus, the focus stays where it is.
    /// </summary>
    public void FocusNextItem()
    {
        MoveFocus(forward: true);
    }

    /// <summary>
    /// Moves the focus to the previous item that can receive focus, going round to the last item
    /// before the first. It starts from <see cref="ItemWithFocus"/>, so from an item given the
    /// focus directly too. With no item focused, the last item that can receive focus gets it.
    /// When no other item can receive focus, the focus stays where it is.
    /// </summary>
    public void FocusPreviousItem()
    {
        MoveFocus(forward: false);
    }

    private void MoveFocus(bool forward)
    {
        LinkedListNode<ICCFocusable>? focused = FocusedNode();
        LinkedListNode<ICCFocusable>? item = FindItemToFocus(focused, forward);
        if (item == null)
        {
            // No item can receive focus, the focused one included. The focused item, if there
            // is one, keeps the focus anyway, because OnFocusChanged has no way to say that no
            // item has it.
            _Current = focused;
            return;
        }
        ICCFocusable? lostItem = focused?.Value;
        _Current = item;
        if (lostItem != null)
        {
            lostItem.HasFocus = false;
        }
        item.Value.HasFocus = true;
        OnFocusChanged?.Invoke(lostItem, item.Value);
    }

    /// <summary>
    /// Returns the nearest item after the focused one, or before it, that can receive focus. The
    /// search goes round to the other end of the list, and the focused item itself comes last, so
    /// it keeps the focus when no other item can take it. Returns null when no item can receive
    /// focus.
    /// </summary>
    private LinkedListNode<ICCFocusable>? FindItemToFocus(LinkedListNode<ICCFocusable>? focused, bool forward)
    {
        LinkedListNode<ICCFocusable>? node = focused;
        for (int i = 0; i < _FocusList.Count; i++)
        {
            node = forward ? (node?.Next ?? _FocusList.First) : (node?.Previous ?? _FocusList.Last);
            if (node != null && node.Value.CanReceiveFocus)
            {
                return node;
            }
        }
        return null;
    }

    /// <summary>
    /// Returns the item with the focus: the one the manager last gave it to, or, if that item has
    /// lost it or was removed, the first item in the list whose <see cref="ICCFocusable.HasFocus"/>
    /// is true, as when an item is given the focus directly. Null when no item in the list has it.
    /// </summary>
    /// <remarks>
    /// Focus given directly counts only while the item the manager last gave the focus to doesn't
    /// have it. If a second menu is given the focus while an item of the first still has it, both
    /// items have the focus, and this returns the first menu's item. Take the focus from that item
    /// first to move it to the second menu.
    /// </remarks>
    public ICCFocusable? ItemWithFocus
    {
        get
        {
            return FocusedNode()?.Value;
        }
    }


    /// <summary>
    /// While a d-pad button is held, the time in milliseconds from one move of the focus to the
    /// next. The press itself moves the focus at once. 250 by default.
    /// </summary>
    public static float MenuScrollDelay = 250f;

    // The d-pad hold of each player's game pad, indexed by PlayerIndex.
    private readonly DPadHold[] _dPadHolds = new DPadHold[4];

    private struct DPadHold
    {
        // The direction the d-pad was held in at the pad's last update: -1 for the previous
        // item, 1 for the next, and 0 for neither.
        public int Direction;
        // The game time when this hold last moved the focus.
        public TimeSpan TimeOfLastMove;
    }

    #region Singleton

    private CCFocusManager()
    {
        // GamePad focus management is only available when using CCApplication
        // CCGameView handles input differently
        if (CCApplication.SharedApplication != null)
        {
            CCApplication.SharedApplication.GamePadDPadUpdate += new CCGamePadDPadDelegate(SharedApplication_GamePadDPadUpdate);
        }
    }

    private void SharedApplication_GamePadDPadUpdate(CCGamePadButtonStatus leftButton, CCGamePadButtonStatus upButton, CCGamePadButtonStatus rightButton, CCGamePadButtonStatus downButton, Microsoft.Xna.Framework.PlayerIndex player)
    {
        // CCApplication raises this from its Update, after it keeps that frame's game time. The
        // game's time is steadier than the wall clock, which can be set back.
        TimeSpan time = CCApplication.SharedApplication?.GameTime?.TotalGameTime ?? TimeSpan.Zero;
        UpdateDPad(leftButton, upButton, rightButton, downButton, player, time);
    }

    /// <summary>
    /// Moves the focus for one update of a player's d-pad, at the given game time. CCApplication
    /// reports every button that the pad has on each update, as pressed or released.
    /// </summary>
    private void UpdateDPad(CCGamePadButtonStatus leftButton, CCGamePadButtonStatus upButton, CCGamePadButtonStatus rightButton, CCGamePadButtonStatus downButton, Microsoft.Xna.Framework.PlayerIndex player, TimeSpan time)
    {
        if (!Enabled)
        {
            return;
        }
        ref DPadHold hold = ref _dPadHolds[(int)player];
        bool previous = leftButton == CCGamePadButtonStatus.Pressed || upButton == CCGamePadButtonStatus.Pressed;
        bool next = rightButton == CCGamePadButtonStatus.Pressed || downButton == CCGamePadButtonStatus.Pressed;
        // Buttons for both directions at once, such as up and right on a diagonal, don't say
        // which way to go, so the focus doesn't move.
        int direction = previous == next ? 0 : (next ? 1 : -1);
        if (direction == 0)
        {
            hold.Direction = 0;
            return;
        }
        // A new press moves the focus at once. A button held since the last update moves it again
        // once MenuScrollDelay has passed since its last move.
        if (direction == hold.Direction && (time - hold.TimeOfLastMove).TotalMilliseconds < MenuScrollDelay)
        {
            return;
        }
        hold.Direction = direction;
        hold.TimeOfLastMove = time;
        if (direction > 0)
        {
            FocusNextItem();
        }
        else
        {
            FocusPreviousItem();
        }
    }

    private static CCFocusManager _Instance = new CCFocusManager();

    public static CCFocusManager Instance
    {
        get
        {
            return (_Instance);
        }
    }
    #endregion
}
