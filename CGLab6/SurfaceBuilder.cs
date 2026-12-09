using System;

namespace CGLab6
{
    /// <summary>
    /// Построение сетки поверхности z=f(x,y) с четырёхугольными гранями.
    /// Результат совместим с существующими матрицами, Canvas и OBJ.
    /// </summary>
    public static class SurfaceBuilder
    {
        public static string FunctionName(int index) => index switch
        {
            0 => "Параболоид: z=(x²+y²)/60",
            1 => "Седло: z=(x²-y²)/60",
            2 => "Волна: z=30 sin(x/25) cos(y/25)",
            3 => "Рябь: z=30 cos(√(x²+y²)/20)",
            4 => "Плоскость: z=0,25x+0,15y",
            _ => throw new ArgumentException("Выберите функцию поверхности.")
        };

        public static double CalculateZ(int functionIndex, double x, double y)
        {
            return functionIndex switch
            {
                0 => (x * x + y * y) / 60.0,
                1 => (x * x - y * y) / 60.0,
                2 => 30.0 * Math.Sin(x / 25.0) * Math.Cos(y / 25.0),
                3 => 30.0 * Math.Cos(Math.Sqrt(x * x + y * y) / 20.0),
                4 => 0.25 * x + 0.15 * y,
                _ => throw new ArgumentException("Неизвестная функция поверхности.")
            };
        }

        public static Polyhedron Build(
            int functionIndex,
            double x0, double x1,
            double y0, double y1,
            int divisionsX, int divisionsY)
        {
            // Сначала проверяем функцию и параметры, затем выделяем память.
            _ = FunctionName(functionIndex);
            if (!double.IsFinite(x0) || !double.IsFinite(x1) ||
                !double.IsFinite(y0) || !double.IsFinite(y1) ||
                x0 >= x1 || y0 >= y1)
                throw new ArgumentException("Нужны конечные границы с x0 < x1 и y0 < y1.");

            if (divisionsX < 1 || divisionsY < 1 ||
                divisionsX > 200 || divisionsY > 200 ||
                (long)divisionsX * divisionsY > 30000)
                throw new ArgumentException("Разбиения по осям: от 1 до 200; всего не более 30000 ячеек.");

            var model = new Polyhedron();
            double dx = (x1 - x0) / divisionsX;
            double dy = (y1 - y0) / divisionsY;

            // (divisionsX+1)*(divisionsY+1) вершин: регулярная сетка.
            // Строки идут по Y, столбцы по X.
            for (int j = 0; j <= divisionsY; j++)
            {
                double y = j == divisionsY ? y1 : y0 + j * dy;
                for (int i = 0; i <= divisionsX; i++)
                {
                    double x = i == divisionsX ? x1 : x0 + i * dx;
                    double z = CalculateZ(functionIndex, x, y);
                    if (!double.IsFinite(x) || !double.IsFinite(y) || !double.IsFinite(z))
                        throw new ArgumentException("Результат функции вышел за пределы числового типа. Уменьшите диапазон.");
                    model.Vertices.Add(new Vertex3D(x, y, z));
                }
            }

            // Грани — четырёхугольники из соседних узлов сетки.
            // Индексы обходятся против часовой стрелки при взгляде сверху (+Z).
            int rowLength = divisionsX + 1;
            for (int j = 0; j < divisionsY; j++)
            {
                for (int i = 0; i < divisionsX; i++)
                {
                    int a = j * rowLength + i;
                    int b = a + 1;
                    int d = a + rowLength;
                    int c = d + 1;
                    model.Faces.Add(new Polygon(a, b, c, d));
                }
            }

            return model;
        }
    }
}
