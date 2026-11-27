using System;

namespace CGLab6
{
    public class Vertex3D
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        public double W { get; set; } = 1.0; 

        public double NX { get; set; } = 0.0;
        public double NY { get; set; } = 0.0;
        public double NZ { get; set; } = 0.0;
        public double U { get; set; } = 0.0;
        public double V { get; set; } = 0.0;

        public Vertex3D() { }

        public Vertex3D(double x, double y, double z)
        {
            X = x; Y = y; Z = z; W = 1.0;
        }

        // Копия вершины (используется при сохранении/загрузке моделей).
        public Vertex3D Clone() => new Vertex3D(X, Y, Z)
        {
            W = W,
            NX = NX, NY = NY, NZ = NZ,
            U = U, V = V
        };

        public Vertex3D Add(Vertex3D v) => new Vertex3D(X + v.X, Y + v.Y, Z + v.Z);
        public Vertex3D Subtract(Vertex3D v) => new Vertex3D(X - v.X, Y - v.Y, Z - v.Z);
        public Vertex3D Multiply(double scalar) => new Vertex3D(X * scalar, Y * scalar, Z * scalar);

        public override string ToString() => $"({X:F2}, {Y:F2}, {Z:F2})";
    }
}