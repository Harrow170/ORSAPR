namespace Jar.Wrapper
{
    using System.Diagnostics;
    using Jar.Core;

    /// <summary>Задаёт последовательность построения банки.</summary>
    public sealed class JarBuilder : IJarBuilder
    {
        /// <summary>Строит банку и оставляет документ открытым.</summary>
        /// <param name="parameters">Размеры банки и число рёбер.</param>
        /// <exception cref="ArgumentException">
        /// Размеры не прошли проверку.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Операция САПР завершилась ошибкой.
        /// </exception>
        public void Build(JarParameters parameters)
        {
            BuildPart(parameters, closeAfterBuild: false);
        }

        /// <summary>
        /// Строит и закрывает тестовую деталь в вызывающем потоке STA.
        /// </summary>
        /// <param name="parameters">Параметры очередной модели.</param>
        /// <returns>
        /// Время от подключения до перестроения без закрытия.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Размеры не прошли проверку.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Операция САПР завершилась ошибкой.
        /// </exception>
        /// <exception cref="AggregateException">
        /// Ошибки построения и аварийного закрытия.
        /// </exception>
        public TimeSpan MeasureBuild(JarParameters parameters)
        {
            return BuildPart(parameters, closeAfterBuild: true);
        }

        /// <summary>
        /// Выполняет операции API в порядке построения детали.
        /// </summary>
        /// <param name="parameters">Геометрия банки.</param>
        /// <param name="closeAfterBuild">
        /// Закрывать ли созданный документ после замера.
        /// </param>
        /// <returns>Длительность построения без закрытия.</returns>
        /// <exception cref="ArgumentException">
        /// Размеры не прошли проверку.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Операция САПР завершилась ошибкой.
        /// </exception>
        /// <exception cref="AggregateException">
        /// Не удалось закрыть деталь после ошибки.
        /// </exception>
        private static TimeSpan BuildPart(
            JarParameters parameters,
            bool closeAfterBuild)
        {
            var errors = parameters.Validate();
            if (errors.Count != 0)
            {
                string message = string.Join(
                    Environment.NewLine,
                    errors.Values.Distinct());
                throw new ArgumentException(message);
            }

            double bodyRadius = parameters.BodyDiameter / 2;
            double neckRadius = parameters.NeckDiameter / 2;
            var cad = new Kompas3DWrapper();
            string stage = "подключение к КОМПАС-3D";
            try
            {
                long start = Stopwatch.GetTimestamp();
                cad.Connect();
                stage = "создание документа детали";
                cad.CreatePart();
                stage = "дно";
                cad.ExtrudeRing(
                    "Дно",
                    0,
                    bodyRadius,
                    0,
                    parameters.BottomThickness);

                stage = "стенки корпуса";
                cad.ExtrudeRing(
                    "Корпус",
                    parameters.BottomThickness,
                    bodyRadius,
                    bodyRadius - parameters.BodyWallThickness,
                    parameters.BodyHeight - parameters.BottomThickness);

                for (int index = 0; index < parameters.RibCount; index++)
                {
                    stage = $"ребро жёсткости {index + 1}";
                    cad.ExtrudeRing(
                        $"Ребро {index + 1}",
                        parameters.GetRibStart(index),
                        parameters.RibOuterRadius,
                        parameters.RibInnerRadius,
                        parameters.RibHeight);
                }

                stage = "горлышко";
                cad.ExtrudeRing(
                    "Горлышко",
                    parameters.BodyHeight,
                    neckRadius,
                    neckRadius - parameters.NeckWallThickness,
                    parameters.NeckHeight);

                stage = "наружная резьба";
                double threadStart = parameters.BodyHeight
                    + JarParameters.ThreadEndMargin
                    + parameters.ThreadRunout;
                cad.CreateThread(
                    parameters.NeckDiameter,
                    threadStart,
                    parameters.ThreadPitch,
                    parameters.ThreadTurns);

                stage = "перестроение детали";
                cad.Finish(updateScale: !closeAfterBuild);
                TimeSpan duration = Stopwatch.GetElapsedTime(start);
                if (closeAfterBuild)
                {
                    stage = "закрытие тестовой детали";
                    cad.ClosePart();
                }

                return duration;
            }
            catch (Exception ex)
            {
                if (closeAfterBuild)
                {
                    try
                    {
                        cad.Abort();
                    }
                    catch (Exception cleanup)
                    {
                        throw new AggregateException(
                            $"Этап «{stage}». {ex.Message} "
                                + $"Ошибка закрытия: {cleanup.Message}",
                            ex,
                            cleanup);
                    }
                }

                throw new InvalidOperationException(
                    $"Этап «{stage}». {ex.Message}",
                    ex);
            }
            finally
            {
                cad.Detach();
            }
        }
    }
}
