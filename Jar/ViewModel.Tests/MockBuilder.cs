namespace Jar.Tests
{
    using Jar.Core;

    /// <summary>Имитирует построение без запуска КОМПАС-3D.</summary>
    internal sealed class MockBuilder : IJarBuilder
    {
        public JarParameters? LastParameters { get; private set; }
        public Action? OnBuild { get; set; }

        public void Build(JarParameters parameters)
        {
            LastParameters = parameters;
            OnBuild?.Invoke();
        }
    }
}
