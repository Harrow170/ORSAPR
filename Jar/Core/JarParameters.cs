namespace Jar.Core
{
    using System.Globalization;

    /// <summary>
    /// Размеры банки и правила их проверки. Линейные размеры заданы в
    /// миллиметрах.
    /// </summary>
    public sealed class JarParameters : IEquatable<JarParameters>
    {
        /// <summary>
        /// Нижний предел высоты корпуса без учёта горлышка, мм.
        /// </summary>
        public const double LowerBodyHeight = 60;

        /// <summary>
        /// Верхний предел высоты корпуса без учёта горлышка, мм.
        /// </summary>
        public const double UpperBodyHeight = 80;

        /// <summary>Отступ резьбы от каждого края горлышка, мм.</summary>
        public const double ThreadEndMargin = 0.5;

        /// <summary>Значение для гладкого корпуса.</summary>
        public const int NoRibs = 0;

        /// <summary>
        /// Минимальное число рёбер при включённом построении.
        /// </summary>
        public const int MinRibs = 1;

        /// <summary>Максимальное число рёбер на корпусе.</summary>
        public const int MaxRibs = 3;

        /// <summary>Исходный диаметр корпуса, мм.</summary>
        private const double DefaultDiameter = 70;

        /// <summary>Исходная высота корпуса, мм.</summary>
        private const double DefaultHeight = 72;

        /// <summary>Исходная высота горлышка, мм.</summary>
        private const double DefaultNeckHeight = 12;

        /// <summary>Исходный шаг резьбы, мм.</summary>
        private const double DefaultPitch = 2;

        /// <summary>Исходный сбег резьбы, мм.</summary>
        private const double DefaultRunout = 1.5;

        /// <summary>Минимальный диаметр корпуса, мм.</summary>
        private const double MinDiameter = 60;

        /// <summary>Максимальный диаметр корпуса, мм.</summary>
        private const double MaxDiameter = 80;

        /// <summary>
        /// Минимальное отношение высоты корпуса к высоте горлышка.
        /// </summary>
        private const double MinHeightRatio = 4;

        /// <summary>
        /// Максимальное отношение высоты корпуса к высоте горлышка.
        /// </summary>
        private const double MaxHeightRatio = 8;

        /// <summary>Минимальный шаг резьбы, мм.</summary>
        private const double MinPitch = 1;

        /// <summary>Максимальный шаг резьбы, мм.</summary>
        private const double MaxPitch = 3;

        /// <summary>Минимальная доля шага, отводимая под сбег.</summary>
        private const double MinRunoutRatio = 0.5;

        /// <summary>Число концов резьбы с отступом и сбегом.</summary>
        private const int ThreadEndCount = 2;

        /// <summary>Отношение диаметра горлышка к диаметру корпуса.</summary>
        private const double NeckRatio = 0.97;

        /// <summary>
        /// Доля местного наружного диаметра, приходящаяся на стенку.
        /// </summary>
        private const double WallRatio = 0.05;

        /// <summary>Толщина дна в долях диаметра корпуса.</summary>
        private const double BottomRatio = 0.1;

        /// <summary>Выступ ребра в долях толщины стенки корпуса.</summary>
        private const double RibProjectionRatio = 0.5;

        /// <summary>Перекрытие ребра со стенкой в долях её толщины.</summary>
        private const double RibOverlapRatio = 0.25;

        /// <summary>Число кубических миллиметров в миллилитре.</summary>
        private const double CubicMmPerMl = 1000;

        /// <summary>Задаёт размеры банки и число рёбер.</summary>
        /// <param name="bodyDiameter">Диаметр корпуса, мм.</param>
        /// <param name="bodyHeight">Высота корпуса с дном, мм.</param>
        /// <param name="neckHeight">Высота горлышка, мм.</param>
        /// <param name="threadPitch">Шаг резьбы, мм.</param>
        /// <param name="threadRunout">Сбег у каждого края резьбы, мм.</param>
        /// <param name="ribCount">Число наружных рёбер жёсткости.</param>
        public JarParameters(
            double bodyDiameter = DefaultDiameter,
            double bodyHeight = DefaultHeight,
            double neckHeight = DefaultNeckHeight,
            double threadPitch = DefaultPitch,
            double threadRunout = DefaultRunout,
            int ribCount = NoRibs)
        {
            BodyDiameter = bodyDiameter;
            BodyHeight = bodyHeight;
            NeckHeight = neckHeight;
            ThreadPitch = threadPitch;
            ThreadRunout = threadRunout;
            RibCount = ribCount;
        }

        /// <summary>Диаметр корпуса, мм.</summary>
        public double BodyDiameter { get; init; }

        /// <summary>Высота корпуса с дном, мм.</summary>
        public double BodyHeight { get; init; }

        /// <summary>Высота горлышка, мм.</summary>
        public double NeckHeight { get; init; }

        /// <summary>Шаг резьбы, мм.</summary>
        public double ThreadPitch { get; init; }

        /// <summary>Сбег у каждого края резьбы, мм.</summary>
        public double ThreadRunout { get; init; }

        /// <summary>Число наружных рёбер жёсткости.</summary>
        public int RibCount { get; init; }

        /// <summary>Наружный диаметр горлышка, мм.</summary>
        public double NeckDiameter => NeckRatio * BodyDiameter;

        /// <summary>Толщина стенки корпуса, мм.</summary>
        public double BodyWallThickness => WallRatio * BodyDiameter;

        /// <summary>Толщина стенки горлышка, мм.</summary>
        public double NeckWallThickness => WallRatio * NeckDiameter;

        /// <summary>Толщина дна, мм.</summary>
        public double BottomThickness => BottomRatio * BodyDiameter;

        /// <summary>
        /// Число витков с учётом обоих сбегов и отступов, без округления.
        /// </summary>
        public double ThreadTurns =>
            (
                NeckHeight
                - (ThreadEndCount * ThreadEndMargin)
                - (ThreadEndCount * ThreadRunout)) / ThreadPitch;

        /// <summary>
        /// Нижняя граница высоты корпуса при заданном горлышке, мм.
        /// </summary>
        public double MinBodyHeight =>
            Math.Max(LowerBodyHeight, MinHeightRatio * NeckHeight);

        /// <summary>
        /// Верхняя граница высоты корпуса при заданном горлышке, мм.
        /// </summary>
        public double MaxBodyHeight =>
            Math.Min(UpperBodyHeight, MaxHeightRatio * NeckHeight);

        /// <summary>
        /// Минимальная высота горлышка для текущего корпуса, мм.
        /// </summary>
        public double MinNeckHeight => BodyHeight / MaxHeightRatio;

        /// <summary>
        /// Максимальная высота горлышка для текущего корпуса, мм.
        /// </summary>
        public double MaxNeckHeight => BodyHeight / MinHeightRatio;

        /// <summary>Нижняя граница сбега при заданном шаге, мм.</summary>
        public double MinThreadRunout => ThreadPitch * MinRunoutRatio;

        /// <summary>Верхняя граница сбега при заданном шаге, мм.</summary>
        public double MaxThreadRunout => ThreadPitch;

        /// <summary>
        /// Сумма внутренних объёмов корпуса и горлышка, мл.
        /// </summary>
        public double Capacity =>
            Math.PI
            * (
                (Math.Pow(BodyInnerRadius, 2) * BodyInnerHeight)
                + (Math.Pow(NeckInnerRadius, 2) * NeckHeight))
            / CubicMmPerMl;

        /// <summary>Высота кольцевого ребра, мм.</summary>
        public double RibHeight => BodyWallThickness;

        /// <summary>Наружный радиус ребра, мм.</summary>
        public double RibOuterRadius =>
            (BodyDiameter / 2) + (BodyWallThickness * RibProjectionRatio);

        /// <summary>
        /// Внутренний радиус ребра с учётом перекрытия, мм.
        /// </summary>
        public double RibInnerRadius =>
            (BodyDiameter / 2) - (BodyWallThickness * RibOverlapRatio);

        /// <summary>Внутренний радиус корпуса, мм.</summary>
        private double BodyInnerRadius =>
            (BodyDiameter / 2) - BodyWallThickness;

        /// <summary>Внутренний радиус горлышка, мм.</summary>
        private double NeckInnerRadius =>
            (NeckDiameter / 2) - NeckWallThickness;

        /// <summary>Высота полости корпуса над дном, мм.</summary>
        private double BodyInnerHeight => BodyHeight - BottomThickness;

        /// <summary>Сравнивает два набора параметров.</summary>
        /// <param name="left">Первый набор.</param>
        /// <param name="right">Второй набор.</param>
        /// <returns>Истина, если наборы совпадают.</returns>
        public static bool operator ==(
            JarParameters? left,
            JarParameters? right) => object.Equals(left, right);

        /// <summary>Сравнивает два набора параметров.</summary>
        /// <param name="left">Первый набор.</param>
        /// <param name="right">Второй набор.</param>
        /// <returns>Истина, если наборы различаются.</returns>
        public static bool operator !=(
            JarParameters? left,
            JarParameters? right) => !object.Equals(left, right);

        /// <summary>
        /// Читает число с запятой или точкой в качестве разделителя.
        /// </summary>
        /// <param name="text">Текст поля ввода.</param>
        /// <returns>Конечное число или NaN при ошибке ввода.</returns>
        public static double ReadNumber(string text) =>
            double.TryParse(
                text.Replace(',', '.'),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var value) && double.IsFinite(value)
                ? value
                : double.NaN;

        /// <summary>
        /// Определяет положение равномерно распределённого ребра.
        /// </summary>
        /// <param name="index">
        /// Индекс ребра от нуля, начиная со стороны дна.
        /// </param>
        /// <returns>Высота нижнего края ребра над основанием, мм.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Индекс вне набора рёбер или их число превышает допустимое.
        /// </exception>
        public double GetRibStart(int index)
        {
            if (index < 0 || index >= RibCount || RibCount > MaxRibs)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return BottomThickness
                + (BodyInnerHeight * (index + 1) / (RibCount + 1))
                - (RibHeight / 2);
        }

        /// <summary>
        /// Проверяет независимые и связанные размеры банки.
        /// </summary>
        /// <returns>Ошибки по ключам параметров или пустой словарь.</returns>
        public Dictionary<ParameterKey, string> Validate()
        {
            var errors = new Dictionary<ParameterKey, string>();

            bool Check(
                ParameterKey key,
                double value,
                double min,
                double max,
                string message)
            {
                if (!double.IsFinite(value))
                {
                    errors[key] = "Введите конечное число.";
                }
                else if (value < min || value > max)
                {
                    errors[key] = message;
                }

                return !errors.ContainsKey(key);
            }

            Check(
                ParameterKey.BodyDiameter,
                BodyDiameter,
                MinDiameter,
                MaxDiameter,
                $"D1 должен быть от {MinDiameter} до {MaxDiameter} мм.");
            string heightMessage =
                $"H1 должна быть от {LowerBodyHeight} " +
                $"до {UpperBodyHeight} мм.";
            bool validBody = Check(
                ParameterKey.BodyHeight,
                BodyHeight,
                LowerBodyHeight,
                UpperBodyHeight,
                heightMessage);
            Check(
                ParameterKey.NeckHeight,
                NeckHeight,
                LowerBodyHeight / MaxHeightRatio,
                UpperBodyHeight / MinHeightRatio,
                "Для h1 вне 7,5–20 мм нет допустимой высоты корпуса.");
            bool validPitch = Check(
                ParameterKey.ThreadPitch,
                ThreadPitch,
                MinPitch,
                MaxPitch,
                $"P должен быть от {MinPitch} до {MaxPitch} мм.");
            bool validRunout = Check(
                ParameterKey.ThreadRunout,
                ThreadRunout,
                MinPitch * MinRunoutRatio,
                MaxPitch,
                "Для c вне 0,5–3 мм нет допустимого шага.");

            if (
                validBody
                && double.IsFinite(NeckHeight)
                && (NeckHeight < MinNeckHeight || NeckHeight > MaxNeckHeight))
            {
                const string HeightError =
                    "Высоты не согласованы: H1/8 ≤ h1 ≤ H1/4.";
                errors[ParameterKey.BodyHeight] = HeightError;
                errors.TryAdd(ParameterKey.NeckHeight, HeightError);
            }

            if (
                validPitch
                && validRunout
                && (
                    ThreadRunout < MinThreadRunout
                    || ThreadRunout > MaxThreadRunout))
            {
                errors[ParameterKey.ThreadRunout] =
                    "Сбег должен удовлетворять условию P/2 ≤ c ≤ P.";
            }

            if (RibCount < NoRibs || RibCount > MaxRibs)
            {
                errors[ParameterKey.RibCount] =
                    $"Количество рёбер должно быть от {NoRibs} до {MaxRibs}.";
            }

            return errors;
        }

        /// <summary>Сравнивает все исходные параметры двух банок.</summary>
        /// <param name="other">Другой набор параметров.</param>
        /// <returns>Совпадают ли размеры и число рёбер.</returns>
        public bool Equals(JarParameters? other) =>
            other is not null
            && BodyDiameter.Equals(other.BodyDiameter)
            && BodyHeight.Equals(other.BodyHeight)
            && NeckHeight.Equals(other.NeckHeight)
            && ThreadPitch.Equals(other.ThreadPitch)
            && ThreadRunout.Equals(other.ThreadRunout)
            && RibCount == other.RibCount;

        /// <summary>Сравнивает параметры с переданным объектом.</summary>
        /// <param name="obj">Объект для сравнения.</param>
        /// <returns>Содержит ли объект те же параметры.</returns>
        public override bool Equals(object? obj) =>
            Equals(obj as JarParameters);

        /// <summary>Вычисляет хеш-код по исходным параметрам.</summary>
        /// <returns>Хеш-код набора размеров и числа рёбер.</returns>
        public override int GetHashCode() =>
            HashCode.Combine(
                BodyDiameter,
                BodyHeight,
                NeckHeight,
                ThreadPitch,
                ThreadRunout,
                RibCount);

        /// <summary>Формирует строку параметров для журнала.</summary>
        /// <returns>Исходные размеры и число рёбер.</returns>
        public override string ToString() =>
            $"D1 = {BodyDiameter} мм, H1 = {BodyHeight} мм, "
            + $"h1 = {NeckHeight} мм, P = {ThreadPitch} мм, "
            + $"c = {ThreadRunout} мм, рёбер = {RibCount}";
    }
}
