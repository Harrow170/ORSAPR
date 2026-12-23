namespace Jar.ViewModel
{
    using System.Collections;
    using System.ComponentModel;
    using System.Globalization;
    using System.Windows.Input;
    using Jar.Core;

    /// <summary>Модель представления окна построения банки.</summary>
    public sealed class MainViewModel : INotifyPropertyChanged,
        INotifyDataErrorInfo
    {
        private static readonly CultureInfo _russian =
            CultureInfo.GetCultureInfo("ru-RU");
        private static readonly Dictionary<string,
            ParameterKey> _fields = new()
        {
            [nameof(BodyDiameterText)] = ParameterKey.BodyDiameter,
            [nameof(BodyHeightText)] = ParameterKey.BodyHeight,
            [nameof(NeckHeightText)] = ParameterKey.NeckHeight,
            [nameof(ThreadPitchText)] = ParameterKey.ThreadPitch,
            [nameof(ThreadRunoutText)] = ParameterKey.ThreadRunout,
            [nameof(RibCount)] = ParameterKey.RibCount
        };

        private readonly Dictionary<ParameterKey, string> _input = new();
        private readonly IJarBuilder _builder;
        private readonly RelayCommand _build;
        private readonly RelayCommand _reset;
        private Dictionary<ParameterKey, string> _errors = new();
        private JarParameters _parameters = new();
        private bool _ribsEnabled;
        private int _ribCount = 1;

        /// <summary>Создаёт модель представления с заданным построителем.</summary>
        public MainViewModel(IJarBuilder builder)
        {
            _builder = builder ??
                throw new ArgumentNullException(nameof(builder));
            _build = new(async () =>
            await BuildModel(), () => !IsBusy && !HasErrors);
            _reset = new(ResetParameters, () => !IsBusy);
            ResetParameters();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;
        public event Action<string>? BuildFailed;

        public string BodyDiameterText
        {
            get => _input[ParameterKey.BodyDiameter];
            set => Set(ParameterKey.BodyDiameter, value);
        }

        public string BodyHeightText
        {
            get => _input[ParameterKey.BodyHeight];
            set => Set(ParameterKey.BodyHeight, value);
        }

        public string NeckHeightText
        {
            get => _input[ParameterKey.NeckHeight];
            set => Set(ParameterKey.NeckHeight, value);
        }

        public string ThreadPitchText
        {
            get => _input[ParameterKey.ThreadPitch];
            set => Set(ParameterKey.ThreadPitch, value);
        }

        public string ThreadRunoutText
        {
            get => _input[ParameterKey.ThreadRunout];
            set => Set(ParameterKey.ThreadRunout, value);
        }

        public bool RibsEnabled
        {
            get => _ribsEnabled;
            set
            {
                if (IsBusy || _ribsEnabled == value)
                {
                    return;
                }
                _ribsEnabled = value;
                UpdateValidation();
            }
        }
        public int RibCount
        {
            get => _ribCount;
            set
            {
                if (IsBusy || _ribCount == value)
                {
                    return;
                }
                _ribCount = value;
                UpdateValidation();
            }
        }
        public int[] RibOptions { get; } = new[] { 1, 2, 3 };
        public bool CanSelectRibs => CanEdit && RibsEnabled;
        public string CapacityText => HasErrors ? "—" :
            _parameters.Capacity.ToString("0.00", _russian) + " мл";
        public bool HasErrors => _errors.Count != 0;
        public bool IsBusy { get; private set; }
        public bool CanEdit => !IsBusy;
        public string StatusMessage { get; private set; } = "";
        private bool HeightsConflict =>
            _parameters.BodyHeight is >= 60 and <= 80 &&
            _errors.ContainsKey(ParameterKey.BodyHeight) &&
            _errors.ContainsKey(ParameterKey.NeckHeight);

        public string ValidationTitle => HeightsConflict
            ? "Нарушена зависимость H1 и h1."
            : HasErrors ? "Проверьте введённые параметры." :
            "Все параметры заданы корректно.";

        public string ValidationSummary
        {
            get
            {
                if (!HasErrors)
                {
                    return string.Empty;
                }
                if (!HeightsConflict)
                {
                    return string.Join(Environment.NewLine,
                        _errors.Values.Distinct());
                }

                bool tooTall = _parameters.NeckHeight > _parameters.MaxNeckHeight;
                string changeNeck = tooTall
                    ? $"Уменьшите h1 до {Format(_parameters.MaxNeckHeight)} мм"
                    : $"Увеличьте h1 до {Format(_parameters.MinNeckHeight)} мм";
                string changeBody = tooTall
                    ? $" или H1 ≥ {Format(_parameters.MinBodyHeight)} мм"
                    : $" или H1 ≤ {Format(_parameters.MaxBodyHeight)} мм";
                string hint = changeNeck +
                    (_parameters.MinBodyHeight <= _parameters.MaxBodyHeight
                    ? changeBody : string.Empty) + ".";
                var otherErrors = _errors.Where(e => e.Key !=
                ParameterKey.BodyHeight && e.Key != ParameterKey.NeckHeight)
                    .Select(e => e.Value).Distinct();
                return string.Join(Environment.NewLine, otherErrors.Prepend(hint));
            }
        }
        public ICommand BuildCommand => _build;
        public ICommand ResetCommand => _reset;
        public string BodyHeightRangeText =>
            Range(_parameters.MinBodyHeight, _parameters.MaxBodyHeight);
        public string NeckHeightRangeText =>
            Range(_parameters.MinNeckHeight, _parameters.MaxNeckHeight);
        public string ThreadRunoutRangeText =>
            Range(_parameters.MinThreadRunout, _parameters.MaxThreadRunout);
        public string NeckDiameterText => Size(_parameters.NeckDiameter);
        public string BodyWallThicknessText => Size(_parameters.BodyWallThickness);
        public string NeckWallThicknessText => Size(_parameters.NeckWallThickness);
        public string BottomThicknessText => Size(_parameters.BottomThickness);
        public string ThreadTurnsText => double.IsFinite(_parameters.ThreadTurns) &&
            _parameters.ThreadTurns > 0 &&
            !_errors.ContainsKey(ParameterKey.ThreadPitch) &&
            !_errors.ContainsKey(ParameterKey.ThreadRunout)
            ? Format(_parameters.ThreadTurns) : "—";

        private static string Format(double value) =>
            value.ToString("0.######", _russian);
        private string Size(double value) =>
            _errors.ContainsKey(ParameterKey.BodyDiameter) ?
            "—" : Format(value) + " мм";
        private static string Range(double min, double max)
        {
            if (!double.IsFinite(min) || !double.IsFinite(max))
            {
                return "—";
            }
            return min > max ? "нет допустимых значений" : $"{Format(min)}–{Format(max)} мм";
        }

        /// <summary>Возвращает ошибки указанного свойства формы.</summary>
        public IEnumerable GetErrors(string? propertyName)
        {
            if (string.IsNullOrEmpty(propertyName))
            {
                return _errors.Values.Distinct().ToArray();
            }
            if (_fields.TryGetValue(propertyName, out var key) &&
                _errors.TryGetValue(key, out var error))
            {
                return new[] { error };
            }
            return Array.Empty<string>();
        }

        /// <summary>Сохраняет введённый текст и обновляет проверку.</summary>
        private void Set(ParameterKey key, string value)
        {
            if (IsBusy || _input[key] == value)
            {
                return;
            }
            _input[key] = value;
            UpdateValidation();
        }

        /// <summary>Восстанавливает исходные параметры.</summary>
        private void ResetParameters()
        {
            _ribsEnabled = false;
            _ribCount = 1;
            var p = new JarParameters();
            _input[ParameterKey.BodyDiameter] = Format(p.BodyDiameter);
            _input[ParameterKey.BodyHeight] = Format(p.BodyHeight);
            _input[ParameterKey.NeckHeight] = Format(p.NeckHeight);
            _input[ParameterKey.ThreadPitch] = Format(p.ThreadPitch);
            _input[ParameterKey.ThreadRunout] = Format(p.ThreadRunout);
            UpdateValidation();
        }

        /// <summary>Пересчитывает параметры и обновляет ошибки.</summary>
        private void UpdateValidation()
        {
            double Read(ParameterKey key) => JarParameters.ReadNumber(_input[key]);
            _parameters = new JarParameters(
                Read(ParameterKey.BodyDiameter),
                Read(ParameterKey.BodyHeight),
                Read(ParameterKey.NeckHeight),
                Read(ParameterKey.ThreadPitch),
                Read(ParameterKey.ThreadRunout),
                RibsEnabled ? RibCount : 0);
            _errors = _parameters.Validate();
            if (RibsEnabled && RibCount < 1)
            {
                _errors[ParameterKey.RibCount] = "Выберите от одного до трёх рёбер.";
            }
            StatusMessage = HeightsConflict && _errors.Count == 2
                ? "ошибка, проверьте высоту корпуса и горлышка."
                : HasErrors ? "ошибка, проверьте выделенные поля." : "параметры заданы корректно.";
            foreach (var field in _fields.Keys)
            {
                ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(field));
            }
            Refresh();
        }

        /// <summary>Уведомляет окно об изменениях.</summary>
        private void Refresh()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
            _build.Refresh();
            _reset.Refresh();
        }

        /// <summary>Запускает построение и обрабатывает его результат.</summary>
        public async Task BuildModel()
        {
            if (IsBusy)
            {
                return;
            }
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
                    catch (Exception ex)
                    {
                        completed.SetException(ex);
                    }
                });
                if (OperatingSystem.IsWindows())
                {
                    thread.SetApartmentState(ApartmentState.STA);
                }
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
}
