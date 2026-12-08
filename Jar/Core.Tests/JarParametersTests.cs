using Jar.Core;
using Xunit;

namespace Jar.Tests;

public class JarParametersTests
{
    [Fact]
    public void DefaultsAgreeWithApprovedDesign()
    {
        var p = new JarParameters();
        Assert.Empty(p.Validate());
        Assert.Equal(67.9, p.NeckDiameter, 8);
        Assert.Equal(3.5, p.BodyWallThickness, 8);
        Assert.Equal(3.395, p.NeckWallThickness, 8);
        Assert.Equal(7, p.BottomThickness);
        Assert.Equal(4, p.ThreadTurns);
        Assert.Equal((60d, 80d), (p.MinBodyHeight, p.MaxBodyHeight));
        Assert.Equal((9d, 18d), (p.MinNeckHeight, p.MaxNeckHeight));
        Assert.Equal((1d, 2d), (p.MinThreadRunout, p.MaxThreadRunout));
    }

    [Theory]
    [InlineData(60, 60, 7.5, 1, 0.5, 5.5)]
    [InlineData(80, 80, 20, 3, 3, 4.3333333333)]
    [InlineData(70, 72, 18, 2, 1, 7.5)]
    [InlineData(70, 76, 19, 2, 2, 7)]
    [InlineData(60, 60, 7.5, 3, 3, 0.1666666667)]
    public void BoundariesAndFractionalTurns(double d, double h, double neck,
        double pitch, double c, double turns)
    {
        var p = new JarParameters(d, h, neck, pitch, c);
        Assert.Empty(p.Validate());
        Assert.Equal(turns, p.ThreadTurns, 8);
    }

    [Theory]
    [InlineData(59, 72, 12, 2, 1.5, "D1")]
    [InlineData(81, 72, 12, 2, 1.5, "D1")]
    [InlineData(70, 59, 12, 2, 1.5, "H1")]
    [InlineData(70, 81, 12, 2, 1.5, "H1")]
    [InlineData(70, 72, 19, 2, 1.5, "H1 h1")]
    [InlineData(70, 72, 8, 2, 1.5, "H1 h1")]
    [InlineData(70, 72, 7, 2, 1.5, "H1 h1")]
    [InlineData(70, 72, 21, 2, 1.5, "H1 h1")]
    [InlineData(70, 72, 12, 0.9, 1.5, "P")]
    [InlineData(70, 72, 12, 3.1, 1.5, "P")]
    [InlineData(70, 72, 12, 2, 0.9, "c")]
    [InlineData(70, 72, 12, 2, 2.1, "c")]
    [InlineData(70, 72, 12, 2, 0.4, "c")]
    [InlineData(70, 72, 12, 2, 3.1, "c")]
    [InlineData(double.NaN, 72, 19, 2, 0.9, "D1 H1 h1 c")]
    [InlineData(70, double.NaN, 12, 2, 1.5, "H1")]
    [InlineData(70, 72, double.NaN, 2, 1.5, "h1")]
    [InlineData(70, 72, 12, double.PositiveInfinity, double.NaN, "P c")]
    public void ReportsAllRelevantFields(double d, double h, double neck, double pitch,
        double c, string fields)
    {
        var errors = new JarParameters(d, h, neck, pitch, c).Validate();
        Assert.Equal(fields.Split(' ').Order(), errors.Keys.Order());
    }

    [Fact]
    public void InverseIntervalMayBeEmpty()
    {
        var p = new JarParameters(NeckHeight: 21);
        Assert.True(p.MinBodyHeight > p.MaxBodyHeight);
        Assert.Equal(76, new JarParameters(NeckHeight: 19).MinBodyHeight);
        Assert.Equal(64, new JarParameters(NeckHeight: 8).MaxBodyHeight);
    }

    [Theory]
    [InlineData(" 1,5 ", 1.5)]
    [InlineData("1.5", 1.5)]
    [InlineData("", double.NaN)]
    [InlineData("1,2.3", double.NaN)]
    [InlineData("NaN", double.NaN)]
    [InlineData("Infinity", double.NaN)]
    [InlineData("1e999", double.NaN)]
    public void ParsesWithoutMistakingThousandsSeparators(string text, double expected) =>
        Assert.Equal(expected, JarParameters.ReadNumber(text));
}
