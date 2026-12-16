using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace CGLab6
{
    public sealed class LightingSettings
    {
        public Vertex3D Position { get; }
        public Color ObjectColor { get; }
        public LightingSettings(Vertex3D position, Color color)
        { Position = position; ObjectColor = color; }
    }

    public static class LightingService
    {
        // Recompute in world coordinates after every geometry transformation.
        public static Vertex3D[] CalculateVertexNormals(IObjModel model,
            IReadOnlyList<Vertex3D> faceNormals)
        {
            var sums = new Vertex3D[model.Vertices.Count];
            for (int i = 0; i < sums.Length; i++) sums[i] = new Vertex3D(0, 0, 0);
            for (int f = 0; f < model.Faces.Count; f++)
            {
                var normal = faceNormals[f];
                foreach (int i in model.Faces[f].VertexIndices)
                    sums[i] = sums[i].Add(normal);
            }
            for (int i = 0; i < sums.Length; i++)
            {
                var n = sums[i].Normalized();
                sums[i] = n;
                var v = model.Vertices[i];
                v.NX = n.X; v.NY = n.Y; v.NZ = n.Z;
            }
            return sums;
        }

        public static double Lambert(Vertex3D point, Vertex3D normal, Vertex3D light)
        {
            var direction = light.Subtract(point).Normalized();
            return 0.18 + 0.82 * Math.Clamp(Vertex3D.Dot(normal, direction), 0, 1);
        }

        // Flat preview only: average vertex intensities, no interpolation yet.
        public static byte[] PreviewFaceColor(IObjModel model, Polygon face,
            Vertex3D[] vertexNormals, LightingSettings settings)
        {
            double sum = 0;
            foreach (int i in face.VertexIndices)
            {
                var n = vertexNormals[i];
                if (n.Length() < 1e-12) n = face.Normal;
                sum += Lambert(model.Vertices[i], n, settings.Position);
            }
            double factor = sum / Math.Max(1, face.VertexIndices.Count);
            Color c = settings.ObjectColor;
            return new[] { (byte)(c.B * factor), (byte)(c.G * factor), (byte)(c.R * factor) };
        }
    }
}
