using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
namespace Cocos2D;

	public delegate void CCTextFieldTTFDelegate(object sender, ref string text, ref bool canceled);

public class CCTextFieldTTF : CCLabelTTF, ICCTargetedTouchDelegate
{
    private IAsyncResult? _guideShowHandle;
    private string _editTitle = "Input";
    private string _editDescription = "Please provide input";
    private bool _readOnly = false;
    private bool _autoEdit;
    private bool _touchHandled;

    public event CCTextFieldTTFDelegate? BeginEditing;
    public event CCTextFieldTTFDelegate? EndEditing;

    private bool beginKeyboardEditing = false;
#if DESKTOPGL
    private const char BackspaceCharacter = (char)8;
    private const char DeleteCharacter = (char)127;

    // What was typed since the last frame, in order: the characters that the game window's
    // TextInput event delivered, with the keyboard layout, Shift and key repeat applied.
    private readonly System.Text.StringBuilder _typedText = new();
    private GameWindow? _textInputWindow;
#else
    private bool canEdit = false;
#endif

    public bool ReadOnly
    {
        get { return _readOnly; }
        set
        {
            _readOnly = value;
            
            if (!value)
            {
                EndEdit();
            }
            
            CheckTouchState();
        }
    }

    public string EditTitle
    {
        get { return _editTitle; }
        set { _editTitle = value; }
    }

    public string EditDescription
    {
        get { return _editDescription; }
        set { _editDescription = value; }
    }

    public bool AutoEdit
    {
        get { return _autoEdit; }
        set
        {
            _autoEdit = value;
            CheckTouchState();
        }
    }

    public CCTextFieldTTF(string text, string fontName, float fontSize) :
        this(text, fontName, fontSize, CCSize.Zero, CCTextAlignment.Center,
             CCVerticalTextAlignment.Top)
    {
    }

    public CCTextFieldTTF(string text, string fontName, float fontSize, CCSize dimensions,
                          CCTextAlignment hAlignment) :
                              this(text, fontName, fontSize, dimensions, hAlignment, CCVerticalTextAlignment.Top)
    {
    }

    public CCTextFieldTTF(string text, string fontName, float fontSize, CCSize dimensions,
                          CCTextAlignment hAlignment,
                          CCVerticalTextAlignment vAlignment)
    {
        InitWithString(text, fontName, fontSize, dimensions, hAlignment, vAlignment);

#if DESKTOPGL
        ScheduleUpdate();
#endif
    }

    public void Edit()
    {
        Edit(_editTitle, _editDescription);
    }

    public void Edit(string title, string defaultText)
    {
        if (!_readOnly)
        {
            var canceled = false;
            var text = Text;

            DoBeginEditing(ref text, ref canceled);

            if (!canceled)
            {
#if (ANDROID && ANDROID31_0_OR_GREATER) || __IOS__ || WINDOWS

                Task.Run(async () =>
                {
#if __IOS__
                    // On iOS, Mac Catalyst and tvOS, MonoGame's KeyboardInput.Show uses UIAlertView,
                    // which UIKit refuses in an app that uses the scene life cycle.
                    var newText = await CCKeyboardDialog.Show(title, defaultText);
#else
                    var newText = await Microsoft.Xna.Framework.Input.KeyboardInput.Show(title, defaultText);
#endif

                    if (newText != null && Text != newText)
                    {
                        canceled = false;

                        // This runs on a thread-pool thread, and the scheduler isn't thread-safe, so
                        // ScheduleOnce goes through the scheduler's queue, which calls it on the game
                        // thread. The selector is still this node's, so it waits while the node is
                        // paused, and Cleanup removes it. A node already cleaned up by then gets no
                        // selector: one scheduled on a node that isn't running starts paused, so it
                        // would never run, and the scheduler would keep the node alive.
                        Scheduler.RunOnNextTick(() =>
                        {
                            if (IsCleanedUp)
                            {
                                return;
                            }

                            ScheduleOnce(
                                time =>
                                {
                                    DoEndEditing(ref newText, ref canceled);

                                    if (!canceled)
                                    {
                                        Text = newText;
                                    }
                                }, 0);
                        });
                    }
                });
#else
                beginKeyboardEditing = true;
#if DESKTOPGL
                // In case there was no game window yet when the field entered the scene.
                if (m_bRunning)
                {
                    StartTextInput();
                }
#endif
#endif
            }
        }

    }

