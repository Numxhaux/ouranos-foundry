using GdUnit4;
using Ouranos.Foundry.Features.DebugTools.Utils;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.DebugTools;

[TestSuite]
public class DebugFontTests
{
    [TestCase]
    public void AutoSize_FollowsTheViewportHeightWithinItsLimits()
    {
        // Act & Assert
        DebugFont.AutoSize(180).ShouldBe(DebugFont.MinAutoSize);
        DebugFont.AutoSize(360).ShouldBe(8);
        DebugFont.AutoSize(540).ShouldBe(12);
        DebugFont.AutoSize(720).ShouldBe(DebugFont.MaxAutoSize);
        DebugFont.AutoSize(2160).ShouldBe(DebugFont.MaxAutoSize);
    }
}
