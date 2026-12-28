namespace Jar.Tests
{
    using Jar.Core;
    using NUnit.Framework;

    //TODO: В модульных тестах не надо ставить XML комментарии, т.к. его части отдельно не вызываются, комментарии ставятся только к общим вызываемым частям (константам, например). Для самих тестов достаточно TestName.
    /// <summary>Проверки геометрии и ограничений параметров банки.</summary>
    [TestFixture]
    public sealed class JarParametersTests
    {
        /// <summary>Допуск сравнения расчётных значений.</summary>
        private const double Tolerance = 1e-8;

        /// <summary>Допуск вместимости, мл.</summary>
        private const double CapacityTolerance = 0.01;

        /// <summary>Толщина дна контрольной модели, мм.</summary>
        private const double ReferenceBottom = 7;

        /// <summary>Высота корпуса над дном контрольной модели, мм.</summary>
        private const double ReferenceHeight = 65;

        /// <summary>
        /// Проверяет размеры и пределы для исходной модели.
        /// </summary>
        [Test]
        public void DefaultsAgreeWithApprovedDesign()
        {
            var parameters = new JarParameters();
            Assert.That(parameters.Validate(), Is.Empty);
            Assert.That(
                parameters.NeckDiameter,
                Is.EqualTo(67.9).Within(Tolerance));
            Assert.That(
                parameters.BodyWallThickness,
                Is.EqualTo(3.5).Within(Tolerance));
            Assert.That(
                parameters.NeckWallThickness,
                Is.EqualTo(3.395).Within(Tolerance));
            Assert.That(parameters.BottomThickness, Is.EqualTo(7));
            Assert.That(parameters.ThreadTurns, Is.EqualTo(4));
            Assert.That(
                (parameters.MinBodyHeight, parameters.MaxBodyHeight),
                Is.EqualTo((60d, 80d)));
            Assert.That(
                (parameters.MinNeckHeight, parameters.MaxNeckHeight),
                Is.EqualTo((9d, 18d)));
            Assert.That(
                (parameters.MinThreadRunout, parameters.MaxThreadRunout),
                Is.EqualTo((1d, 2d)));
        }

        /// <summary>
        /// Проверяет допустимые границы и дробное число витков.
        /// </summary>
        /// <param name="d">Диаметр корпуса, мм.</param>
        /// <param name="h">Высота корпуса, мм.</param>
        /// <param name="neck">Высота горлышка, мм.</param>
        /// <param name="pitch">Шаг резьбы, мм.</param>
        /// <param name="c">Сбег резьбы, мм.</param>
        /// <param name="turns">Ожидаемое число витков.</param>
        [TestCase(60, 60, 7.5, 1, 0.5, 5.5)]
        [TestCase(80, 80, 20, 3, 3, 4.3333333333)]
        [TestCase(70, 72, 18, 2, 1, 7.5)]
        [TestCase(70, 76, 19, 2, 2, 7)]
        [TestCase(60, 60, 7.5, 3, 3, 0.1666666667)]
        public void BoundariesAndFractionalTurns(
            double d,
            double h,
            double neck,
            double pitch,
            double c,
            double turns)
        {
            var parameters = new JarParameters(d, h, neck, pitch, c);
            Assert.That(parameters.Validate(), Is.Empty);
            Assert.That(
                parameters.ThreadTurns,
                Is.EqualTo(turns).Within(Tolerance));
        }

        /// <summary>Проверяет состав полей с ошибками.</summary>
        /// <param name="d">Диаметр корпуса, мм.</param>
        /// <param name="h">Высота корпуса, мм.</param>
        /// <param name="neck">Высота горлышка, мм.</param>
        /// <param name="pitch">Шаг резьбы, мм.</param>
        /// <param name="c">Сбег резьбы, мм.</param>
        /// <param name="fields">Поля с ошибками.</param>
        [TestCase(59, 72, 12, 2, 1.5, ParameterKey.BodyDiameter)]
        [TestCase(81, 72, 12, 2, 1.5, ParameterKey.BodyDiameter)]
        [TestCase(70, 59, 12, 2, 1.5, ParameterKey.BodyHeight)]
        [TestCase(70, 81, 12, 2, 1.5, ParameterKey.BodyHeight)]
        [TestCase(
            70,
            72,
            19,
            2,
            1.5,
            ParameterKey.BodyHeight,
            ParameterKey.NeckHeight)]
        [TestCase(
            70,
            72,
            8,
            2,
            1.5,
            ParameterKey.BodyHeight,
            ParameterKey.NeckHeight)]
        [TestCase(
            70,
            72,
            7,
            2,
            1.5,
            ParameterKey.BodyHeight,
            ParameterKey.NeckHeight)]
        [TestCase(
            70,
            72,
            21,
            2,
            1.5,
            ParameterKey.BodyHeight,
            ParameterKey.NeckHeight)]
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
        public void ReportsAllRelevantFields(
            double d,
            double h,
            double neck,
            double pitch,
            double c,
            params ParameterKey[] fields)
        {
            var errors = new JarParameters(d, h, neck, pitch, c).Validate();
            Assert.That(errors.Keys, Is.EquivalentTo(fields));
        }

        /// <summary>
        /// Проверяет, что наружные рёбра не меняют вместимость.
        /// </summary>
        [Test]
        public void CapacityDoesNotDependOnRibs()
        {
            var parameters = new JarParameters();
            Assert.That(
                parameters.Capacity,
                Is.EqualTo(237.8171385361604).Within(CapacityTolerance));
            Assert.That(
                new JarParameters(ribCount: 3).Capacity,
                Is.EqualTo(parameters.Capacity));
        }

        /// <summary>
        /// Проверяет равные интервалы между центрами рёбер.
        /// </summary>
        /// <param name="count">Количество рёбер.</param>
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void RibsAreEvenlySpaced(int count)
        {
            var parameters = new JarParameters(ribCount: count);
            Assert.That(parameters.Validate(), Is.Empty);
            for (int index = 0; index < count; index++)
            {
                double center =
                    parameters.GetRibStart(index)
                    + (parameters.RibHeight / 2);
                double expected =
                    ReferenceBottom
                    + (ReferenceHeight * (index + 1) / (count + 1));
                Assert.That(center, Is.EqualTo(expected));
            }
        }

        /// <summary>Проверяет отклонение недопустимого числа рёбер.</summary>
        /// <param name="count">Количество рёбер.</param>
        [TestCase(-1)]
        [TestCase(4)]
        public void InvalidRibCount(int count)
        {
            Assert.That(
                new JarParameters(ribCount: count).Validate().Keys,
                Does.Contain(ParameterKey.RibCount));
        }

        /// <summary>
        /// Проверяет пустой диапазон допустимых высот корпуса.
        /// </summary>
        [Test]
        public void InverseIntervalMayBeEmpty()
        {
            var parameters = new JarParameters(neckHeight: 21);
            Assert.That(
                parameters.MinBodyHeight > parameters.MaxBodyHeight,
                Is.True);
            Assert.That(
                new JarParameters(neckHeight: 19).MinBodyHeight,
                Is.EqualTo(76));
            Assert.That(
                new JarParameters(neckHeight: 8).MaxBodyHeight,
                Is.EqualTo(64));
        }

        /// <summary>
        /// Проверяет разбор чисел без разделителей групп разрядов.
        /// </summary>
        /// <param name="text">Введённый текст.</param>
        /// <param name="expected">Ожидаемое значение.</param>
        [TestCase(" 1,5 ", 1.5)]
        [TestCase("1.5", 1.5)]
        [TestCase("", double.NaN)]
        [TestCase("1,2.3", double.NaN)]
        [TestCase("NaN", double.NaN)]
        [TestCase("Infinity", double.NaN)]
        [TestCase("1e999", double.NaN)]
        public void ParsesWithoutMistakingThousandsSeparators(
            string text,
            double expected) =>
            Assert.That(JarParameters.ReadNumber(text), Is.EqualTo(expected));

        /// <summary>
        /// Проверяет исключение при неверном индексе ребра.
        /// </summary>
        /// <param name="index">Индекс ребра.</param>
        /// <param name="count">Количество рёбер.</param>
        [TestCase(-1, 2)]
        [TestCase(2, 2)]
        [TestCase(0, 0)]
        [TestCase(0, 4)]
        public void InvalidRibIndexThrows(int index, int count)
        {
            var parameters = new JarParameters(ribCount: count);
            Assert.Throws<ArgumentOutOfRangeException>(
                () => parameters.GetRibStart(index));
        }

        /// <summary>Проверяет внутренний и наружный радиусы ребра.</summary>
        [Test]
        public void RibRadiiMatchDesign()
        {
            var parameters = new JarParameters(ribCount: 1);
            Assert.That(parameters.RibOuterRadius, Is.EqualTo(36.75));
            Assert.That(parameters.RibInnerRadius, Is.EqualTo(34.125));
            Assert.That(parameters.RibHeight, Is.EqualTo(3.5));
        }

        /// <summary>Проверяет вместимость при предельных размерах.</summary>
        /// <param name="diameter">Диаметр корпуса, мм.</param>
        /// <param name="height">Высота корпуса, мм.</param>
        /// <param name="neck">Высота горлышка, мм.</param>
        /// <param name="expected">Ожидаемая вместимость, мл.</param>
        [TestCase(60, 60, 7.5, 139.833453756758)]
        [TestCase(80, 80, 20, 369.765857451378)]
        public void CapacityAtBoundaries(
            double diameter,
            double height,
            double neck,
            double expected)
        {
            var parameters = new JarParameters(diameter, height, neck);
            Assert.That(
                parameters.Capacity,
                Is.EqualTo(expected).Within(Tolerance));
        }

        /// <summary>Сравнивает все входные размеры и число рёбер.</summary>
        [Test]
        public void EqualityUsesEveryInput()
        {
            var model = new JarParameters();
            var copy = new JarParameters();
            Assert.That(model == copy, Is.True);
            Assert.That(model.GetHashCode(), Is.EqualTo(copy.GetHashCode()));
            Assert.That(model.Equals(null), Is.False);
            Assert.That(model != new JarParameters(71), Is.True);
            Assert.That(model != new JarParameters(bodyHeight: 73), Is.True);
            Assert.That(model != new JarParameters(neckHeight: 13), Is.True);
            Assert.That(model != new JarParameters(threadPitch: 3), Is.True);
            Assert.That(model != new JarParameters(threadRunout: 2), Is.True);
            Assert.That(model != new JarParameters(ribCount: 1), Is.True);
        }

        /// <summary>Проверяет размеры в журнале нагрузочного теста.</summary>
        [Test]
        public void LogContainsInputDimensions()
        {
            var model = new JarParameters(71, 73, 13, 2, 1, 3);
            Assert.That(
                model.ToString(),
                Is.EqualTo(
                    "D1 = 71 мм, H1 = 73 мм, h1 = 13 мм, "
                    + "P = 2 мм, c = 1 мм, рёбер = 3"));
        }
    }
}