    protected virtual void DoBeginEditing(ref string newText, ref bool canceled)
    {
        if (BeginEditing != null)
        {
            BeginEditing(this, ref newText, ref canceled);
        }
    }

    protected virtual void DoEndEditing(ref string newText, ref bool canceled)
    {
        if (EndEditing != null)
        {
            EndEditing(this, ref newText, ref canceled);
        }
    }

    public void EndEdit()
    {
        if (_guideShowHandle != null)
			{
				//Guide.EndShowKeyboardInput(_guideShowHandle);
            _guideShowHandle = null;
        }

#if DESKTOPGL
        beginKeyboardEditing = false;
        _typedText.Clear();
#endif
    }

    private void CheckTouchState()
    {
        if (m_bRunning)
        {
            if (!_touchHandled && !_readOnly && _autoEdit)
            {
                CCDirector.SharedDirector.TouchDispatcher.AddTargetedDelegate(this, 0, true);
                _touchHandled = true;
            }
            else if (_touchHandled && (_readOnly || !_autoEdit))
            {
                CCDirector.SharedDirector.TouchDispatcher.RemoveDelegate(this);
                _touchHandled = false;
            }
        }
        else
        {
            if (!m_bRunning && _touchHandled)
            {
                CCDirector.SharedDirector.TouchDispatcher.RemoveDelegate(this);
                _touchHandled = false;
            }
        }
    }

    public override void OnEnter()
    {
        base.OnEnter();
        CheckTouchState();
#if DESKTOPGL
        StartTextInput();
#endif
    }

    public override void OnExit()
    {
        base.OnExit();
        CheckTouchState();
#if DESKTOPGL
        StopTextInput();
#endif
    }

#if DESKTOPGL
    // The field listens to the game window's TextInput event only while it's in a running scene,
    // so the window doesn't keep a field alive after it leaves the scene. CCDrawManager has the
    // game if InitializeDisplay ran, or if a CCGameView hosts the engine; otherwise it's
    // CCApplication's.
    private void StartTextInput()
    {
        if (_textInputWindow != null)
        {
            return;
        }

        var window = (CCDrawManager.m_Game ?? CCApplication.SharedApplication?.Game)?.Window;
        if (window == null)
        {
            if (beginKeyboardEditing)
            {
                CCLog.Log("CCTextFieldTTF: there's no game window to take typed text from, so the field can't be typed into.");
            }

            return;
        }

        window.TextInput += OnTextInput;
        _textInputWindow = window;
    }

    private void StopTextInput()
    {
        if (_textInputWindow != null)
        {
            _textInputWindow.TextInput -= OnTextInput;
            _textInputWindow = null;
        }

        _typedText.Clear();
    }

    // MonoGame raises TextInput on the game thread, before the frame's Update: once for each
    // character typed, and for control characters such as Backspace, Delete, Enter and Tab.
    private void OnTextInput(object? sender, TextInputEventArgs e)
    {
        if (beginKeyboardEditing)
        {
            _typedText.Append(e.Character);
        }
    }

    // The font that the label draws its text with. CCTexture2D.InitWithString loads it the same way.
    private Microsoft.Xna.Framework.Graphics.SpriteFont? FontForTypedText()
    {
        try
        {
            return CCSpriteFontCache.SharedInstance.TryLoadFont(FontName, FontSize, out _);
        }
        catch (InvalidOperationException)
        {
            // There's no content manager to load it with, as in the unit tests.
            return null;
        }
    }

    // If the font has no glyph for a character, and no default character to draw in its place,
    // the label can't draw any text that holds it, and goes on showing the text it had before.
    // So the field leaves such a character out. Without a font the label draws no text at all,
    // so the field takes every character.
    private static bool CanDraw(Microsoft.Xna.Framework.Graphics.SpriteFont? font, char character)
    {
        return font == null || font.DefaultCharacter.HasValue || font.Characters.Contains(character);
    }
#endif

    public override bool TouchBegan(CCTouch pTouch)
    {
        var pos = ConvertTouchToNodeSpace(pTouch);
        if (pos.X >= 0 && pos.X < ContentSize.Width && pos.Y >= 0 && pos.Y <= ContentSize.Height)
        {
            return true;
        }
#if DESKTOPGL
        EndEdit();
#endif
        return false;
    }

    public override void TouchMoved(CCTouch pTouch)
    {
        //nothing
    }

    public override void TouchEnded(CCTouch pTouch)
    {
        var pos = ConvertTouchToNodeSpace(pTouch);
        if (pos.X >= 0 && pos.X < ContentSize.Width && pos.Y >= 0 && pos.Y <= ContentSize.Height)
        {
            Edit();
        }
    }

