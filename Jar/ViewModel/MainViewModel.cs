namespace Jar.ViewModel
{
    using System.Collections;
    using System.ComponentModel;
    using System.Globalization;
    using System.Windows.Input;
    using Jar.Core;

    /// <summary>Модель представления окна построения банки.</summary>
    public sealed class MainViewModel
        : INotifyPropertyChanged,
            INotifyDataErrorInfo
    {
        /// <summary>Число полей в паре зависимых высот.</summary>
        private const int HeightFieldCount = 2;

        /// <summary>
        /// Русская культура для отображения десятичных дробей.
        /// </summary>
        private static readonly CultureInfo _russian =
            CultureInfo.GetCultureInfo("ru-RU");

        /// <summary>
        /// Связь имён свойств WPF с ключами проверяемых параметров.
        /// </summary>
        private static readonly Dictionary<string, ParameterKey> _fields =
            new Dictionary<string, ParameterKey>()
            {
                [nameof(BodyDiameterText)] = ParameterKey.BodyDiameter,
                [nameof(BodyHeightText)] = ParameterKey.BodyHeight,
                [nameof(NeckHeightText)] = ParameterKey.NeckHeight,
                [nameof(ThreadPitchText)] = ParameterKey.ThreadPitch,
                [nameof(ThreadRunoutText)] = ParameterKey.ThreadRunout,
                [nameof(RibCount)] = ParameterKey.RibCount,
            };

        /// <summary>Текст полей до преобразования в числа.</summary>
        private readonly Dictionary<ParameterKey, string> _input =
            new Dictionary<ParameterKey, string>();

        /// <summary>Построитель, получающий проверенные размеры.</summary>
        private readonly IJarBuilder _builder;

        /// <summary>Команда создания детали.</summary>
        private readonly RelayCommand _build;

        /// <summary>Команда восстановления исходных значений.</summary>
        private readonly RelayCommand _reset;

        /// <summary>Текущие ошибки по ключам параметров.</summary>
        private Dictionary<ParameterKey, string> _errors =
            new Dictionary<ParameterKey, string>();

        /// <summary>
        /// Последний набор размеров, включая ошибочные значения.
        /// </summary>
        private JarParameters _parameters = new JarParameters();

        /// <summary>Признак включения наружных рёбер.</summary>
        private bool _ribsEnabled;

        /// <summary>Выбранное число рёбер при установленном флажке.</summary>
        private int _ribCount = JarParameters.MinRibs;

        /// <summary>Создаёт команды и заполняет форму.</summary>
        /// <param name="builder">
        /// Построитель детали или его тестовая реализация.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Построитель не задан.
        /// </exception>
        public MainViewModel(IJarBuilder builder)
        {
            _builder =
                builder ?? throw new ArgumentNullException(nameof(builder));
            _build = new RelayCommand(
                async () => await BuildModel(),
                () => !IsBusy && !HasErrors);
            _reset = new RelayCommand(ResetParameters, () => !IsBusy);
            ResetParameters();
        }

        /// <summary>Уведомляет окно об изменении значений свойств.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Уведомляет WPF об изменении ошибок поля.</summary>
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

        /// <summary>Передаёт окну описание ошибки построения.</summary>
        public event Action<string>? BuildFailed;

        /// <summary>Текст поля диаметра корпуса D1.</summary>
        public string BodyDiameterText
        {
            get => _input[ParameterKey.BodyDiameter];
            set => Set(ParameterKey.BodyDiameter, value);
        }

        /// <summary>Текст поля высоты корпуса H1.</summary>
        public string BodyHeightText
        {
            get => _input[ParameterKey.BodyHeight];
            set => Set(ParameterKey.BodyHeight, value);
        }

        /// <summary>Текст поля высоты горлышка h1.</summary>
        public string NeckHeightText
        {
            get => _input[ParameterKey.NeckHeight];
            set => Set(ParameterKey.NeckHeight, value);
        }

        /// <summary>Текст поля шага резьбы P.</summary>
        public string ThreadPitchText
        {
            get => _input[ParameterKey.ThreadPitch];
            set => Set(ParameterKey.ThreadPitch, value);
        }

        /// <summary>Текст поля сбега резьбы c.</summary>
        public string ThreadRunoutText
        {
            get => _input[ParameterKey.ThreadRunout];
            set => Set(ParameterKey.ThreadRunout, value);
        }

        /// <summary>Включает построение кольцевых рёбер.</summary>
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

        /// <summary>Выбранное количество рёбер.</summary>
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

        /// <summary>Допустимые значения для списка рёбер.</summary>
        public int[] RibOptions { get; } =
            Enumerable
                .Range(
                    JarParameters.MinRibs,
                    JarParameters.MaxRibs - JarParameters.MinRibs + 1)
                .ToArray();

        /// <summary>Доступность выбора числа рёбер.</summary>
        public bool CanSelectRibs => CanEdit && RibsEnabled;

        /// <summary>
        /// Вместимость в миллилитрах или прочерк при ошибке.
        /// </summary>
        public string CapacityText =>
            HasErrors
                ? "—"
                : _parameters.Capacity.ToString("0.00", _russian) + " мл";

        /// <summary>Признак наличия хотя бы одной ошибки ввода.</summary>
        public bool HasErrors => _errors.Count != 0;

        /// <summary>Признак выполнения построения.</summary>
        public bool IsBusy { get; private set; }

        /// <summary>Доступность редактирования параметров.</summary>
        public bool CanEdit => !IsBusy;

        /// <summary>Текст строки состояния окна.</summary>
        public string StatusMessage { get; private set; } = string.Empty;

        /// <summary>Заголовок сообщения о результате проверки.</summary>
        public string ValidationTitle =>
            HeightsConflict ? "Нарушена зависимость H1 и h1."
            : HasErrors ? "Проверьте введённые параметры."
            : "Все параметры заданы корректно.";

        /// <summary>
        /// Перечень ошибок с подсказкой для связанных высот.
        /// </summary>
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
                    return string.Join(
                        Environment.NewLine,
                        _errors.Values.Distinct());
                }

                bool tooTall =
                    _parameters.NeckHeight > _parameters.MaxNeckHeight;
                double limit = tooTall
                    ? _parameters.MaxNeckHeight
                    : _parameters.MinNeckHeight;
                string changeNeck = tooTall
                    ? $"Уменьшите h1 до {Format(limit)} мм"
                    : $"Увеличьте h1 до {Format(limit)} мм";
                string changeBody = tooTall
                    ? $" или H1 ≥ {Format(_parameters.MinBodyHeight)} мм"
                    : $" или H1 ≤ {Format(_parameters.MaxBodyHeight)} мм";
                string hint =
                    changeNeck
                    + (
                        _parameters.MinBodyHeight <= _parameters.MaxBodyHeight
                            ? changeBody
                            : string.Empty)
                    + ".";
                var otherErrors = _errors
                    .Where(error =>
                        error.Key != ParameterKey.BodyHeight
                        && error.Key != ParameterKey.NeckHeight)
                    .Select(error => error.Value)
                    .Distinct();
                return string.Join(
                    Environment.NewLine,
                    otherErrors.Prepend(hint));
            }
        }

        /// <summary>Команда построения по данным формы.</summary>
        public ICommand BuildCommand => _build;

        /// <summary>Команда возврата к исходным размерам.</summary>
        public ICommand ResetCommand => _reset;

        /// <summary>
        /// Допустимая высота корпуса для текущего горлышка.
        /// </summary>
        public string BodyHeightRangeText =>
            Range(_parameters.MinBodyHeight, _parameters.MaxBodyHeight);

        /// <summary>
        /// Допустимая высота горлышка для текущего корпуса.
        /// </summary>
        public string NeckHeightRangeText =>
            Range(_parameters.MinNeckHeight, _parameters.MaxNeckHeight);

        /// <summary>Допустимый сбег для текущего шага резьбы.</summary>
        public string ThreadRunoutRangeText =>
            Range(_parameters.MinThreadRunout, _parameters.MaxThreadRunout);

        /// <summary>
        /// Расчётный диаметр горлышка с единицей измерения.
        /// </summary>
        public string NeckDiameterText => Size(_parameters.NeckDiameter);

        /// <summary>Толщина стенки корпуса в миллиметрах.</summary>
        public string BodyWallThicknessText =>
            Size(_parameters.BodyWallThickness);

        /// <summary>Толщина стенки горлышка в миллиметрах.</summary>
        public string NeckWallThicknessText =>
            Size(_parameters.NeckWallThickness);

        /// <summary>Толщина дна в миллиметрах.</summary>
        public string BottomThicknessText =>
            Size(_parameters.BottomThickness);

        /// <summary>
        /// Число витков или прочерк при неверных параметрах резьбы.
        /// </summary>
        public string ThreadTurnsText =>
            double.IsFinite(_parameters.ThreadTurns)
            && _parameters.ThreadTurns > 0
            && !_errors.ContainsKey(ParameterKey.ThreadPitch)
            && !_errors.ContainsKey(ParameterKey.ThreadRunout)
                ? Format(_parameters.ThreadTurns)
                : "—";

        /// <summary>Признак нарушения зависимости между H1 и h1.</summary>
        private bool HeightsConflict =>
            _parameters.BodyHeight >= JarParameters.LowerBodyHeight
            && _parameters.BodyHeight <= JarParameters.UpperBodyHeight
            && _errors.ContainsKey(ParameterKey.BodyHeight)
            && _errors.ContainsKey(ParameterKey.NeckHeight);

        /// <summary>Возвращает сообщения об ошибках формы.</summary>
        /// <param name="propertyName">
        /// Имя свойства или пустое значение для всей формы.
        /// </param>
        /// <returns>
        /// Ошибки выбранного поля или все сообщения без повторов.
        /// </returns>
        public IEnumerable GetErrors(string? propertyName)
        {
            if (string.IsNullOrEmpty(propertyName))
            {
                return _errors.Values.Distinct().ToArray();
            }

            if (
                _fields.TryGetValue(propertyName, out var key)
                && _errors.TryGetValue(key, out var error))
            {
                return new[] { error };
            }

            return Array.Empty<string>();
        }

        /// <summary>
        /// Проверяет параметры и запускает построение в отдельном потоке STA.
        /// </summary>
        /// <returns>
        /// Задача, завершаемая после обработки результата операции.
        /// </returns>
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
                var completed = new TaskCompletionSource(
                    TaskCreationOptions.RunContinuationsAsynchronously);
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

        /// <summary>
        /// Форматирует число с точностью до шести десятичных знаков.
        /// </summary>
        /// <param name="value">Расчётное значение.</param>
        /// <returns>Число с десятичной запятой.</returns>
        private static string Format(double value) =>
            value.ToString("0.######", _russian);

        /// <summary>Форматирует допустимый диапазон размеров.</summary>
        /// <param name="min">Нижняя граница, мм.</param>
        /// <param name="max">Верхняя граница, мм.</param>
        /// <returns>
        /// Диапазон, сообщение о пустом интервале или прочерк.
        /// </returns>
        private static string Range(double min, double max)
        {
            if (!double.IsFinite(min) || !double.IsFinite(max))
            {
                return "—";
            }

            return min > max
                ? "нет допустимых значений"
                : $"{Format(min)}–{Format(max)} мм";
        }

        /// <summary>
        /// Форматирует размер, зависящий от диаметра корпуса.
        /// </summary>
        /// <param name="value">Размер в миллиметрах.</param>
        /// <returns>Размер с единицей измерения или прочерк.</returns>
        private string Size(double value) =>
            _errors.ContainsKey(ParameterKey.BodyDiameter)
                ? "—"
                : Format(value) + " мм";

        /// <summary>Сохраняет изменённый текст и проверяет форму.</summary>
        /// <param name="key">Ключ редактируемого параметра.</param>
        /// <param name="value">Новое содержимое поля.</param>
        private void Set(ParameterKey key, string value)
        {
            if (IsBusy || _input[key] == value)
            {
                return;
            }

            _input[key] = value;
            UpdateValidation();
        }

        /// <summary>
        /// Восстанавливает исходные размеры и отключает рёбра.
        /// </summary>
        private void ResetParameters()
        {
            _ribsEnabled = false;
            _ribCount = JarParameters.MinRibs;
            var defaults = new JarParameters();
            _input[ParameterKey.BodyDiameter] = Format(defaults.BodyDiameter);
            _input[ParameterKey.BodyHeight] = Format(defaults.BodyHeight);
            _input[ParameterKey.NeckHeight] = Format(defaults.NeckHeight);
            _input[ParameterKey.ThreadPitch] = Format(defaults.ThreadPitch);
            _input[ParameterKey.ThreadRunout] = Format(defaults.ThreadRunout);
            UpdateValidation();
        }

        /// <summary>
        /// Создаёт набор параметров и обновляет ошибки всех полей.
        /// </summary>
        private void UpdateValidation()
        {
            double Read(ParameterKey key) =>
                JarParameters.ReadNumber(_input[key]);
            _parameters = new JarParameters(
                Read(ParameterKey.BodyDiameter),
                Read(ParameterKey.BodyHeight),
                Read(ParameterKey.NeckHeight),
                Read(ParameterKey.ThreadPitch),
                Read(ParameterKey.ThreadRunout),
                RibsEnabled ? RibCount : JarParameters.NoRibs);
            _errors = _parameters.Validate();
            if (RibsEnabled && RibCount < JarParameters.MinRibs)
            {
                _errors[ParameterKey.RibCount] =
                    "Выберите от одного до трёх рёбер.";
            }

            StatusMessage =
                HeightsConflict && _errors.Count == HeightFieldCount
                    ? "ошибка, проверьте высоту корпуса и горлышка."
                : HasErrors ? "ошибка, проверьте выделенные поля."
                : "параметры заданы корректно.";
            foreach (var field in _fields.Keys)
            {
                ErrorsChanged?.Invoke(
                    this,
                    new DataErrorsChangedEventArgs(field));
            }

            Refresh();
        }

        /// <summary>
        /// Уведомляет окно об изменении свойств и доступности команд.
        /// </summary>
        private void Refresh()
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(string.Empty));
            _build.Refresh();
            _reset.Refresh();
        }
    }
}
