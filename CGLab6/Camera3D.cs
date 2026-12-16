using System;

namespace CGLab6
{
    public sealed class Camera3D
    {
        public Vertex3D Position { get; private set; }
        public Vertex3D Direction { get; private set; } = new Vertex3D(0, 0, -1);
        public Vertex3D Up { get; private set; } = new Vertex3D(0, 1, 0);
        public Matrix4x4 ProjectionMatrix { get; private set; } = Matrix4x4.Identity();

        public Camera3D(Vertex3D position, Vertex3D direction)
        {
            Position = position.Clone();
            SetDirection(direction);
        }

        public Matrix4x4 CreateViewMatrix()
        {
            var right = GetRightDirection();
            // Вертикальный вектор камеры: U = normalize(R × D).
            var up = Vertex3D.Cross(right, Direction).Normalized();

            // Матрица вида: V = [R, -R·C; U, -U·C; D, -D·C; 0, 1].
            var view = Matrix4x4.Identity();
            view[0, 0] = right.X;
            view[0, 1] = right.Y;
            view[0, 2] = right.Z;

            view[1, 0] = up.X;
            view[1, 1] = up.Y;
            view[1, 2] = up.Z;

            view[2, 0] = Direction.X;
            view[2, 1] = Direction.Y;
            view[2, 2] = Direction.Z;

            view[0, 3] = -Vertex3D.Dot(right, Position);
            view[1, 3] = -Vertex3D.Dot(up, Position);
            view[2, 3] = -Vertex3D.Dot(Direction, Position);
            return view;
        }

        public void SetPerspective(double fieldOfViewDegrees, double aspectRatio, double nearPlane, double farPlane)
        {
            if (fieldOfViewDegrees <= 0 || fieldOfViewDegrees >= 180 ||
                aspectRatio <= 0 || nearPlane <= 0 || farPlane <= nearPlane)
                throw new ArgumentOutOfRangeException(nameof(fieldOfViewDegrees), "Некорректные параметры перспективной проекции.");

            // Фокусное расстояние: f = 1 / tan(FOV · π / 360).
            double focalLength = 1.0 / Math.Tan(fieldOfViewDegrees * Math.PI / 360.0);
            var projection = new Matrix4x4();
            // Перспективная проекция: P00 = f / a, P11 = f, P22 = F / (F - N), P23 = -NF / (F - N), P32 = 1.
            projection[0, 0] = focalLength / aspectRatio;
            projection[1, 1] = focalLength;
            projection[2, 2] = farPlane / (farPlane - nearPlane);
            projection[2, 3] = -nearPlane * farPlane / (farPlane - nearPlane);
            projection[3, 2] = 1;
            ProjectionMatrix = projection;
        }

        public void SetOrthographic(double pixelsPerUnit = 1.0)
        {
            var projection = Matrix4x4.Identity();
            projection[0, 0] = pixelsPerUnit;
            projection[1, 1] = pixelsPerUnit;
            ProjectionMatrix = projection;
        }

        public void OrbitAround(Vertex3D target, char axis, double degrees)
        {
            Vertex3D direction = axis switch
            {
                'X' => new Vertex3D(1, 0, 0),
                'Y' => new Vertex3D(0, 1, 0),
                'Z' => new Vertex3D(0, 0, 1),
                _ => throw new ArgumentException("Ось должна быть X, Y или Z.", nameof(axis))
            };
            OrbitAround(target, direction, degrees);
        }

        public void OrbitAround(Vertex3D target, Vertex3D axis, double degrees)
        {
            if (axis.Length() < 1e-12)
                throw new ArgumentException("Ось вращения не может быть нулевой.", nameof(axis));

            // Вращение вокруг прямой: P′ = M(A, B, φ) · P.
            var rotation = Transformations.RotationAroundLine(target, target.Add(axis), degrees);
            Position = rotation.Transform(Position);

            Vertex3D translation = rotation.Transform(new Vertex3D(0, 0, 0));
            Vertex3D rotatedUp = rotation.Transform(Up).Subtract(translation).Normalized();
            // Направление на цель: D = normalize(T - C).
            Direction = target.Subtract(Position).Normalized();
            Up = Vertex3D.Cross(Vertex3D.Cross(Direction, rotatedUp).Normalized(), Direction).Normalized();
        }

        // Правый вектор камеры: R = normalize(D × U).
        public Vertex3D GetRightDirection() => Vertex3D.Cross(Direction, Up).Normalized();

        public void SetPosition(Vertex3D position)
        {
            Position = position.Clone();
        }

        public void LookAt(Vertex3D target) => SetDirection(target.Subtract(Position));

        private void SetDirection(Vertex3D direction)
        {
            if (direction.Length() < 1e-12)
                throw new ArgumentException("Направление камеры не может быть нулевым.", nameof(direction));
            // Нормализация направления: D = d / |d|.
            Direction = direction.Normalized();

            // Выбор опорной оси: W = (0, 0, 1), если |(0, 1, 0) · D| > 0.999, иначе W = (0, 1, 0).
            var worldUp = Math.Abs(Vertex3D.Dot(new Vertex3D(0, 1, 0), Direction)) > 0.999
                ? new Vertex3D(0, 0, 1)
                : new Vertex3D(0, 1, 0);
            // Базис камеры: R = normalize(D × W), U = normalize(R × D).
            Up = Vertex3D.Cross(Vertex3D.Cross(Direction, worldUp).Normalized(), Direction).Normalized();
        }
    }
}