    public override void TouchCancelled(CCTouch pTouch)
    {
        //nothing
    }

    public override void Update(float dt)
    {
        if (beginKeyboardEditing)
        {
            HandleKeyboardInput();
        }
        base.Update(dt);
    }

#if !DESKTOPGL
    private Keys[] IgnoredKeys = new Keys[] { 
        Keys.RightShift, Keys.LeftShift, Keys.CapsLock, Keys.Enter, Keys.End, Keys.OemClear,
        Keys.Attn, Keys.Left, Keys.Right, Keys.Apps, Keys.BrowserBack, Keys.BrowserFavorites, Keys.BrowserHome,
        Keys.BrowserForward, Keys.BrowserRefresh, Keys.BrowserSearch, Keys.BrowserStop, Keys.ChatPadGreen,
        Keys.ChatPadOrange, Keys.Crsel, Keys.D0, Keys.D1, Keys.D2, Keys.D5, Keys.D3, Keys.D4, Keys.D6,
        Keys.D7, Keys.D8, Keys.D9, Keys.Down, Keys.EraseEof, Keys.Escape, Keys.Execute, Keys.F1, Keys.F2,
        Keys.Exsel, Keys.F3, Keys.F10, Keys.F11, Keys.F12, Keys.F13, Keys.F14, Keys.F15, Keys.F16, Keys.F17,
        Keys.F18, Keys.F19, Keys.F20, Keys.F21, Keys.F22, Keys.F23, Keys.F24, Keys.F4, Keys.F5, Keys.F6, Keys.F7, Keys.F8, Keys.F9,
        Keys.Help, Keys.Home, Keys.ImeConvert, Keys.ImeNoConvert, Keys.Kana, Keys.Kanji, Keys.LaunchApplication1, Keys.LaunchApplication2,
        Keys.LaunchMail, Keys.LeftAlt, Keys.LeftControl, Keys.LeftWindows, Keys.MediaNextTrack, Keys.MediaPlayPause, Keys.MediaStop,
        Keys.MediaPreviousTrack, Keys.None, Keys.NumLock, Keys.OemCopy, Keys.OemEnlW, Keys.Pa1, Keys.PageDown, Keys.PageUp, Keys.Pause, Keys.Print,
        Keys.Play, Keys.PrintScreen, Keys.RightAlt, Keys.RightControl, Keys.ProcessKey, Keys.RightWindows, Keys.Scroll, Keys.Select, Keys.SelectMedia,
        Keys.Sleep, Keys.Tab, Keys.Up, Keys.VolumeDown, Keys.VolumeUp, Keys.VolumeMute, Keys.Zoom
    };
    private Keys[] AlteredKeys = new Keys[] { 
        Keys.OemComma, Keys.OemSemicolon, Keys.OemQuestion, 
        Keys.OemBackslash, Keys.OemCloseBrackets, Keys.OemPlus,
        Keys.OemMinus, Keys.OemPeriod, Keys.OemOpenBrackets, Keys.OemPipe,
        Keys.OemQuotes, Keys.OemTilde
    };
#endif

