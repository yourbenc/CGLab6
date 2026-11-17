using System;

namespace CGLab6
{
    // Однородные координаты: столбец (x, y, z, 1); результат = M * v.
    public class Matrix4x4
    {
        private readonly double[,] _values = new double[4, 4];

        public double this[int row, int column]
        {
            get => _values[row, column];
            set => _values[row, column] = value;
        }

        public static Matrix4x4 Identity()
        {
            var result = new Matrix4x4();
            for (int i = 0; i < 4; i++) result[i, i] = 1;
            return result;
        }

        // Композиция: (A * B) * vertex сначала применяет B, затем A.
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b)
        {
            var result = new Matrix4x4();
            for (int row = 0; row < 4; row++)
                for (int col = 0; col < 4; col++)
                    for (int k = 0; k < 4; k++)
                        result[row, col] += a[row, k] * b[k, col];
            return result;
        }

        public Vertex3D Transform(Vertex3D vertex)
        {
            double[] v = { vertex.X, vertex.Y, vertex.Z, vertex.W };
            double[] result = new double[4];
            for (int row = 0; row < 4; row++)
                for (int col = 0; col < 4; col++)
                    result[row] += this[row, col] * v[col];

            // Все матрицы аффинных преобразований сохраняют w=1.
            if (Math.Abs(result[3]) < 1e-12)
                throw new InvalidOperationException("Однородная координата W равна нулю.");

            return new Vertex3D(result[0] / result[3], result[1] / result[3], result[2] / result[3])
            {
                NX = vertex.NX, NY = vertex.NY, NZ = vertex.NZ,
                U = vertex.U, V = vertex.V
            };
        }
    }
}
