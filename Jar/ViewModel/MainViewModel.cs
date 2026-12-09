using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using Jar.Core;
using Jar.Wrapper;

namespace Jar.ViewModel;

public sealed class MainViewModel : INotifyPropertyChanged, INotifyDataErrorInfo
{
    private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
    private static readonly Dictionary<string, string> Fields = new()
    {
        [nameof(BodyDiameterText)] = "D1",
        [nameof(BodyHeightText)] = "H1",
        [nameof(NeckHeightText)] = "h1",
        [nameof(ThreadPitchText)] = "P",
        [nameof(ThreadRunoutText)] = "c"
    };

    private readonly Dictionary<string, string> _input = new();
    private readonly JarBuilder _builder = new();
    private readonly RelayCommand _build;
    private readonly RelayCommand _reset;
    private Dictionary<string, string> _errors = new();
    private JarParameters _parameters = new();
    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;
    public event Action<string>? BuildFailed;

    public MainViewModel()
    {
        _build = new(() => BuildModel(), () => !IsBusy && !HasErrors);
        _reset = new(ResetParameters, () => !IsBusy);
        ResetParameters();
    }

    public string BodyDiameterText { get => _input["D1"]; set => Set("D1", value); }
    public string BodyHeightText { get => _input["H1"]; set => Set("H1", value); }
    public string NeckHeightText { get => _input["h1"]; set => Set("h1", value); }
    public string ThreadPitchText { get => _input["P"]; set => Set("P", value); }
    public string ThreadRunoutText { get => _input["c"]; set => Set("c", value); }
    public bool HasErrors => _errors.Count != 0;
    public bool IsBusy { get; private set; }
    public bool CanEdit => !IsBusy;
    public string StatusMessage { get; private set; } = "";
    private bool HeightsConflict =>
        _parameters.BodyHeight is >= 60 and <= 80 &&
        _errors.ContainsKey("H1") && _errors.ContainsKey("h1");

    public string ValidationTitle => HeightsConflict
        ? "Нарушена зависимость H1 и h1."
        : HasErrors ? "Проверьте введённые параметры." : "Все параметры заданы корректно.";

    public string ValidationSummary
    {
        get
        {
            if (!HasErrors) return string.Empty;
            if (!HeightsConflict) return string.Join(Environment.NewLine, _errors.Values.Distinct());

            bool tooTall = _parameters.NeckHeight > _parameters.MaxNeckHeight;
            string changeNeck = tooTall
                ? $"Уменьшите h1 до {Format(_parameters.MaxNeckHeight)} мм"
                : $"Увеличьте h1 до {Format(_parameters.MinNeckHeight)} мм";
            string changeBody = tooTall
                ? $" или H1 ≥ {Format(_parameters.MinBodyHeight)} мм"
                : $" или H1 ≤ {Format(_parameters.MaxBodyHeight)} мм";
            string hint = changeNeck + (_parameters.MinBodyHeight <= _parameters.MaxBodyHeight
                ? changeBody : string.Empty) + ".";
            var otherErrors = _errors.Where(e => e.Key != "H1" && e.Key != "h1")
                .Select(e => e.Value).Distinct();
            return string.Join(Environment.NewLine, otherErrors.Prepend(hint));
        }
    }
    public ICommand BuildCommand => _build;
    public ICommand ResetCommand => _reset;
    public string BodyHeightRangeText => Range(_parameters.MinBodyHeight, _parameters.MaxBodyHeight);
    public string NeckHeightRangeText => Range(_parameters.MinNeckHeight, _parameters.MaxNeckHeight);
    public string ThreadRunoutRangeText => Range(_parameters.MinThreadRunout, _parameters.MaxThreadRunout);
    public string NeckDiameterText => Size(_parameters.NeckDiameter);
    public string BodyWallThicknessText => Size(_parameters.BodyWallThickness);
    public string NeckWallThicknessText => Size(_parameters.NeckWallThickness);
    public string BottomThicknessText => Size(_parameters.BottomThickness);
    public string ThreadTurnsText => double.IsFinite(_parameters.ThreadTurns) &&
        _parameters.ThreadTurns > 0 && !_errors.ContainsKey("P") && !_errors.ContainsKey("c")
        ? Format(_parameters.ThreadTurns) : "—";

    private static string Format(double value) => value.ToString("0.######", Russian);
    private string Size(double value) => _errors.ContainsKey("D1") ? "—" : Format(value) + " мм";
    private static string Range(double min, double max)
    {
        if (!double.IsFinite(min) || !double.IsFinite(max)) return "—";
        return min > max ? "нет допустимых значений" : $"{Format(min)}–{Format(max)} мм";
    }

    public IEnumerable GetErrors(string? propertyName)
    {
        if (string.IsNullOrEmpty(propertyName)) return _errors.Values.Distinct().ToArray();
        if (Fields.TryGetValue(propertyName, out var key) && _errors.TryGetValue(key, out var error))
            return new[] { error };
        return Array.Empty<string>();
    }

    private void Set(string key, string value)
    {
        if (IsBusy || _input[key] == value) return;
        _input[key] = value;
        UpdateValidation();
    }

    private void ResetParameters()
    {
        var p = new JarParameters();
        _input["D1"] = Format(p.BodyDiameter);
        _input["H1"] = Format(p.BodyHeight);
        _input["h1"] = Format(p.NeckHeight);
        _input["P"] = Format(p.ThreadPitch);
        _input["c"] = Format(p.ThreadRunout);
        UpdateValidation();
    }

    private void UpdateValidation()
    {
        double Read(string key) => JarParameters.ReadNumber(_input[key]);
        _parameters = new(Read("D1"), Read("H1"), Read("h1"), Read("P"), Read("c"));
        _errors = _parameters.Validate();
        StatusMessage = HeightsConflict && _errors.Count == 2
            ? "ошибка, проверьте высоту корпуса и горлышка."
            : HasErrors ? "ошибка, проверьте выделенные поля." : "параметры заданы корректно.";
        foreach (var field in Fields.Keys)
            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(field));
        Refresh();
    }

    private void Refresh()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        _build.Refresh();
        _reset.Refresh();
    }

    private async void BuildModel()
    {
        if (IsBusy) return;
        UpdateValidation();
        if (HasErrors)
        {
            BuildFailed?.Invoke(ValidationSummary);
            return;
        }

        IsBusy = true;
        StatusMessage = "Идёт построение в КОМПАС-3D…";
        Refresh();
        var snapshot = _parameters;
        try
        {
            var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var thread = new Thread(() =>
            {
                try
                {
                    _builder.Build(snapshot);
                    completed.SetResult();
                }
                catch (Exception ex) { completed.SetException(ex); }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            await completed.Task;
            StatusMessage = "Модель построена.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            BuildFailed?.Invoke(StatusMessage);
        }
        finally
        {
            IsBusy = false;
            Refresh();
        }
    }
}
