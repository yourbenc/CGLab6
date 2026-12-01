using System;
using System.Collections.Generic;

namespace CGLab6
{
    /// <summary>
    /// Строит фигуру вращения по образующей (радиус, координата вдоль оси).
    /// Каждая точка образующей поворачивается матрицей вокруг X, Y либо Z.
    /// Полученная модель содержит настоящие грани для экспорта в OBJ.
    /// </summary>
    public static class RevolutionBuilder
    {
        private const double Epsilon = 1e-9;

        public static Polyhedron Build(
            IReadOnlyList<(double Radius, double AxisPosition)> profile,
            char axis,
            int divisions)
        {
            if (profile == null || profile.Count < 2)
                throw new ArgumentException("Укажите минимум две точки образующей.");

            axis = char.ToUpperInvariant(axis);
            if (axis != 'X' && axis != 'Y' && axis != 'Z')
                throw new ArgumentException("Ось вращения должна быть X, Y или Z.");

            if (divisions < 3 || divisions > 360)
                throw new ArgumentException("Количество разбиений должно быть от 3 до 360.");

            // Не даём случайно создать сотни тысяч граней и заморозить окно.
            if ((long)profile.Count * divisions > 100_000)
                throw new ArgumentException("Слишком много точек/разбиений (максимум 100000).");

            var model = new Polyhedron();
            var sections = new List<int[]>(profile.Count);
            var rotations = new Matrix4x4[divisions];

            // Полный круг разбивается на равные углы: 360 / divisions.
            for (int j = 0; j < divisions; j++)
                rotations[j] = Transformations.RotationAroundAxis(
                    axis, 360.0 * j / divisions);

            for (int i = 0; i < profile.Count; i++)
            {
                var (radius, position) = profile[i];
                if (!double.IsFinite(radius) || !double.IsFinite(position) || radius < 0)
                    throw new ArgumentException(
                        $"Некорректная точка образующей №{i + 1}: радиус должен быть >= 0, координаты — конечными числами.");

                if (i > 0)
                {
                    var previous = profile[i - 1];
                    if (Math.Abs(previous.Radius - radius) < Epsilon &&
                        Math.Abs(previous.AxisPosition - position) < Epsilon)
                        throw new ArgumentException($"Соседние точки №{i} и №{i + 1} совпадают.");
                }

                Vertex3D initialPoint = axis switch
                {
                    'X' => new Vertex3D(position, radius, 0),
                    'Y' => new Vertex3D(0, position, radius),
                    _   => new Vertex3D(radius, 0, position)
                };

                // Точка на оси вращения остаётся одной вершиной —
                // иначе у полюсов появились бы дубли и вырожденные грани.
                if (radius < Epsilon)
                {
                    int index = model.Vertices.Count;
                    model.Vertices.Add(initialPoint);
                    sections.Add(new[] { index });
                }
                else
                {
                    var ring = new int[divisions];
                    for (int j = 0; j < divisions; j++)
                    {
                        ring[j] = model.Vertices.Count;
                        model.Vertices.Add(rotations[j].Transform(initialPoint));
                    }
                    sections.Add(ring);
                }
            }

            // Соединяем соседние кольца четырехугольниками,
            // а кольца с вершинами на оси — треугольниками.
            for (int i = 0; i + 1 < sections.Count; i++)
            {
                int[] lower = sections[i];
                int[] upper = sections[i + 1];

                if (lower.Length == 1 && upper.Length == 1)
                    continue; // Отрезок строго на оси не образует поверхность.

                for (int j = 0; j < divisions; j++)
                {
                    int next = (j + 1) % divisions;
                    if (lower.Length == 1)
                    {
                        model.Faces.Add(new Polygon(
                            lower[0], upper[next], upper[j]));
                    }
                    else if (upper.Length == 1)
                    {
                        model.Faces.Add(new Polygon(
                            lower[j], lower[next], upper[0]));
                    }
                    else
                    {
                        model.Faces.Add(new Polygon(
                            lower[j], lower[next], upper[next], upper[j]));
                    }
                }
            }

            if (model.Faces.Count == 0)
                throw new ArgumentException(
                    "Образующая должна содержать хотя бы одну точку вне оси вращения.");

            return model;
        }
    }
}
