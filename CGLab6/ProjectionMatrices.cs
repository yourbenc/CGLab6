using System;

namespace CGLab6
{
    public static class ProjectionMatrices
    {
        private const double AzimuthDegrees = 45.0;
        private const double ElevationDegrees = 35.264389682754654;

        public static Matrix4x4 Axonometric() => CreateViewMatrix();

        public static Matrix4x4 Perspective(double cameraDistance)
        {
            if (cameraDistance <= 0 || double.IsNaN(cameraDistance) || double.IsInfinity(cameraDistance))
                throw new ArgumentOutOfRangeException(nameof(cameraDistance), "Расстояние до камеры должно быть положительным числом.");

            // W = 1 - depth / cameraDistance; Matrix4x4.Transform делит координаты на W.
            var perspective = Matrix4x4.Identity();
            perspective[3, 2] = -1.0 / cameraDistance;
            return perspective * CreateViewMatrix();
        }

        public static double CameraDistanceFor(Polyhedron polyhedron)
        {
            double radius = 0;
            foreach (var vertex in polyhedron.Vertices)
            {
                double distance = Math.Sqrt(vertex.X * vertex.X + vertex.Y * vertex.Y + vertex.Z * vertex.Z);
                if (distance > radius) radius = distance;
            }

            // Камера остается за всей фигурой, при этом перспектива остается заметной.
            return Math.Max(300.0, radius * 3.0);
        }

        private static Matrix4x4 CreateViewMatrix()
        {
            double azimuth = AzimuthDegrees * Math.PI / 180.0;
            double elevation = ElevationDegrees * Math.PI / 180.0;
            double sinAzimuth = Math.Sin(azimuth);
            double cosAzimuth = Math.Cos(azimuth);
            double sinElevation = Math.Sin(elevation);
            double cosElevation = Math.Cos(elevation);

            // Строки матрицы задают правый, верхний и направленный к камере базис.
            var view = Matrix4x4.Identity();
            view[0, 0] = cosAzimuth;
            view[0, 1] = 0;
            view[0, 2] = -sinAzimuth;

            view[1, 0] = -sinElevation * sinAzimuth;
            view[1, 1] = cosElevation;
            view[1, 2] = -sinElevation * cosAzimuth;

            view[2, 0] = cosElevation * sinAzimuth;
            view[2, 1] = sinElevation;
            view[2, 2] = cosElevation * cosAzimuth;
            return view;
        }
    }
}
