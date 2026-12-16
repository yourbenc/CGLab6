using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace CGLab6
{
    public enum ShadingMode
    {
        Flat,
        Gouraud,
        PhongToon
    }

    public sealed class LightingSettings
    {
        public Vertex3D Position { get; }
        public Color ObjectColor { get; }
        public ShadingMode Mode { get; }
        public LightingSettings(Vertex3D position, Color color, ShadingMode mode = ShadingMode.Flat)
        { Position = position; ObjectColor = color; Mode = mode; }
    }

    public static class LightingService
    {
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

        public static Color[] CalculateVertexColors(IObjModel model, Vertex3D[] vertexNormals,
            LightingSettings settings)
        {
            var colors = new Color[model.Vertices.Count];
            for (int i = 0; i < model.Vertices.Count; i++)
            {
                var v = model.Vertices[i];
                var n = vertexNormals[i];
                if (n.Length() < 1e-12) n = new Vertex3D(0, 0, 1);
                double factor = Lambert(v, n, settings.Position);
                Color c = settings.ObjectColor;
                colors[i] = Color.FromRgb(
                    (byte)Math.Clamp(c.R * factor, 0, 255),
                    (byte)Math.Clamp(c.G * factor, 0, 255),
                    (byte)Math.Clamp(c.B * factor, 0, 255));
            }
            return colors;
        }

        public static Color CalculateToonColor(Vertex3D normal, Vertex3D lightDirection,
            Color objectColor)
        {
            double dot = Math.Clamp(Vertex3D.Dot(normal, lightDirection), 0, 1);
            double level = dot > 0.80 ? 1.00 :
                           dot > 0.55 ? 0.65 :
                           dot > 0.25 ? 0.35 : 0.15;
            return Color.FromRgb(
                (byte)Math.Clamp(objectColor.R * level, 0, 255),
                (byte)Math.Clamp(objectColor.G * level, 0, 255),
                (byte)Math.Clamp(objectColor.B * level, 0, 255));
        }
    }
}