    /// <summary>
    /// Applies the keyboard input since the last frame to <see cref="CCLabelTTF.Text"/>. The
    /// field's <see cref="Update(float)"/> calls it once a frame while the field is being edited.
    /// </summary>
    /// <remarks>
    /// On DesktopGL the input is what the game window's <c>TextInput</c> event delivered, in the
    /// order it was typed. Backspace and Delete remove the last character, since the field has
    /// no cursor, and Enter, Tab, Escape and the other control characters change nothing. A
    /// character that the label's font has no glyph for is left out, since the label couldn't
    /// draw its text with it. On other platforms the field shows the system's keyboard dialog
    /// instead, and doesn't call this method.
    /// </remarks>
    public void HandleKeyboardInput()
    {
#if DESKTOPGL
        if (_typedText.Length == 0)
        {
            return;
        }

        var text = Text;
        var font = FontForTypedText();
        for (var i = 0; i < _typedText.Length; i++)
        {
            var character = _typedText[i];
            if (character == BackspaceCharacter || character == DeleteCharacter)
            {
                // An empty field has nothing to delete. A character outside the Basic
                // Multilingual Plane, such as an emoji, takes two chars, so remove both.
                if (text.Length > 0)
                {
                    var length = text.Length > 1 && char.IsSurrogatePair(text[text.Length - 2], text[text.Length - 1]) ? 2 : 1;
                    text = text.Substring(0, text.Length - length);
                }
            }
            else if (!char.IsControl(character) && CanDraw(font, character))
            {
                text += character;
            }
        }

        _typedText.Clear();
        Text = text;
#else
        // KeyboardState is a struct, so there's always one. Before any input, no keys are pressed.
        var currentKeyboardState = CCInputState.Instance.CurrentKeyboardStates.FirstOrDefault();
        var pressedKeyCount = currentKeyboardState.GetPressedKeyCount();
        if (pressedKeyCount > 0 && canEdit)
        {
            var pressedKeys = currentKeyboardState.GetPressedKeys();
            var isHoldingShift = pressedKeys.Any(p => p == Keys.LeftShift || p == Keys.RightShift);

            pressedKeys.ToList().ForEach(p =>
            {
                if (p == Keys.Back || p == Keys.Delete)
                {
                    // An empty field has nothing to delete. The key still counts as taken, as
                    // any key does, so in later frames the field takes no key until every key
                    // is released.
                    if (Text.Length > 0)
                    {
                        Text = Text.Substring(0, Text.Length - 1);
                    }
                    canEdit = false;
                    return;
                }

                var keyChar = (char)p;

                if (IgnoredKeys.Any(ignoredKey => p == ignoredKey))
                {
                    return;
                }

                if (AlteredKeys.Any(alteredKey => p == alteredKey))
                {
                    var alteredKeyToAdd = "";
                    switch(p)
                    {
                        case Keys.OemComma:
                            alteredKeyToAdd = ",";
                            if (isHoldingShift)
                            {
                                alteredKeyToAdd = "<";
                            }
                            break;
                        case Keys.OemSemicolon:
                            alteredKeyToAdd = ";";
                            if (isHoldingShift)
                            {
                                alteredKeyToAdd = ":";
                            }
                            break;
                        case Keys.OemQuestion:
                            alteredKeyToAdd = "/";
                            if (isHoldingShift)
                            {
                                alteredKeyToAdd = "?";
                            }
                            break;
                        case Keys.OemBackslash:
                        case Keys.OemPipe:
                            alteredKeyToAdd = "\\";
                            if (isHoldingShift)
                            {
                                alteredKeyToAdd = "|";
                            }
                            break;
                        case Keys.OemCloseBrackets:
                            alteredKeyToAdd = "]";
                            if (isHoldingShift)
                            {
                                alteredKeyToAdd = "}";
                            }
                            break;
                        case Keys.OemPlus:
                            alteredKeyToAdd = "=";
                            if (isHoldingShift)
                            {
                                alteredKeyToAdd = "+";
                            }
                            break;
                        case Keys.OemMinus:
                            alteredKeyToAdd = "-";
                            if (isHoldingShift)
                            {
                                alteredKeyToAdd = "_";
                            }
                            break;
                        case Keys.OemPeriod:
                            alteredKeyToAdd = ".";
                            if (isHoldingShift)
                            {
                                alteredKeyToAdd = ">";
                            }
                            break;
                        case Keys.OemOpenBrackets:
                            alteredKeyToAdd = "[";
                            if (isHoldingShift)
                            {
                                alteredKeyToAdd = "{";
                            }
                            break;
                        case Keys.OemQuotes:
                            alteredKeyToAdd = "'";
                            if (isHoldingShift)
                            {
                                alteredKeyToAdd = "\"";
                            }
                            break;
                        case Keys.OemTilde:
                            alteredKeyToAdd = "`";
                            if (isHoldingShift)
                            {
                                alteredKeyToAdd = "~";
                            }
                            break;
                    }

                    Text += alteredKeyToAdd;
                    canEdit = false;
                    return;
                }

                var keyToAdd = keyChar.ToString().ToLower();
                if (currentKeyboardState.CapsLock)
                {
                    keyToAdd = keyToAdd.ToUpper();
                    if (isHoldingShift)
                    {
                        keyToAdd = keyToAdd.ToLower();
                    }
                } else if (isHoldingShift)
                {
                    keyToAdd = keyToAdd.ToUpper();
                }

                Text += keyToAdd;
                canEdit = false;
            });

        } 
        else if (pressedKeyCount == 0 || (pressedKeyCount == 1 && (currentKeyboardState.IsKeyDown(Keys.LeftShift) || currentKeyboardState.IsKeyDown(Keys.RightShift))))
        {
            canEdit = true;
        }
#endif
    }
}