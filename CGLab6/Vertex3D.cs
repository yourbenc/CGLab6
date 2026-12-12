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

        public Vertex3D Add(Vertex3D v) => new Vertex3D(X + v.X, Y + v.Y, Z + v.Z);
        public Vertex3D Subtract(Vertex3D v) => new Vertex3D(X - v.X, Y - v.Y, Z - v.Z);
        public Vertex3D Multiply(double scalar) => new Vertex3D(X * scalar, Y * scalar, Z * scalar);

        public Vertex3D Clone() => new Vertex3D(X, Y, Z)
        {
            W = W,
            NX = NX,
            NY = NY,
            NZ = NZ,
            U = U,
            V = V
        };

        public override string ToString() => $"({X:F2}, {Y:F2}, {Z:F2})";
        public double Length() => Math.Sqrt(X * X + Y * Y + Z * Z);

        public Vertex3D Normalized()
        {
            double len = Length();
            return len < 1e-12 ? new Vertex3D(0, 0, 0) : new Vertex3D(X / len, Y / len, Z / len);
        }

        public static double Dot(Vertex3D a, Vertex3D b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        public static Vertex3D Cross(Vertex3D a, Vertex3D b) =>
            new Vertex3D(
                a.Y * b.Z - a.Z * b.Y,
                a.Z * b.X - a.X * b.Z,
                a.X * b.Y - a.Y * b.X);
    }
}