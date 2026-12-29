using Cocos2D;
using Xunit;

namespace Cocos2DMono.UnitTests;

// Regression tests for the stepper's size (C2D-399). Its width was the minus sprite's width plus
// the plus sprite's height, a plus sprite taller than the minus sprite hung below it, and scaled
// sprites were placed by their unscaled size. The stepper takes only the touches inside its box,
// so unless the plus sprite was square and neither was scaled, the box didn't match the buttons.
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

    // Each row: the minus sprite's scale across and up, the plus sprite's, then the stepper's size.
    // Both sprites are 41 x 32 points, as in the test app.
    public static TheoryData<float, float, float, float, float, float> ScaledSizes => new()
    {
        { 2, 2, 2, 2, 164, 64 },            // twice the size: the buttons overlapped
        { 0.5f, 0.5f, 0.5f, 0.5f, 41, 16 }, // half the size, as for high-resolution art: a gap
        { 2, 0.5f, 2, 0.5f, 164, 16 },      // stretched: the buttons overlapped
        { 1, 1, 0.5f, 0.5f, 61.5f, 32 },    // only the plus sprite scaled: a gap after "-"
        { -1, 1, 1, 1, 82, 32 },            // a mirrored minus sprite, drawn at its full size
    };

    [Theory]
    [MemberData(nameof(ScaledSizes))]
    public void ContentSize_UsesTheSizeTheSpritesAreDrawnAt(
        float minusScaleX, float minusScaleY, float plusScaleX, float plusScaleY, float width, float height)
    {
        var stepper = ScaledStepper(minusScaleX, minusScaleY, plusScaleX, plusScaleY);

        Assert.Equal(new CCSize(width, height), stepper.ContentSize);
    }

    [Theory]
    [MemberData(nameof(ScaledSizes))]
    public void ScaledButtons_SitSideBySide_FillingTheBox(
        float minusScaleX, float minusScaleY, float plusScaleX, float plusScaleY, float width, float height)
    {
        var stepper = ScaledStepper(minusScaleX, minusScaleY, plusScaleX, plusScaleY);
        CCRect minus = stepper.MinusSprite.BoundingBox;
        CCRect plus = stepper.PlusSprite.BoundingBox;
        CCRect buttons = minus.Union(plus);

        Assert.Equal(minus.MaxX, plus.MinX, 3);
        Assert.Equal((0f, 0f, width, height), (buttons.MinX, buttons.MinY, buttons.MaxX, buttons.MaxY));
    }

    // Taps near the corners and in the middle of each button, as it's drawn, step that way, and
    // taps just past the buttons' right and top edges do nothing.
    [Theory]
    [MemberData(nameof(ScaledSizes))]
    public void Taps_StepOnlyOnTheScaledButtons(
        float minusScaleX, float minusScaleY, float plusScaleX, float plusScaleY, float width, float height)
    {
        var stepper = ScaledStepper(minusScaleX, minusScaleY, plusScaleX, plusScaleY);
        CCRect minus = stepper.MinusSprite.BoundingBox;
        CCRect plus = stepper.PlusSprite.BoundingBox;

        foreach (float across in new[] { 0.1f, 0.5f, 0.9f })
        {
            foreach (float up in new[] { 0.1f, 0.5f, 0.9f })
            {
                Assert.Equal(49f, ValueAfterTap(stepper, At(minus, across, up)));
                Assert.Equal(51f, ValueAfterTap(stepper, At(plus, across, up)));
            }
        }
        Assert.Equal(50f, ValueAfterTap(stepper, new CCPoint(width + 1, height / 2)));
        Assert.Equal(50f, ValueAfterTap(stepper, new CCPoint(width / 2, height + 1)));
    }

    // A game can scale a button sprite after making the stepper, as with a CCScaleTo pulse when
    // it's pressed. The buttons stay where they were laid out, so the split between them has to
    // stay too: it moved with the minus sprite's scale, and taps near it stepped the wrong way.
    [Theory]
    [InlineData(1.25f)]
    [InlineData(0.75f)]
    public void Taps_SplitWhereTheButtonsWereLaidOut_WhenTheMinusSpriteIsScaledLater(float scale)
    {
        var stepper = Stepper(41, 32, 41, 32);
        stepper.MinusSprite.Scale = scale;

        // A tenth, half and nine tenths of the way across each half of the stepper.
        foreach (float across in new[] { 0.1f, 0.5f, 0.9f })
        {
            Assert.Equal(49f, ValueAfterTap(stepper, new CCPoint(41 * across, 16)));
            Assert.Equal(51f, ValueAfterTap(stepper, new CCPoint(41 + 41 * across, 16)));
        }
    }

    // While a touch is held, the button it will step with is darkened, which used the same split.
    // The points are on the minus and the plus button as they're drawn, at either scale.
    [Theory]
    [InlineData(1.25f)]
    [InlineData(0.75f)]
    public void Press_DarkensTheButtonUnderIt_WhenTheMinusSpriteIsScaledLater(float scale)
    {
        var stepper = Stepper(41, 32, 41, 32);
        stepper.MinusSprite.Scale = scale;

        Assert.Equal((true, false), DarkenedWhilePressed(stepper, new CCPoint(35, 16)));
        Assert.Equal((false, true), DarkenedWhilePressed(stepper, new CCPoint(47, 16)));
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

    // The same, from the test app's 41 x 32 point sprites drawn at the given scales.
    private static CCControlStepper ScaledStepper(float minusScaleX, float minusScaleY, float plusScaleX, float plusScaleY)
    {
        var minus = new CCSprite { ContentSize = new CCSize(41, 32), ScaleX = minusScaleX, ScaleY = minusScaleY };
        var plus = new CCSprite { ContentSize = new CCSize(41, 32), ScaleX = plusScaleX, ScaleY = plusScaleY };
        var stepper = new CCControlStepper(minus, plus);
        stepper.Value = 50;
        return stepper;
    }

    // The point a given share of the way across and up a rectangle.
    private static CCPoint At(CCRect rect, float across, float up)
    {
        return new CCPoint(rect.MinX + rect.Size.Width * across, rect.MinY + rect.Size.Height * up);
    }

    // Taps the stepper at a point in its own space, at value 50, and returns its value afterwards.
    private static float ValueAfterTap(CCControlStepper stepper, CCPoint point)
    {
        stepper.Value = 50;
        Tap(stepper, point.X, point.Y);
        return stepper.Value;
    }

    // Taps the stepper at a point in its own space. As the touch dispatcher does, it ends the touch
    // only if the stepper claims it when it begins.
    private static void Tap(CCControlStepper stepper, float x, float y)
    {
        CCTouch touch = Touch(stepper, x, y);
        if (stepper.TouchBegan(touch))
        {
            stepper.TouchEnded(touch);
        }
    }

    // Begins a touch at a point in the stepper's own space, at value 50, and returns whether the
    // minus and the plus button are darkened while it's held, then ends the touch.
    private static (bool Minus, bool Plus) DarkenedWhilePressed(CCControlStepper stepper, CCPoint point)
    {
        stepper.Value = 50;
        CCTouch touch = Touch(stepper, point.X, point.Y);
        Assert.True(stepper.TouchBegan(touch));
        var darkened = (stepper.MinusSprite.Color.Equals(CCTypes.CCGray),
                        stepper.PlusSprite.Color.Equals(CCTypes.CCGray));
        stepper.TouchEnded(touch);
        return darkened;
    }

    // A touch at a point in the stepper's own space.
    private static CCTouch Touch(CCControlStepper stepper, float x, float y)
    {
        CCPoint world = stepper.ConvertToWorldSpace(new CCPoint(x, y));
        // A touch's point has y down from the top of the window, and Location turns it round.
        return new CCTouch(1, world.X, CCDirector.SharedDirector.WinSize.Height - world.Y);
    }
}
