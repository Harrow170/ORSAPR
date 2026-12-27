namespace StressTesting
{
    using System;
    using System.Globalization;
    using System.IO;
    using System.Text;
    using Jar.Core;
    using Jar.Wrapper;

    /// <summary>Серия построений со стандартными размерами.</summary>
    internal static class Program
    {
        /// <summary>Масштаб для усечения результатов до тысячных.</summary>
        private const decimal DisplayScale = 1000m;

        /// <summary>Завершить цикл после текущей детали.</summary>
        private static volatile bool _stopRequested;

        /// <summary>Запускает замеры на одном STA-потоке.</summary>
        /// <param name="args">Необязательное число построений.</param>
        /// <returns>Нулевой код при штатном завершении.</returns>
        [STAThread]
        private static int Main(string[] args)
        {
            int limit = 0;
            if (
                args.Length > 1
                || (
                    args.Length == 1
                    && (!int.TryParse(args[0], out limit) || limit <= 0)))
            {
                Console.Error.WriteLine("Задайте число моделей больше 0.");
                return 2;
            }

            Console.CancelKeyPress += (_, eventArgs) =>
            {
                eventArgs.Cancel = true;
                _stopRequested = true;
            };

            try
            {
                Run(limit);
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(
                    $"Ошибка замера. {exception.Message}");
                return 1;
            }
        }

        /// <summary>Выполняет серию до лимита или Ctrl+C.</summary>
        /// <param name="limit">Ноль означает серию без лимита.</param>
        private static void Run(int limit)
        {
            var builder = new JarBuilder();
            var parameters = new JarParameters();

            var directory = Directory.CreateDirectory("TestResults");
            string fileName =
                $"stress-{DateTime.Now:yyyyMMdd-HHmmss-fff}.csv";
            string path = Path.Combine(directory.FullName, fileName);
            string statusPath = Path.ChangeExtension(path, ".log");
            using var file = new FileStream(
                path,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.Read);
            using var log = new StreamWriter(file, Encoding.UTF8)
            {
                AutoFlush = true,
            };
            using var statusFile = new FileStream(
                statusPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.Read);
            using var status = new StreamWriter(statusFile, Encoding.UTF8)
            {
                AutoFlush = true,
            };
            Console.WriteLine($"Файл измерений — {path}");
            Console.WriteLine($"Журнал — {statusPath}");
            Console.WriteLine("Для остановки нажмите Ctrl+C.");

            status.WriteLine($"Начало {DateTimeOffset.Now:O}");
            status.WriteLine(limit == 0 ? "Без лимита" : $"Лимит {limit}");
            status.WriteLine($"Параметры: {parameters}");
            status.WriteLine(
                "Время от подключения до перестроения, без закрытия.");
            status.WriteLine(
                "ЦП за цикл с закрытием, ОЗУ после закрытия.");
            long count = 0;
            string stage = "запись заголовка";
            try
            {
                log.WriteLine("Модель;Время (мс);ОЗУ (ГиБ);Загрузка ЦП (%)");
                while (!_stopRequested && (limit == 0 || count < limit))
                {
                    status.WriteLine(
                        $"{DateTimeOffset.Now:O} Начало попытки {count + 1}");
                    stage = "чтение счётчиков до построения";
                    var start = SystemMetrics.ReadCpuTimes();
                    stage = "построение и закрытие детали";
                    TimeSpan duration = builder.MeasureBuild(parameters);
                    stage = "чтение счётчиков после закрытия";
                    var end = SystemMetrics.ReadCpuTimes();
                    decimal? load = SystemMetrics.CalculateCpuLoad(
                        start,
                        end);
                    decimal memory = SystemMetrics.ReadUsedMemory();
                    decimal milliseconds =
                        (decimal)duration.Ticks
                        / TimeSpan.TicksPerMillisecond;
                    string time = Format(milliseconds);
                    string cpu = load is decimal value
                        ? Format(value)
                        : string.Empty;

                    stage = "запись результатов";
                    log.WriteLine(
                        $"{count + 1};{time};{Format(memory)};{cpu}");
                    count++;
                    stage = "вывод в консоль";
                    Console.WriteLine($"Модель {count} за {time} мс");
                }
            }
            catch (Exception exception)
            {
                status.WriteLine($"{DateTimeOffset.Now:O} Сбой: {stage}");
                status.WriteLine($"Завершено замеров: {count}");
                status.WriteLine(exception);
                throw;
            }

            string reason = _stopRequested ? "Ctrl+C" : "достигнут лимит";
            status.WriteLine(
                $"{DateTimeOffset.Now:O} Остановка: {reason}. "
                    + $"Завершено замеров: {count}");
        }

        /// <summary>Отбрасывает знаки после тысячных.</summary>
        /// <param name="value">Результат измерения.</param>
        /// <returns>Десятичное число для CSV.</returns>
        private static string Format(decimal value)
        {
            decimal truncated =
                decimal.Truncate(value * DisplayScale) / DisplayScale;
            var culture = CultureInfo.GetCultureInfo("ru-RU");
            return string.Create(culture, $"{truncated}");
        }
    }
}
