using MotorMaster;
using Xunit;

namespace MotorMaster.Tests;

public class RepairCalculatorTests
{
    [Fact]
    public void Calculate_ReturnsLaborPlusParts()
    {
        // Arrange
        decimal hours = 2.5m, rate = 1800m, parts = 3500m;
        // Act
        var result = RepairCalculator.Calculate(hours, rate, parts);
        // Assert
        Assert.Equal(8000m, result);
    }

    [Fact]
    public void Calculate_RejectsNegativeValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RepairCalculator.Calculate(-1m, 1000m));
    }

    [Theory]
    [InlineData("Срочный", "Красный")]
    [InlineData("Повышенный", "Оранжевый")]
    [InlineData("Обычный", "Зелёный")]
    public void GetPriorityColorName_ReturnsExpectedColor(string priority, string expected)
    {
        Assert.Equal(expected, RepairCalculator.GetPriorityColorName(priority));
    }
}
