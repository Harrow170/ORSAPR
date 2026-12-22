namespace Jar.Wrapper
{
    using Jar.Core;

    /// <summary>Задаёт последовательность построения банки.</summary>
    public sealed class JarBuilder : IJarBuilder
    {
        // Для каждого построения создаётся отдельный сеанс. Все вызовы COM выполняются в вызывающем STA-потоке.
        /// <summary>Создаёт деталь по проверенным параметрам.</summary>
        public void Build(JarParameters p)
        {
            var errors = p.Validate();
            if (errors.Count != 0)
            {
                throw new ArgumentException(string.Join(Environment.NewLine, errors.Values.Distinct()));
            }

            var cad = new Kompas3DWrapper();
            string stage = "подключение к КОМПАС-3D";
            try
            {
                cad.Connect();
                stage = "создание документа детали";
                cad.CreatePart();
                stage = "дно";
                cad.ExtrudeRing("Дно", 0, p.BodyDiameter / 2, 0, p.BottomThickness);
                stage = "стенки корпуса";
                cad.ExtrudeRing("Корпус", p.BottomThickness, p.BodyDiameter / 2,
                    p.BodyDiameter / 2 - p.BodyWallThickness, p.BodyHeight - p.BottomThickness);
                for (int index = 0; index < p.RibCount; index++)
                {
                    stage = $"ребро жёсткости {index + 1}";
                    cad.ExtrudeRing($"Ребро {index + 1}", p.GetRibStart(index),
                        p.RibOuterRadius, p.RibInnerRadius, p.RibHeight);
                }
                stage = "горлышко";
                cad.ExtrudeRing("Горлышко", p.BodyHeight, p.NeckDiameter / 2,
                    p.NeckDiameter / 2 - p.NeckWallThickness, p.NeckHeight);
                stage = "наружная резьба";
                cad.CreateThread(p.NeckDiameter, p.BodyHeight + 0.5 + p.ThreadRunout,
                    p.ThreadPitch, p.ThreadTurns);
                stage = "перестроение детали";
                cad.Finish();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Этап «{stage}». {ex.Message}", ex);
            }
        }
    }
}
