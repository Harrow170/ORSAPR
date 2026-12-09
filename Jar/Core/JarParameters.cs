using System.Globalization;

namespace Jar.Core;

public sealed record JarParameters(double BodyDiameter = 70, double BodyHeight = 72,
    double NeckHeight = 12, double ThreadPitch = 2, double ThreadRunout = 1.5)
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

    // NaN означает незавершенное или пустое значение в поле пока печатает пользователь.
    public static double ReadNumber(string text) =>
        double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture,
            out var value) && double.IsFinite(value) ? value : double.NaN;

    public Dictionary<string, string> Validate()
    {
        var errors = new Dictionary<string, string>();
        bool Check(string key, double value, double min, double max, string message)
        {
            if (!double.IsFinite(value))
                errors[key] = "Введите конечное число.";
            else if (value < min || value > max)
                errors[key] = message;
            return !errors.ContainsKey(key);
        }

        Check("D1", BodyDiameter, 60, 80, "D1 должен быть от 60 до 80 мм.");
        bool validBody = Check("H1", BodyHeight, 60, 80, "H1 должна быть от 60 до 80 мм.");
        Check("h1", NeckHeight, 7.5, 20, "Для h1 вне 7,5–20 мм нет допустимой высоты корпуса.");
        bool validPitch = Check("P", ThreadPitch, 1, 3, "P должен быть от 1 до 3 мм.");
        bool validRunout = Check("c", ThreadRunout, 0.5, 3, "Для c вне 0,5–3 мм нет допустимого шага.");

        if (validBody && double.IsFinite(NeckHeight) &&
            (NeckHeight < MinNeckHeight || NeckHeight > MaxNeckHeight))
        {
            const string heightError = "Высоты не согласованы: H1/8 ≤ h1 ≤ H1/4.";
            errors["H1"] = heightError;
            errors.TryAdd("h1", heightError);
        }
        if (validPitch && validRunout &&
            (ThreadRunout < MinThreadRunout || ThreadRunout > MaxThreadRunout))
        {
            errors["c"] = "Сбег должен удовлетворять условию P/2 ≤ c ≤ P.";
        }
        return errors;
    }
}
