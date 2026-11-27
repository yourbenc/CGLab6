using System;

namespace CGLab6
{
    public static class Transformations
    {
        public static Matrix4x4 Translation(double dx, double dy, double dz)
        {
            var m = Matrix4x4.Identity();
            m[0, 3] = dx;
            m[1, 3] = dy;
            m[2, 3] = dz;
            return m;
        }

        public static Matrix4x4 Scaling(double sx, double sy, double sz)
        {
            var m = Matrix4x4.Identity();
            m[0, 0] = sx;
            m[1, 1] = sy;
            m[2, 2] = sz;
            return m;
        }

        public static Matrix4x4 RotationX(double degrees)
        {
            double r = degrees * Math.PI / 180.0;
            double c = Math.Cos(r), s = Math.Sin(r);
            var m = Matrix4x4.Identity();
            m[1, 1] = c; m[1, 2] = -s;
            m[2, 1] = s; m[2, 2] = c;
            return m;
        }

        public static Matrix4x4 RotationY(double degrees)
        {
            double r = degrees * Math.PI / 180.0;
            double c = Math.Cos(r), s = Math.Sin(r);
            var m = Matrix4x4.Identity();
            m[0, 0] = c; m[0, 2] = s;
            m[2, 0] = -s; m[2, 2] = c;
            return m;
        }

        public static Matrix4x4 RotationZ(double degrees)
        {
            double r = degrees * Math.PI / 180.0;
            double c = Math.Cos(r), s = Math.Sin(r);
            var m = Matrix4x4.Identity();
            m[0, 0] = c; m[0, 1] = -s;
            m[1, 0] = s; m[1, 1] = c;
            return m;
        }

        // XY: меняем знак Z; XZ: Y; YZ: X.
        public static Matrix4x4 ReflectionXY() => Scaling(1, 1, -1);
        public static Matrix4x4 ReflectionXZ() => Scaling(1, -1, 1);
        public static Matrix4x4 ReflectionYZ() => Scaling(-1, 1, 1);

        // Сначала перенос центра в начало координат, затем преобразование, затем обратный перенос.
        public static Matrix4x4 AroundCenter(Matrix4x4 transform, Vertex3D center) =>
            Translation(center.X, center.Y, center.Z) * transform *
            Translation(-center.X, -center.Y, -center.Z);

        public static Matrix4x4 ScalingAroundCenter(double sx, double sy, double sz, Vertex3D center) =>
            AroundCenter(Scaling(sx, sy, sz), center);

        public static Matrix4x4 RotationAroundCenter(char axis, double degrees, Vertex3D center) =>
            AroundCenter(RotationAroundAxis(axis, degrees), center);

        public static Matrix4x4 RotationAroundLine(Vertex3D pointA, Vertex3D pointB, double degrees)
        {
            double dx = pointB.X - pointA.X;
            double dy = pointB.Y - pointA.Y;
            double dz = pointB.Z - pointA.Z;
            double length = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (double.IsNaN(length) || double.IsInfinity(length) || length < 1e-12)
                throw new ArgumentException("Точки A и B должны задавать прямую и не совпадать.");

            double x = dx / length;
            double y = dy / length;
            double z = dz / length;
            double radians = degrees * Math.PI / 180.0;
            double c = Math.Cos(radians);
            double s = Math.Sin(radians);
            double t = 1.0 - c;

            // Матрица Родрига для поворота вокруг единичного направления AB.
            var matrix = Matrix4x4.Identity();
            matrix[0, 0] = c + x * x * t;
            matrix[0, 1] = x * y * t - z * s;
            matrix[0, 2] = x * z * t + y * s;
            matrix[1, 0] = y * x * t + z * s;
            matrix[1, 1] = c + y * y * t;
            matrix[1, 2] = y * z * t - x * s;
            matrix[2, 0] = z * x * t - y * s;
            matrix[2, 1] = z * y * t + x * s;
            matrix[2, 2] = c + z * z * t;

            // Добавляем перенос, чтобы точка A (и вся прямая AB) осталась на месте.
            matrix[0, 3] = pointA.X - (matrix[0, 0] * pointA.X + matrix[0, 1] * pointA.Y + matrix[0, 2] * pointA.Z);
            matrix[1, 3] = pointA.Y - (matrix[1, 0] * pointA.X + matrix[1, 1] * pointA.Y + matrix[1, 2] * pointA.Z);
            matrix[2, 3] = pointA.Z - (matrix[2, 0] * pointA.X + matrix[2, 1] * pointA.Y + matrix[2, 2] * pointA.Z);
            return matrix;
        }

        public static Matrix4x4 RotationAroundAxis(char axis, double degrees) => axis switch
        {
            'X' => RotationX(degrees),
            'Y' => RotationY(degrees),
            'Z' => RotationZ(degrees),
            _ => throw new ArgumentException("Ось должна быть X, Y или Z.", nameof(axis))
        };

        // Принимает IObjModel, чтобы преобразования можно было применять
        // к любой модели из файла/генератора, а не только к Polyhedron.
        public static void Apply(IObjModel model, Matrix4x4 matrix)
        {
            for (int i = 0; i < model.Vertices.Count; i++)
                model.Vertices[i] = matrix.Transform(model.Vertices[i]);
        }
    }
}
