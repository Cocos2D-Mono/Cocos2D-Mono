using Cocos2D;
using Xunit;

namespace Cocos2DMono.UnitTests;

// Regression tests for the stepper's size (C2D-399). Its width was the minus sprite's width plus
// the plus sprite's height, and a plus sprite taller than the minus sprite hung below it. The
// stepper takes only the touches inside its box, so unless the plus sprite was square, the box
// didn't match the buttons.
public class CCControlStepperTests
{
    // Each row: the minus sprite's width and height, the plus sprite's, then the stepper's size.
    public static TheoryData<float, float, float, float, float, float> Sizes => new()
    {
        { 41, 32, 41, 32, 82, 32 }, // the test app's sprites: 73 points wide before
        { 30, 40, 30, 40, 60, 40 }, // taller than they're wide: 70 points wide before
        { 40, 40, 40, 30, 80, 40 }, // a taller minus sprite: 70 points wide before
        { 40, 30, 40, 40, 80, 40 }, // a taller plus sprite, which hung 5 points below the box
        { 32, 32, 32, 32, 64, 32 }, // square sprites of the same height, which were right
    };

    [Theory]
    [MemberData(nameof(Sizes))]
    public void ContentSize_IsBothButtonsWideAndTheTallerOneHigh(
        float minusWidth, float minusHeight, float plusWidth, float plusHeight, float width, float height)
    {
        var stepper = Stepper(minusWidth, minusHeight, plusWidth, plusHeight);

        Assert.Equal(new CCSize(width, height), stepper.ContentSize);
    }

    // The stepper's anchor point is its centre, and its buttons are laid out from its bottom left
    // corner. So they have to fill its box, both to take their touches and to be drawn centred on
    // its position. The test app's buttons ran 9 points past the box, 4.5 points right of centre.
    [Theory]
    [MemberData(nameof(Sizes))]
    public void Buttons_FillTheBox_CentredOnThePosition(
        float minusWidth, float minusHeight, float plusWidth, float plusHeight, float width, float height)
    {
        var stepper = Stepper(minusWidth, minusHeight, plusWidth, plusHeight);
        stepper.Position = new CCPoint(100, 50);

        CCRect buttons = stepper.MinusSprite.BoundingBox.Union(stepper.PlusSprite.BoundingBox);
        CCPoint middle = stepper.ConvertToWorldSpace(buttons.Center);

        Assert.Equal((0f, 0f, width, height), (buttons.MinX, buttons.MinY, buttons.MaxX, buttons.MaxY));
        Assert.Equal(100f, middle.X, 3);
        Assert.Equal(50f, middle.Y, 3);
    }

    [Theory]
    [InlineData(61)] // the middle of "+"
    [InlineData(78)] // 4 points from its right edge, past the old box
    [InlineData(81)]
    public void Tap_OnThePlusButton_StepsUp(float x)
    {
        var stepper = Stepper(41, 32, 41, 32);

        Tap(stepper, x, 16);

        Assert.Equal(51f, stepper.Value);
    }

    [Fact]
    public void Tap_OnTheMinusButton_StepsDown()
    {
        var stepper = Stepper(41, 32, 41, 32);

        Tap(stepper, 20, 16);

        Assert.Equal(49f, stepper.Value);
    }

    // With sprites taller than they're wide, the box ran 10 points past "+", and a tap there
    // stepped up.
    [Theory]
    [InlineData(65)]
    [InlineData(69)]
    public void Tap_RightOfThePlusButton_DoesNothing(float x)
    {
        var stepper = Stepper(30, 40, 30, 40);

        Tap(stepper, x, 20);

        Assert.Equal(50f, stepper.Value);
    }

    // A plus sprite taller than the minus sprite hung 5 points below the box, so a tap on its
    // bottom did nothing.
    [Fact]
    public void Tap_OnTheBottomOfATallerPlusButton_StepsUp()
    {
        var stepper = Stepper(40, 30, 40, 40);
        CCRect plus = stepper.PlusSprite.BoundingBox;

        Tap(stepper, plus.MidX, plus.MinY + 2);

        Assert.Equal(51f, stepper.Value);
    }

    // A stepper made from two sprites with no texture, at value 50, so that both buttons step.
    private static CCControlStepper Stepper(float minusWidth, float minusHeight, float plusWidth, float plusHeight)
    {
        var minus = new CCSprite { ContentSize = new CCSize(minusWidth, minusHeight) };
        var plus = new CCSprite { ContentSize = new CCSize(plusWidth, plusHeight) };
        var stepper = new CCControlStepper(minus, plus);
        stepper.Value = 50;
        return stepper;
    }

    // Taps the stepper at a point in its own space. As the touch dispatcher does, it ends the touch
    // only if the stepper claims it when it begins.
    private static void Tap(CCControlStepper stepper, float x, float y)
    {
        CCPoint world = stepper.ConvertToWorldSpace(new CCPoint(x, y));
        // A touch's point has y down from the top of the window, and Location turns it round.
        var touch = new CCTouch(1, world.X, CCDirector.SharedDirector.WinSize.Height - world.Y);
        if (stepper.TouchBegan(touch))
        {
            stepper.TouchEnded(touch);
        }
    }
}
