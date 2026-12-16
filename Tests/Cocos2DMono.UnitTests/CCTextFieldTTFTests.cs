using System.Reflection;
using Cocos2D;
using Microsoft.Xna.Framework;
using Xunit;

namespace Cocos2DMono.UnitTests;

// Regression test for C2D-222: CCTextFieldTTF.CheckTouchState must clear the internal
// "registered" flag when it unregisters from the TouchDispatcher, so a field that goes
// editable -> readOnly can re-register when it becomes editable again. Registration is
// observed through the public TouchDispatcher.FindHandler (non-null == registered).
public class CCTextFieldTTFTests : System.IDisposable
{
    private const char Backspace = (char)8;
    private const char Tab = (char)9;
    private const char Enter = (char)13;
    private const char Escape = (char)27;

    private CCTextFieldTTF? _field;

    [Fact]
    public void ReadOnlyToggle_ReRegistersTouchHandler()
    {
        var dispatcher = CCDirector.SharedDirector.TouchDispatcher;
        var field = new CCTextFieldTTF("hi", "arial", 12) { AutoEdit = true };
        _field = field; // tracked for teardown

        field.OnEnter();                                     // running + AutoEdit -> registers
        Assert.NotNull(dispatcher.FindHandler(field));

        field.ReadOnly = true;                               // unregisters
        Assert.Null(dispatcher.FindHandler(field));

        field.ReadOnly = false;                              // must re-register (the C2D-222 bug: it did not)
        Assert.NotNull(dispatcher.FindHandler(field));
    }

    // C2D-390: on DesktopGL the field takes what's typed from the game window's TextInput event.
    // It used to turn the code of each key held down into a character itself, which was right
    // only for letters and space on a US layout: it ignored the digit keys, typed letters for the
    // numeric keypad, lost a key pressed while another was held, and took the keys pressed in one
    // frame in key-code order. A unit test has no game window, so these tests hand the event's
    // characters to the field's handler, as MonoGame would.
    [Fact]
    public void TypedCharacters_AreAddedAsTyped_InOrder()
    {
        var field = NewEditingField("");

        // TextInput delivers characters with Shift and the keyboard layout applied: digits,
        // punctuation, the numeric keypad's '*' and an accented letter come through as typed.
        // A unit test has no fonts, so the field takes every character. In a game it leaves out
        // one that its font can't draw.
        var typed = "ba1!*" + (char)0xE9;
        Type(field, typed);
        Assert.Equal(typed, field.Text);

        Type(field, "z");        // a later frame
        Assert.Equal(typed + "z", field.Text);
    }

    // Backspace is 8 and Delete is 127. The field has no cursor, so both remove the last
    // character. C2D-348: in an empty field, they threw ArgumentOutOfRangeException.
    [Theory]
    [InlineData(8)]
    [InlineData(127)]
    public void Deleting_RemovesTheLastCharacter_EachTime(int code)
    {
        var key = (char)code;
        var field = NewEditingField("hi");

        Type(field, key.ToString());
        Assert.Equal("h", field.Text);

        // A held key repeats. Each repeat removes one more character, until there are none.
        Type(field, new string(key, 3));
        Assert.Equal("", field.Text);
    }

    [Fact]
    public void DeletingAndTyping_InOneFrame_KeepTheirOrder()
    {
        var field = NewEditingField("hi");

        Type(field, Backspace + "a");
        Assert.Equal("ha", field.Text);

        Type(field, "b" + Backspace);
        Assert.Equal("ha", field.Text);
    }

    [Fact]
    public void Deleting_RemovesAWholeSurrogatePair()
    {
        var field = NewEditingField("a" + char.ConvertFromUtf32(0x1F600));

        Type(field, Backspace.ToString());
        Assert.Equal("a", field.Text);
    }

    [Fact]
    public void OtherControlCharacters_ChangeNothing()
    {
        var field = NewEditingField("hi");

        // Enter, Tab and Escape, and U+0086, a control character that SDL sends for a rare key.
        Type(field, new string([Enter, Tab, Escape, (char)0x86]));
        Assert.Equal("hi", field.Text);
    }

    [Fact]
    public void CharactersTypedWhileNotEditing_AreDropped()
    {
        var field = new CCTextFieldTTF("hi", "arial", 12);
        _field = field; // tracked for teardown

        Type(field, "a");        // before editing starts
        field.Edit();
        Type(field);             // the next frame
        Assert.Equal("hi", field.Text);

        // Typed in the frame in which editing ends, so not applied yet: not kept for the next edit.
        Deliver(field, "b");
        field.EndEdit();
        field.Edit();
        Type(field);
        Assert.Equal("hi", field.Text);
    }

    private CCTextFieldTTF NewEditingField(string text)
    {
        var field = new CCTextFieldTTF(text, "arial", 12);
        _field = field; // tracked for teardown
        field.Edit();   // on DesktopGL, the field now takes what's typed
        return field;
    }

    // One frame of the game loop in which the given characters were typed, in order.
    private static void Type(CCTextFieldTTF field, string typed = "")
    {
        Deliver(field, typed);
        field.Update(0f);
    }

    // MonoGame raises the window's TextInput event once for each character, before the frame's
    // Update. The handler is private, and this project has no InternalsVisibleTo, so the test
    // calls it through reflection.
    private static void Deliver(CCTextFieldTTF field, string typed)
    {
        MethodInfo handler = typeof(CCTextFieldTTF).GetMethod("OnTextInput", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new System.InvalidOperationException("CCTextFieldTTF has no TextInput handler");
        foreach (var character in typed)
        {
            handler.Invoke(field, [null, new TextInputEventArgs(character)]);
        }
    }

    public void Dispose()
    {
        // CCTextFieldTTF registers with the shared TouchDispatcher and, under DESKTOPGL,
        // schedules an Update on the shared scheduler. OnExit unregisters the touch delegate
        // (CheckTouchState runs with m_bRunning == false); Cleanup unschedules the update
        // (UnscheduleAllForTarget). Together they keep the shared singletons clean for later tests.
        if (_field != null)
        {
            _field.OnExit();
            _field.Cleanup();
            _field = null;
        }
    }
}
