using System;
using GdUnit4;
using Ouranos.Foundry.Core.Attributes;
using Shouldly;

namespace Ouranos.Foundry.Tests.Core.Attributes;

[TestSuite]
public class RequiresPassesValidatorTests
{
    private class PassA;

    [RequiresPasses(typeof(PassA))]
    private class PassB;

    private sealed class DerivedA : PassA;

    private sealed class DerivedB : PassB;

    [RequiresPasses(typeof(DerivedA))]
    private sealed class RequiresDerivedA;

    private sealed class PassC;

    [RequiresPasses(typeof(PassC))]
    private sealed class DerivedBRequiringC : PassB;

    [TestCase]
    public void FindViolations_WhenDependencyRunsFirst_ReturnsEmpty()
    {
        // Arrange
        Type[] order = [typeof(PassA), typeof(PassB)];

        // Act
        var violations = RequiresPassesValidator.FindViolations(order);

        // Assert
        violations.ShouldBeEmpty();
    }

    [TestCase]
    public void FindViolations_WhenDependencyRunsLater_ReturnsViolation()
    {
        // Arrange
        Type[] order = [typeof(PassB), typeof(PassA)];

        // Act
        var violations = RequiresPassesValidator.FindViolations(order);

        // Assert
        violations.Count.ShouldBe(1);
        violations[0].ShouldContain("PassB requires PassA");
    }

    [TestCase]
    public void FindViolations_WhenDependencyMissing_ReturnsViolation()
    {
        // Arrange
        Type[] order = [typeof(PassB)];

        // Act
        var violations = RequiresPassesValidator.FindViolations(order);

        // Assert
        violations.Count.ShouldBe(1);
    }

    [TestCase]
    public void FindViolations_WhenSubclassOfDependencyRunsFirst_ReturnsEmpty()
    {
        // Arrange
        Type[] order = [typeof(DerivedA), typeof(PassB)];

        // Act
        var violations = RequiresPassesValidator.FindViolations(order);

        // Assert
        violations.ShouldBeEmpty();
    }

    [TestCase]
    public void FindViolations_WhenOnlyTheBaseOfDependencyRunsFirst_ReturnsViolation()
    {
        // Arrange
        Type[] order = [typeof(PassA), typeof(RequiresDerivedA)];

        // Act
        var violations = RequiresPassesValidator.FindViolations(order);

        // Assert
        violations.Count.ShouldBe(1);
        violations[0].ShouldContain("RequiresDerivedA requires DerivedA");
    }

    [TestCase]
    public void FindViolations_WhenSubclassRunsWithoutBaseDependency_ReturnsViolation()
    {
        // Arrange
        Type[] order = [typeof(DerivedB)];

        // Act
        var violations = RequiresPassesValidator.FindViolations(order);

        // Assert
        violations.Count.ShouldBe(1);
        violations[0].ShouldContain("DerivedB requires PassA");
    }

    [TestCase]
    public void FindViolations_WhenSubclassAddsADependency_ChecksBothItsOwnAndItsBases()
    {
        // Arrange
        Type[] missingBoth = [typeof(DerivedBRequiringC)];
        Type[] satisfied = [typeof(PassC), typeof(PassA), typeof(DerivedBRequiringC)];

        // Act
        var violations = RequiresPassesValidator.FindViolations(missingBoth);

        // Assert
        violations.Count.ShouldBe(2);
        RequiresPassesValidator.FindViolations(satisfied).ShouldBeEmpty();
    }
}
