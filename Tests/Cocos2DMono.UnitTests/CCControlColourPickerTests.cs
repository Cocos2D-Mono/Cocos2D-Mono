using Cocos2D;
using Xunit;

namespace Cocos2DMono.UnitTests;

// A regression test for CCControlColourPicker's constructor (C2D-333). CCLayer's constructor runs
// Init, which builds the picker, and the picker's own constructor ran it again, so every picker
// had two sprite sheets and two pairs of pickers. Building a real picker needs its sprite sheet,
// which these tests can't load, so this test counts the Init calls instead.
public class CCControlColourPickerTests
{
    private sealed class InitCountingPicker : CCControlColourPicker
    {
        public int InitCalls { get; private set; }

        public override bool Init()
        {
            InitCalls++;
            return true;
        }
    }

    [Fact]
    public void Constructor_RunsInitOnce()
    {
        var picker = new InitCountingPicker();

        Assert.Equal(1, picker.InitCalls);
    }
}
