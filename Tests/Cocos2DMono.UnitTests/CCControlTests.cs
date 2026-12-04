using Cocos2D;
using Xunit;

namespace Cocos2DMono.UnitTests;

// Regression tests for controls without a parent, from the controls' nullable conversion
// (C2D-305), and for removing a control's handlers (C2D-331).
public class CCControlTests
{
    // A control without a parent converted a touch to its parent's space, which threw
    // NullReferenceException.
    [Fact]
    public void IsTouchInside_WithoutAParent_TestsTheTouchInWorldSpace()
    {
        var touch = new CCTouch(1, 50, 50);
        var control = new CCControl();
        control.ContentSize = new CCSize(20, 20);

        control.Position = touch.Location - new CCPoint(10, 10);
        Assert.True(control.IsTouchInside(touch));

        control.Position = touch.Location + new CCPoint(30, 30);
        Assert.False(control.IsTouchInside(touch));
    }

    [Fact]
    public void Slider_IsTouchInside_WithoutAParent_TestsTheTouchInWorldSpace()
    {
        var touch = new CCTouch(1, 50, 50);
        var slider = new CCControlSlider(new CCSprite(), new CCSprite(), new CCSprite());
        slider.ContentSize = new CCSize(20, 20);

        // The slider's anchor point is its centre.
        slider.Position = touch.Location;
        Assert.True(slider.IsTouchInside(touch));

        slider.Position = touch.Location + new CCPoint(30, 30);
        Assert.False(slider.IsTouchInside(touch));
    }

    // RemoveTargetWithActionForControlEvent removed the matching handlers while it enumerated the
    // event's list. Each removal moved the next handler into the removed one's place, and the
    // enumerator moved on without testing it. So of two matching handlers next to each other, the
    // second stayed.
    [Fact]
    public void RemoveTargetWithActionForControlEvent_RemovesAHandlerAddedTwice()
    {
        var control = new CCControl();
        var calls = new List<string>();
        var target = new object();
        var removed = Recorder(calls, "removed");
        var kept = Recorder(calls, "kept");
        control.AddTargetWithActionForControlEvent(target, removed, ValueChanged);
        control.AddTargetWithActionForControlEvent(target, removed, ValueChanged);
        control.AddTargetWithActionForControlEvent(new object(), kept, ValueChanged);

        control.RemoveTargetWithActionForControlEvent(target, removed, ValueChanged);
        control.SendActionsForControlEvents(ValueChanged);

        Assert.Equal(new[] { "kept" }, calls);
    }

    [Fact]
    public void RemoveTargetWithActionForControlEvent_NullAction_RemovesEveryActionOfTheTarget()
    {
        var control = new CCControl();
        var calls = new List<string>();
        var target = new object();
        var kept = Recorder(calls, "kept");
        control.AddTargetWithActionForControlEvent(target, Recorder(calls, "first"), ValueChanged);
        control.AddTargetWithActionForControlEvent(target, Recorder(calls, "second"), ValueChanged);
        control.AddTargetWithActionForControlEvent(new object(), kept, ValueChanged);

        control.RemoveTargetWithActionForControlEvent(target, null, ValueChanged);
        control.SendActionsForControlEvents(ValueChanged);

        Assert.Equal(new[] { "kept" }, calls);
    }

    [Fact]
    public void RemoveTargetWithActionForControlEvent_NullTarget_RemovesTheActionForEveryTarget()
    {
        var control = new CCControl();
        var calls = new List<string>();
        var removed = Recorder(calls, "removed");
        var kept = Recorder(calls, "kept");
        control.AddTargetWithActionForControlEvent(new object(), removed, ValueChanged);
        control.AddTargetWithActionForControlEvent(new object(), removed, ValueChanged);
        control.AddTargetWithActionForControlEvent(new object(), kept, ValueChanged);

        control.RemoveTargetWithActionForControlEvent(null, removed, ValueChanged);
        control.SendActionsForControlEvents(ValueChanged);

        Assert.Equal(new[] { "kept" }, calls);
    }

    private const CCControlEvent ValueChanged = CCControlEvent.ValueChanged;

    // A handler that adds name to calls each time it runs.
    private static Action<object, CCControlEvent> Recorder(List<string> calls, string name) =>
        (_, _) => calls.Add(name);
}
