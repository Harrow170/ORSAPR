namespace Jar.Core
{
    /// <summary>Построитель модели банки.</summary>
    public interface IJarBuilder
    {
        /// <summary>Строит модель по заданным параметрам.</summary>
        /// <param name="parameters">Размеры банки.</param>
        void Build(JarParameters parameters);
    }
}
