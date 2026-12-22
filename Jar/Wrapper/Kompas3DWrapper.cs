namespace Jar.Wrapper
{
    using System.Runtime.InteropServices;
    using Kompas6API5;
    using Kompas6Constants3D;

    internal sealed class Kompas3DWrapper
    {
        private KompasObject _application = null!;
        private ksDocument3D _document = null!;
        private ksPart _part = null!;

        [DllImport("oleaut32.dll", PreserveSig = true)]
        private static extern int GetActiveObject(ref Guid clsid, IntPtr reserved,
            [MarshalAs(UnmanagedType.IUnknown)] out object instance);

        /// <summary>Подключается к САПР или запускает её.</summary>
        public void Connect()
        {
            var type = Type.GetTypeFromProgID("KOMPAS.Application.5")
                ?? throw new InvalidOperationException("Не зарегистрирован API 5. Проверьте установку КОМПАС-3D v22 x64.");
            Guid id = type.GUID;
            int hr = GetActiveObject(ref id, IntPtr.Zero, out object instance);
            const int unavailable = unchecked((int)0x800401E3);
            if (hr == unavailable)
            {
                instance = Activator.CreateInstance(type)
                    ?? throw new InvalidOperationException("Не удалось запустить КОМПАС-3D.");
            }
            else
            {
                Marshal.ThrowExceptionForHR(hr);
            }
            _application = (KompasObject)instance;
            _application.Visible = true;
        }

        /// <summary>Создаёт документ детали.</summary>
        public void CreatePart()
        {
            _document = (ksDocument3D)_application.Document3D();
            Check(_document.Create(false, true), "Создание детали");
            _part = (ksPart)_document.GetPart((short)Part_Type.pTop_Part);
            _part.name = "Банка";
        }

        /// <summary>Проверяет успешность операции API.</summary>
        private static void Check(bool success, string operation)
        {
            if (!success)
            {
                throw new InvalidOperationException($"КОМПАС-3D не выполнил операцию «{operation}».");
            }
        }

        /// <summary>Создаёт именованный объект детали.</summary>
        private ksEntity New(Obj3dType type, string name)
        {
            var entity = (ksEntity)_part.NewEntity((short)type);
            entity.name = name;
            return entity;
        }

        /// <summary>Возвращает плоскость на заданной высоте.</summary>
        private ksEntity PlaneAt(double z)
        {
            var xy = (ksEntity)_part.GetDefaultEntity((short)Obj3dType.o3d_planeXOY);
            if (z == 0)
            {
                return xy;
            }
            var plane = New(Obj3dType.o3d_planeOffset, $"Плоскость Z = {z:G6} мм");
            var def = (ksPlaneOffsetDefinition)plane.GetDefinition();
            Check(def.SetPlane(xy), "Базовая плоскость");
            def.direction = true;
            def.offset = z;
            Check(plane.Create(), "Смещённая плоскость");
            return plane;
        }

        /// <summary>Создаёт эскиз на указанной плоскости.</summary>
        private ksEntity Sketch(object plane, string name, Action<ksDocument2D, ksSketchDefinition> draw)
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

        /// <summary>Выдавливает круг или кольцевое сечение.</summary>
        public void ExtrudeRing(string name, double z, double outer, double inner, double depth)
        {
            var sketch = Sketch(PlaneAt(z), $"Сечение: {name}", (editor, _) =>
            {
                Check(editor.ksCircle(0, 0, outer, 1) != 0, "Наружный контур");
                if (inner > 0)
                {
                    Check(editor.ksCircle(0, 0, inner, 1) != 0, "Внутренний контур");
                }
            });
            bool isBase = inner == 0;
            var op = New(isBase ? Obj3dType.o3d_baseExtrusion : Obj3dType.o3d_bossExtrusion, name);
            const short normal = (short)Direction_Type.dtNormal;
            const short blind = (short)End_Type.etBlind;
            if (isBase)
            {
                var def = (ksBaseExtrusionDefinition)op.GetDefinition();
                def.directionType = normal;
                Check(def.SetSketch(sketch), "Эскиз дна");
                Check(def.SetSideParam(true, blind, depth, 0, false), "Толщина дна");
            }
            else
            {
                var def = (ksBossExtrusionDefinition)op.GetDefinition();
                def.directionType = normal;
                Check(def.SetSketch(sketch), "Кольцевой эскиз");
                Check(def.SetSideParam(true, blind, depth, 0, false), "Глубина приклеивания");
            }
            Check(op.Create(), name);
        }

        /// <summary>Создаёт наружную резьбу по спирали.</summary>
        public void CreateThread(double diameter, double z, double pitch, double turns)
        {
            var helix = New(Obj3dType.o3d_cylindricSpiral, "Траектория резьбы");
            var spiral = (ksCylindricSpiralDefinition)helix.GetDefinition();
            Check(spiral.SetPlane(PlaneAt(z)), "Плоскость спирали");
            Check(spiral.SetLocation(0, 0), "Ось спирали");
            spiral.buildDir = true;
            spiral.turnDir = false;
            spiral.buildMode = 0; // Спираль задаётся шагом и числом витков. Число витков может быть дробным.
            spiral.diamType = 0;
            spiral.diam = diameter;
            spiral.step = pitch;
            spiral.turn = turns;
            spiral.firstAngle = 0;
            Check(helix.Create(), "Цилиндрическая спираль");

            var curve = (ksCurve3D)spiral.GetCurve3D();
            Check(curve.GetPoint(curve.GetParamMin(), out double x, out double y, out double startZ),
                "Начало траектории");
            // Для построения профиля используем меридиан начала спирали и локальную систему координат эскиза.
            bool alongX = Math.Abs(x) >= Math.Abs(y);
            double lateral = alongX ? y : x;
            if (Math.Abs(lateral) > 0.0001)
            {
                throw new InvalidOperationException("Начало спирали вне базовой меридиональной плоскости.");
            }
            var plane = (ksEntity)_part.GetDefaultEntity((short)(alongX ? Obj3dType.o3d_planeXOZ : Obj3dType.o3d_planeYOZ));
            var profile = Sketch(plane, "Треугольный профиль резьбы", (editor, def) =>
            {
                var surface = (ksSurface)def.GetSurface();
                var planeParam = (ksPlaneParam)surface.GetSurfaceParam();
                var placement = (ksPlacement)planeParam.GetPlacement();
                var radius = diameter / 2;
                (double X, double Y) Project(double radialOffset, double axialOffset)
                {
                    double scale = (radius + radialOffset) / radius;
                    Check(placement.PointProjection(x * scale, y * scale, startZ + axialOffset,
                        out double u, out double v), "Координаты профиля");
                    return (u, v);
                }
                var lower = Project(-0.08 * pitch, -0.25 * pitch);
                var crest = Project(0.35 * pitch, 0);
                var upper = Project(-0.08 * pitch, 0.25 * pitch);
                void Edge((double X, double Y) a, (double X, double Y) b) =>
                    Check(editor.ksLineSeg(a.X, a.Y, b.X, b.Y, 1) != 0, "Сторона профиля");
                Edge(lower, crest);
                Edge(crest, upper);
                Edge(upper, lower);
            });
            var sweep = New(Obj3dType.o3d_bossEvolution, "Наружная резьба");
            var evolution = (ksBossEvolutionDefinition)sweep.GetDefinition();
            Check(evolution.SetSketch(profile), "Сечение резьбы");
            evolution.sketchShiftType = 1;
            var path = (ksEntityCollection)evolution.PathPartArray();
            Check(path.Add(helix), "Траектория кинематического приклеивания");
            Check(sweep.Create(), "Кинематическое приклеивание резьбы");
        }

        /// <summary>Перестраивает документ и обновляет масштаб.</summary>
        public void Finish()
        {
            Check(_document.RebuildDocument(), "Перестроение");
            _document.ZoomPrevNextOrAll(2);
        }
    }
}
