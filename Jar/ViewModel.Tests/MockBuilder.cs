namespace Jar.Tests
{
    using Jar.Core;

    /// <summary>Имитирует построение без запуска КОМПАС-3D.</summary>
    internal sealed class MockBuilder : IJarBuilder
    {
        /// <summary>
        /// Параметры последнего вызова или null до первого вызова.
        /// </summary>
        public JarParameters? LastParameters { get; private set; }

        /// <summary>Действие теста при имитации построения.</summary>
        public Action? OnBuild { get; set; }

        /// <summary>
        /// Сохраняет полученные данные и выполняет действие теста.
        /// </summary>
        /// <param name="parameters">
        /// Размеры, переданные моделью представления.
        /// </param>
        public void Build(JarParameters parameters)
        {
            LastParameters = parameters;
            OnBuild?.Invoke();
        }
    }
}
