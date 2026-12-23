namespace Jar.Tests
{
    using Jar.Core;
    using NUnit.Framework;

    public class JarParametersTests
    {
        [Test]
        public void DefaultsAgreeWithApprovedDesign()
        {
            var p = new JarParameters();
            Assert.That(p.Validate(), Is.Empty);
            Assert.That(p.NeckDiameter, Is.EqualTo(67.9).Within(1e-8));
            Assert.That(p.BodyWallThickness, Is.EqualTo(3.5).Within(1e-8));
            Assert.That(p.NeckWallThickness, Is.EqualTo(3.395).Within(1e-8));
            Assert.That(p.BottomThickness, Is.EqualTo(7));
            Assert.That(p.ThreadTurns, Is.EqualTo(4));
            Assert.That((p.MinBodyHeight, p.MaxBodyHeight), Is.EqualTo((60d, 80d)));
            Assert.That((p.MinNeckHeight, p.MaxNeckHeight), Is.EqualTo((9d, 18d)));
            Assert.That((p.MinThreadRunout, p.MaxThreadRunout), Is.EqualTo((1d, 2d)));
        }

        [TestCase(60, 60, 7.5, 1, 0.5, 5.5)]
        [TestCase(80, 80, 20, 3, 3, 4.3333333333)]
        [TestCase(70, 72, 18, 2, 1, 7.5)]
        [TestCase(70, 76, 19, 2, 2, 7)]
        [TestCase(60, 60, 7.5, 3, 3, 0.1666666667)]
        public void BoundariesAndFractionalTurns(double d, double h, double neck,
            double pitch, double c, double turns)
        {
            var p = new JarParameters(d, h, neck, pitch, c);
            Assert.That(p.Validate(), Is.Empty);
            Assert.That(p.ThreadTurns, Is.EqualTo(turns).Within(1e-8));
        }

        [TestCase(59, 72, 12, 2, 1.5, ParameterKey.BodyDiameter)]
        [TestCase(81, 72, 12, 2, 1.5, ParameterKey.BodyDiameter)]
        [TestCase(70, 59, 12, 2, 1.5, ParameterKey.BodyHeight)]
        [TestCase(70, 81, 12, 2, 1.5, ParameterKey.BodyHeight)]
        [TestCase(70, 72, 19, 2, 1.5, ParameterKey.BodyHeight, ParameterKey.NeckHeight)]
        [TestCase(70, 72, 8, 2, 1.5, ParameterKey.BodyHeight, ParameterKey.NeckHeight)]
        [TestCase(70, 72, 7, 2, 1.5, ParameterKey.BodyHeight, ParameterKey.NeckHeight)]
        [TestCase(70, 72, 21, 2, 1.5, ParameterKey.BodyHeight, ParameterKey.NeckHeight)]
        [TestCase(70, 72, 12, 0.9, 1.5, ParameterKey.ThreadPitch)]
        [TestCase(70, 72, 12, 3.1, 1.5, ParameterKey.ThreadPitch)]
        [TestCase(70, 72, 12, 2, 0.9, ParameterKey.ThreadRunout)]
        [TestCase(70, 72, 12, 2, 2.1, ParameterKey.ThreadRunout)]
        [TestCase(70, 72, 12, 2, 0.4, ParameterKey.ThreadRunout)]
        [TestCase(70, 72, 12, 2, 3.1, ParameterKey.ThreadRunout)]
        [TestCase(
            double.NaN,
            72,
            19,
            2,
            0.9,
            ParameterKey.BodyDiameter,
            ParameterKey.BodyHeight,
            ParameterKey.NeckHeight,
            ParameterKey.ThreadRunout)]
        [TestCase(70, double.NaN, 12, 2, 1.5, ParameterKey.BodyHeight)]
        [TestCase(70, 72, double.NaN, 2, 1.5, ParameterKey.NeckHeight)]
        [TestCase(
            70,
            72,
            12,
            double.PositiveInfinity,
            double.NaN,
            ParameterKey.ThreadPitch,
            ParameterKey.ThreadRunout)]
        public void ReportsAllRelevantFields(double d, double h, double neck, double pitch,
            double c, params ParameterKey[] fields)
        {
            var errors = new JarParameters(d, h, neck, pitch, c).Validate();
            Assert.That(errors.Keys, Is.EquivalentTo(fields));
        }

        [Test]
        public void CapacityDoesNotDependOnRibs()
        {
            var parameters = new JarParameters();
            Assert.That(parameters.Capacity, Is.EqualTo(237.8171385361604).Within(0.01));
            Assert.That((parameters with { RibCount = 3 }).Capacity,
                Is.EqualTo(parameters.Capacity));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void RibsAreEvenlySpaced(int count)
        {
            var parameters = new JarParameters(RibCount: count);
            Assert.That(parameters.Validate(), Is.Empty);
            for (int index = 0; index < count; index++)
            {
                double center = parameters.GetRibStart(index) + parameters.RibHeight / 2;
                Assert.That(center, Is.EqualTo(7 + 65d * (index + 1) / (count + 1)));
            }
        }

        [TestCase(-1)]
        [TestCase(4)]
        public void InvalidRibCount(int count)
        {
            Assert.That(new JarParameters(RibCount: count).Validate().Keys,
                Does.Contain(ParameterKey.RibCount));
        }

        [Test]
        public void InverseIntervalMayBeEmpty()
        {
            var p = new JarParameters(NeckHeight: 21);
            Assert.That(p.MinBodyHeight > p.MaxBodyHeight, Is.True);
            Assert.That(new JarParameters(NeckHeight: 19).MinBodyHeight, Is.EqualTo(76));
            Assert.That(new JarParameters(NeckHeight: 8).MaxBodyHeight, Is.EqualTo(64));
        }

        [TestCase(" 1,5 ", 1.5)]
        [TestCase("1.5", 1.5)]
        [TestCase("", double.NaN)]
        [TestCase("1,2.3", double.NaN)]
        [TestCase("NaN", double.NaN)]
        [TestCase("Infinity", double.NaN)]
        [TestCase("1e999", double.NaN)]
        public void ParsesWithoutMistakingThousandsSeparators(string text, double expected) =>
            Assert.That(JarParameters.ReadNumber(text), Is.EqualTo(expected));
        [TestCase(-1, 2)]
        [TestCase(2, 2)]
        [TestCase(0, 0)]
        [TestCase(0, 4)]
        public void InvalidRibIndexThrows(int index, int count)
        {
            var parameters = new JarParameters(RibCount: count);
            Assert.Throws<ArgumentOutOfRangeException>(
                () => parameters.GetRibStart(index));
        }

        [Test]
        public void RibRadiiMatchDesign()
        {
            var parameters = new JarParameters(RibCount: 1);
            Assert.That(parameters.RibOuterRadius, Is.EqualTo(36.75));
            Assert.That(parameters.RibInnerRadius, Is.EqualTo(34.125));
            Assert.That(parameters.RibHeight, Is.EqualTo(3.5));
        }

        [TestCase(60, 60, 7.5, 139.833453756758)]
        [TestCase(80, 80, 20, 369.765857451378)]
        public void CapacityAtBoundaries(double diameter, double height,
            double neck, double expected)
        {
            var parameters = new JarParameters(diameter, height, neck);
            Assert.That(parameters.Capacity, Is.EqualTo(expected).Within(1e-8));
        }
    }
}
