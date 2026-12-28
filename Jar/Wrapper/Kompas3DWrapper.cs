namespace Jar.Wrapper
{
    using System.Runtime.InteropServices;
    using Kompas6API5;
    using Kompas6Constants3D;
    //TODO: RSDN
    /// <summary>Операции API 5 с документом одной банки.</summary>
    internal sealed class Kompas3DWrapper
    {
        /// <summary>Код COM для отсутствующего активного объекта.</summary>
        private const int ObjectUnavailable = unchecked((int)0x800401E3);

        /// <summary>Код основной линии на эскизе.</summary>
        private const short MainLineStyle = 1;

        /// <summary>Прямое направление выдавливания.</summary>
        private const short Normal = (short)Direction_Type.dtNormal;

        /// <summary>Выдавливание на заданную глубину.</summary>
        private const short Blind = (short)End_Type.etBlind;

        /// <summary>Режим задания спирали шагом и числом витков.</summary>
        private const int PitchAndTurns = 0;

        /// <summary>Режим задания диаметра цилиндрической спирали.</summary>
        private const int DiameterMode = 0;

        /// <summary>
        /// Режим перемещения профиля при кинематическом приклеивании.
        /// </summary>
        private const int ProfileShift = 1;

        /// <summary>Команда показа всей детали.</summary>
        private const int ZoomAll = 2;

        /// <summary>
        /// Допуск отклонения начала спирали от плоскости эскиза, мм.
        /// </summary>
        private const double PlaneTolerance = 0.0001;

        /// <summary>
        /// Глубина входа основания профиля в горлышко в долях шага.
        /// </summary>
        private const double RootDepthRatio = 0.08;

        /// <summary>
        /// Высота вершины профиля над горлышком в долях шага.
        /// </summary>
        private const double CrestHeightRatio = 0.35;

        /// <summary>Половина осевой ширины профиля в долях шага.</summary>
        private const double HalfWidthRatio = 0.25;

        /// <summary>Приложение КОМПАС‑3D текущего сеанса.</summary>
        private KompasObject _application = null!;

        /// <summary>Документ создаваемой детали.</summary>
        private ksDocument3D _document = null!;

        /// <summary>Главный компонент банки.</summary>
        private ksPart _part = null!;

        /// <summary>
        /// Разрешает закрытие только успешно созданного документа.
        /// </summary>
        private bool _createdHere;

        /// <summary>Подключается к активной САПР или запускает её.</summary>
        /// <exception cref="InvalidOperationException">
        /// API не зарегистрирован или запуск не удался.
        /// </exception>
        public void Connect()
        {
            var type =
                Type.GetTypeFromProgID("KOMPAS.Application.5")
                ?? throw new InvalidOperationException(
                    "Не зарегистрирован API 5. "
                        + "Проверьте установку КОМПАС-3D v22 x64.");
            Guid id = type.GUID;
            int hr = GetActiveObject(
                ref id,
                IntPtr.Zero,
                out object instance);
            if (hr == ObjectUnavailable)
            {
                instance =
                    Activator.CreateInstance(type)
                    ?? throw new InvalidOperationException(
                        "Не удалось запустить КОМПАС-3D.");
            }
            else
            {
                Marshal.ThrowExceptionForHR(hr);
            }

            _application = (KompasObject)instance;
            _application.Visible = true;
        }

        /// <summary>
        /// Создаёт документ и получает его главный компонент.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Создание документа отклонено САПР.
        /// </exception>
        public void CreatePart()
        {
            _document = (ksDocument3D)_application.Document3D();
            Check(_document.Create(false, true), "Создание детали");
            _createdHere = true;
            _part = (ksPart)_document.GetPart((short)Part_Type.pTop_Part);
            _part.name = "Банка";
        }

        /// <summary>
        /// Формирует дно или приклеивает кольцевое сечение.
        /// </summary>
        /// <param name="name">Название операции в дереве модели.</param>
        /// <param name="z">
        /// Высота плоскости эскиза над основанием, мм.
        /// </param>
        /// <param name="outer">Наружный радиус, мм.</param>
        /// <param name="inner">
        /// Внутренний радиус в мм. Ноль задаёт сплошное дно.
        /// </param>
        /// <param name="depth">Глубина выдавливания, мм.</param>
        /// <exception cref="InvalidOperationException">
        /// Ошибка эскиза или выдавливания.
        /// </exception>
        public void ExtrudeRing(
            string name,
            double z,
            double outer,
            double inner,
            double depth)
        {
            var sketch = Sketch(
                PlaneAt(z),
                $"Сечение: {name}",
                (editor, _) =>
                {
                    Check(
                        editor.ksCircle(0, 0, outer, MainLineStyle) != 0,
                        "Наружный контур");
                    if (inner > 0)
                    {
                        Check(
                            editor.ksCircle(0, 0, inner, MainLineStyle) != 0,
                            "Внутренний контур");
                    }
                });
            bool isBase = inner == 0;
            var op = New(
                isBase
                    ? Obj3dType.o3d_baseExtrusion
                    : Obj3dType.o3d_bossExtrusion,
                name);
            if (isBase)
            {
                var def = (ksBaseExtrusionDefinition)op.GetDefinition();
                def.directionType = Normal;
                Check(def.SetSketch(sketch), "Эскиз дна");
                Check(
                    def.SetSideParam(true, Blind, depth, 0, false),
                    "Толщина дна");
            }
            else
            {
                var def = (ksBossExtrusionDefinition)op.GetDefinition();
                def.directionType = Normal;
                Check(def.SetSketch(sketch), "Кольцевой эскиз");
                Check(
                    def.SetSideParam(true, Blind, depth, 0, false),
                    "Глубина приклеивания");
            }

            Check(op.Create(), name);
        }

        /// <summary>
        /// Перемещает треугольный профиль вдоль спирали на горлышке.
        /// </summary>
        /// <param name="diameter">Диаметр горлышка, мм.</param>
        /// <param name="z">Высота начала спирали, мм.</param>
        /// <param name="pitch">Шаг резьбы, мм.</param>
        /// <param name="turns">Число витков с дробной частью.</param>
        /// <exception cref="InvalidOperationException">
        /// Не удалось построить спираль, профиль или резьбу.
        /// </exception>
        public void CreateThread(
            double diameter,
            double z,
            double pitch,
            double turns)
        {
            var helix = New(
                Obj3dType.o3d_cylindricSpiral,
                "Траектория резьбы");
            var spiral = (ksCylindricSpiralDefinition)helix.GetDefinition();
            Check(spiral.SetPlane(PlaneAt(z)), "Плоскость спирали");
            Check(spiral.SetLocation(0, 0), "Ось спирали");
            spiral.buildDir = true;
            spiral.turnDir = false;
            spiral.buildMode = PitchAndTurns;
            spiral.diamType = DiameterMode;
            spiral.diam = diameter;
            spiral.step = pitch;
            spiral.turn = turns;
            spiral.firstAngle = 0;
            Check(helix.Create(), "Цилиндрическая спираль");

            var curve = (ksCurve3D)spiral.GetCurve3D();
            Check(
                curve.GetPoint(
                    curve.GetParamMin(),
                    out double x,
                    out double y,
                    out double startZ),
                "Начало траектории");

            // Выбираем осевую плоскость через начало спирали.
            bool alongX = Math.Abs(x) >= Math.Abs(y);
            double lateral = alongX ? y : x;
            if (Math.Abs(lateral) > PlaneTolerance)
            {
                throw new InvalidOperationException(
                    "Начало спирали вне базовой меридиональной плоскости.");
            }

            var plane =
                (ksEntity)_part.GetDefaultEntity(
                    (short)(
                        alongX
                            ? Obj3dType.o3d_planeXOZ
                            : Obj3dType.o3d_planeYOZ));
            var profile = Sketch(
                plane,
                "Треугольный профиль резьбы",
                (editor, def) =>
                {
                    var surface = (ksSurface)def.GetSurface();
                    var planeParam = (ksPlaneParam)surface.GetSurfaceParam();
                    var placement = (ksPlacement)planeParam.GetPlacement();
                    var radius = diameter / 2;
                    (double X, double Y) Project(
                        double radialOffset,
                        double axialOffset)
                    {
                        double scale = (radius + radialOffset) / radius;
                        Check(
                            placement.PointProjection(
                                x * scale,
                                y * scale,
                                startZ + axialOffset,
                                out double u,
                                out double v),
                            "Координаты профиля");
                        return (u, v);
                    }

                    var lower = Project(
                        -RootDepthRatio * pitch,
                        -HalfWidthRatio * pitch);
                    var crest = Project(CrestHeightRatio * pitch, 0);
                    var upper = Project(
                        -RootDepthRatio * pitch,
                        HalfWidthRatio * pitch);
                    void Edge(
                        (double X, double Y) a,
                        (double X, double Y) b) =>
                        Check(
                            editor.ksLineSeg(
                                a.X,
                                a.Y,
                                b.X,
                                b.Y,
                                MainLineStyle) != 0,
                            "Сторона профиля");
                    Edge(lower, crest);
                    Edge(crest, upper);
                    Edge(upper, lower);
                });
            var sweep = New(Obj3dType.o3d_bossEvolution, "Наружная резьба");
            var evolution = (ksBossEvolutionDefinition)sweep.GetDefinition();
            Check(evolution.SetSketch(profile), "Сечение резьбы");
            evolution.sketchShiftType = ProfileShift;
            var path = (ksEntityCollection)evolution.PathPartArray();
            Check(path.Add(helix), "Траектория кинематического приклеивания");
            Check(sweep.Create(), "Кинематическое приклеивание резьбы");
        }

        /// <summary>Перестраивает созданную деталь.</summary>
        /// <param name="updateScale">
        /// Показать ли деталь целиком после перестроения.
        /// </param>
        /// <exception cref="InvalidOperationException">
        /// Ошибка перестроения документа.
        /// </exception>
        public void Finish(bool updateScale)
        {
            Check(_document.RebuildDocument(), "Перестроение");
            if (updateScale)
            {
                _document.ZoomPrevNextOrAll(ZoomAll);
            }
        }

        /// <summary>Закрывает только документ текущего построения.</summary>
        /// <exception cref="InvalidOperationException">
        /// Документ не создан или САПР отказала в закрытии.
        /// </exception>
        public void ClosePart()
        {
            if (!_createdHere)
            {
                throw new InvalidOperationException(
                    "Тестовая деталь не создана.");
            }

            // После ошибки COM повторно документ не закрываем.
            _createdHere = false;
            Check(_document.close(), "Закрытие тестовой детали");
        }

        /// <summary>
        /// Пытается закрыть незавершённую тестовую деталь после сбоя.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Не удалось закрыть документ.
        /// </exception>
        public void Abort()
        {
            if (_createdHere)
            {
                ClosePart();
            }
        }

        /// <summary>
        /// Сбрасывает ссылки на объекты API без завершения работы САПР.
        /// </summary>
        public void Detach()
        {
            _createdHere = false;
            _part = null!;
            _document = null!;
            _application = null!;
        }

        /// <summary>
        /// Ищет работающий сервер автоматизации по идентификатору класса.
        /// </summary>
        /// <param name="clsid">Идентификатор COM-класса.</param>
        /// <param name="reserved">
        /// Зарезервированный нулевой указатель.
        /// </param>
        /// <param name="instance">Полученный объект приложения.</param>
        /// <returns>Код результата HRESULT.</returns>
        [DllImport("oleaut32.dll", PreserveSig = true)]
        private static extern int GetActiveObject(
            ref Guid clsid,
            IntPtr reserved,
            [MarshalAs(UnmanagedType.IUnknown)] out object instance);

        /// <summary>Проверяет результат вызова API.</summary>
        /// <param name="success">Признак успешного завершения.</param>
        /// <param name="operation">Название операции для диагностики.</param>
        /// <exception cref="InvalidOperationException">
        /// Операция не выполнена.
        /// </exception>
        private static void Check(bool success, string operation)
        {
            if (!success)
            {
                throw new InvalidOperationException(
                    $"КОМПАС-3D не выполнил операцию «{operation}».");
            }
        }

        /// <summary>Создаёт именованный объект главного компонента.</summary>
        /// <param name="type">Тип объекта API 5.</param>
        /// <param name="name">Имя в дереве детали.</param>
        /// <returns>Объект до настройки его параметров.</returns>
        private ksEntity New(Obj3dType type, string name)
        {
            var entity = (ksEntity)_part.NewEntity((short)type);
            entity.name = name;
            return entity;
        }

        /// <summary>
        /// Выбирает базовую или создаёт смещённую плоскость.
        /// </summary>
        /// <param name="z">Смещение от XOY, мм.</param>
        /// <returns>Плоскость на заданной высоте.</returns>
        private ksEntity PlaneAt(double z)
        {
            var xy = (ksEntity)_part.GetDefaultEntity(
                (short)Obj3dType.o3d_planeXOY);
            if (z == 0)
            {
                return xy;
            }

            var plane = New(
                Obj3dType.o3d_planeOffset,
                $"Плоскость Z = {z:G6} мм");
            var def = (ksPlaneOffsetDefinition)plane.GetDefinition();
            Check(def.SetPlane(xy), "Базовая плоскость");
            def.direction = true;
            def.offset = z;
            Check(plane.Create(), "Смещённая плоскость");
            return plane;
        }

        /// <summary>
        /// Создаёт эскиз и завершает редактирование даже при ошибке.
        /// </summary>
        /// <param name="plane">Плоскость размещения.</param>
        /// <param name="name">Название эскиза.</param>
        /// <param name="draw">Действие для построения контуров.</param>
        /// <returns>Готовый эскиз детали.</returns>
        private ksEntity Sketch(
            object plane,
            string name,
            Action<ksDocument2D, ksSketchDefinition> draw)
        {
            var sketch = New(Obj3dType.o3d_sketch, name);
            var def = (ksSketchDefinition)sketch.GetDefinition();
            Check(def.SetPlane(plane), "Плоскость эскиза");
            Check(sketch.Create(), name);
            var editor = (ksDocument2D)def.BeginEdit();
            try
            {
                draw(editor, def);
            }
            finally
            {
                Check(def.EndEdit(), "Завершение эскиза");
            }

            return sketch;
        }
    }
}
