using System.Reflection;
using Cocos2D;
using Xunit;

namespace Cocos2DMono.UnitTests;

// A regression test for CCControlUtils.CCRectUnion (C2D-334). CCControlUtils is internal, and this
// project has no InternalsVisibleTo, so the test calls the method through reflection.
public class CCControlUtilsTests
{
    private static CCRect RectUnion(CCRect first, CCRect second)
    {
        MethodInfo method = typeof(CCControl).Assembly
            .GetType("Cocos2D.CCControlUtils", throwOnError: true)!
            .GetMethod("CCRectUnion", BindingFlags.Public | BindingFlags.Static)!;
        return (CCRect)method.Invoke(null, [first, second])!;
    }

    // The union's origin took the largest x as its y, so the first row's came out at (10, 35).
    [Theory]
    [InlineData(10f, 20f, 5f, 5f, 30f, 40f, 5f, 5f, 10f, 20f, 25f, 25f)]
    [InlineData(30f, 40f, 5f, 5f, 10f, 20f, 5f, 5f, 10f, 20f, 25f, 25f)]
    [InlineData(-10f, -5f, 20f, 10f, 0f, 0f, 5f, 30f, -10f, -5f, 20f, 35f)]
    public void CCRectUnion_ReturnsTheSmallestRectThatHoldsBoth(
        float x1, float y1, float w1, float h1,
        float x2, float y2, float w2, float h2,
        float x, float y, float width, float height)
    {
        CCRect union = RectUnion(new CCRect(x1, y1, w1, h1), new CCRect(x2, y2, w2, h2));

        Assert.Equal(new CCRect(x, y, width, height), union);
    }
}
