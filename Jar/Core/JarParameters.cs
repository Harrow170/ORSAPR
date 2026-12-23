namespace Jar.Core
{
    using System.Globalization;

    /// <summary>Набор исходных и расчётных размеров банки.</summary>
    public sealed record JarParameters(
        double BodyDiameter = 70,
        double BodyHeight = 72,
        double NeckHeight = 12,
        double ThreadPitch = 2,
        double ThreadRunout = 1.5,
        int RibCount = 0)
    {
        public double NeckDiameter => 0.97 * BodyDiameter;
        public double BodyWallThickness => 0.05 * BodyDiameter;
        public double NeckWallThickness => 0.05 * NeckDiameter;
        public double BottomThickness => 0.1 * BodyDiameter;
        public double ThreadTurns => (NeckHeight - 1 - 2 * ThreadRunout) / ThreadPitch;
        public double MinBodyHeight => Math.Max(60, 4 * NeckHeight);
        public double MaxBodyHeight => Math.Min(80, 8 * NeckHeight);
        public double MinNeckHeight => BodyHeight / 8;
        public double MaxNeckHeight => BodyHeight / 4;
        public double MinThreadRunout => ThreadPitch / 2;
        public double MaxThreadRunout => ThreadPitch;

        public double Capacity => Math.PI * (
            Math.Pow(BodyDiameter / 2 - BodyWallThickness, 2) * (BodyHeight - BottomThickness)
            + Math.Pow(NeckDiameter / 2 - NeckWallThickness, 2) * NeckHeight) / 1000;

        public double RibHeight => BodyWallThickness;
        public double RibOuterRadius => BodyDiameter / 2 + BodyWallThickness / 2;
        public double RibInnerRadius => BodyDiameter / 2 - BodyWallThickness / 4;

        /// <summary>Вычисляет начальную высоту ребра по его индексу.</summary>
        public double GetRibStart(int index)
        {
            if (index < 0 || index >= RibCount || RibCount > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
            return BottomThickness + (BodyHeight - BottomThickness) * (index + 1)
                / (RibCount + 1) - RibHeight / 2;
        }

        // При вводе NaN обозначает незавершённое или нераспознанное числовое значение.
        /// <summary>Преобразует введённый текст в конечное число.</summary>
        public static double ReadNumber(string text) =>
            double.TryParse(
                text.Replace(',', '.'),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var value) &&
            double.IsFinite(value)
            ? value
            : double.NaN;

        /// <summary>Проверяет размеры и возвращает ошибки по параметрам.</summary>
        public Dictionary<ParameterKey, string> Validate()
        {
            var errors = new Dictionary<ParameterKey, string>();
            bool Check(ParameterKey key, double value, double min, double max, string message)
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

            Check(ParameterKey.BodyDiameter, BodyDiameter, 60, 80, "D1 должен быть от 60 до 80 мм.");
            bool validBody = Check(
                ParameterKey.BodyHeight,
                BodyHeight,
                60,
                80,
                "H1 должна быть от 60 до 80 мм.");
            Check(ParameterKey.NeckHeight, NeckHeight, 7.5, 20, "Для h1 вне 7,5–20 мм нет допустимой высоты корпуса.");
            bool validPitch = Check(ParameterKey.ThreadPitch, ThreadPitch, 1, 3, "P должен быть от 1 до 3 мм.");
            bool validRunout = Check(ParameterKey.ThreadRunout, ThreadRunout, 0.5, 3, "Для c вне 0,5–3 мм нет допустимого шага.");

            if (validBody && double.IsFinite(NeckHeight) &&
                (NeckHeight < MinNeckHeight || NeckHeight > MaxNeckHeight))
            {
                const string heightError = "Высоты не согласованы: H1/8 ≤ h1 ≤ H1/4.";
                errors[ParameterKey.BodyHeight] = heightError;
                errors.TryAdd(ParameterKey.NeckHeight, heightError);
            }
            if (validPitch && validRunout &&
                (ThreadRunout < MinThreadRunout || ThreadRunout > MaxThreadRunout))
            {
                errors[ParameterKey.ThreadRunout] = "Сбег должен удовлетворять условию P/2 ≤ c ≤ P.";
            }
            if (RibCount < 0 || RibCount > 3)
            {
                errors[ParameterKey.RibCount] = "Количество рёбер должно быть от 0 до 3.";
            }
            return errors;
        }
    }
}
