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

        public static Matrix4x4 RotationAroundAxis(char axis, double degrees) => axis switch
        {
            'X' => RotationX(degrees),
            'Y' => RotationY(degrees),
            'Z' => RotationZ(degrees),
            _ => throw new ArgumentException("Ось должна быть X, Y или Z.", nameof(axis))
        };

        public static void Apply(Polyhedron polyhedron, Matrix4x4 matrix)
        {
            for (int i = 0; i < polyhedron.Vertices.Count; i++)
                polyhedron.Vertices[i] = matrix.Transform(polyhedron.Vertices[i]);
        }
    }
}
