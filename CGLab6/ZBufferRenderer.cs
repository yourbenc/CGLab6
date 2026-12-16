using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CGLab6
{
    /// <summary>
    /// Программный Z-буфер: для каждого пикселя сохраняется ближайшая глубина.
    /// Полигон разбивается на треугольники, которые заполняются барицентрически.
    /// Перспектива: интерполируем 1/Z в экранных координатах.
    /// Рёбра также проходят проверку глубины (скрытые линии не видны).
    /// </summary>
    public static class ZBufferRenderer
    {
        private readonly struct ScreenPoint
        {
            public readonly double X, Y, Z, U, V;
            public ScreenPoint(double x, double y, double z, double u, double v)
            { X = x; Y = y; Z = z; U = u; V = v; }
        }

        public static WriteableBitmap Render(
            IObjModel model,
            Matrix4x4 view,
            Matrix4x4 projection,
            bool perspective,
            int width,
            int height,
            double nearPlane,
            IReadOnlyList<Vertex3D> normals,
            IReadOnlyList<bool> facing,
            bool cullBackFaces,
            bool drawEdges,
            IReadOnlyList<int>? faceGroups = null,
            LightingSettings? lighting = null,
            ShadingMode shadingMode = ShadingMode.Flat,
            Color[]? vertexColors = null,
            Vertex3D? lightDirection = null,
            Texture? texture = null)
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentOutOfRangeException(nameof(width));
            var pixels = new byte[width * height * 4];
            var depth = new double[width * height];
            Array.Fill(depth, double.PositiveInfinity);
            for (int k = 0; k < depth.Length; k++)
                pixels[k * 4 + 3] = 255; // opaque black background

            var cameraPoints = new Vertex3D[model.Vertices.Count];
            for (int i = 0; i < cameraPoints.Length; i++)
                cameraPoints[i] = view.Transform(model.Vertices[i]);

            var vertexNormals = lighting != null ? LightingService.CalculateVertexNormals(model, normals) : null;
            Color[]? gouraudColors = null;
            if (shadingMode == ShadingMode.Gouraud && vertexNormals != null && lighting != null)
                gouraudColors = LightingService.CalculateVertexColors(model, vertexNormals, lighting);
            var visibleOutlines = drawEdges ? new List<ScreenPoint[]>() : null;
            for (int faceIndex = 0; faceIndex < model.Faces.Count; faceIndex++)
            {
                if (cullBackFaces && !facing[faceIndex]) continue;
                Polygon face = model.Faces[faceIndex];
                if (face.VertexIndices.Count < 3) continue;


                var attrVertices = new List<(Vertex3D Pos, Color? Color, Vertex3D? Normal, TextureCoordinate UV)>(face.VertexIndices.Count);
                bool valid = true;
                var coordinates = texture == null ? null : face.TextureCoordinates.Count == face.VertexIndices.Count
                    ? face.TextureCoordinates : TextureMapping.DefaultCoordinates(face.VertexIndices.Count);
                Texture? faceTexture = coordinates != null && coordinates.Count == face.VertexIndices.Count ? texture : null;
                for (int corner = 0; corner < face.VertexIndices.Count; corner++)
                {
                    int index = face.VertexIndices[corner];
                    if (index < 0 || index >= cameraPoints.Length) { valid = false; break; }
                    TextureCoordinate uv = faceTexture != null ? coordinates![corner] : default;
                    Color? col = null;
                    Vertex3D? nrm = null;
                    if (shadingMode == ShadingMode.Gouraud && gouraudColors != null)
                        col = gouraudColors[index];
                    if (shadingMode == ShadingMode.PhongToon && vertexNormals != null)
                        nrm = vertexNormals[index];
                    attrVertices.Add((cameraPoints[index], col, nrm, uv));
                }
                if (!valid) continue;

                attrVertices = ClipNear(attrVertices, nearPlane);
                if (attrVertices.Count < 3) continue;
                var projected = new ScreenPoint[attrVertices.Count];
                var attrColors = new Color?[attrVertices.Count];
                var attrNormals = new Vertex3D?[attrVertices.Count];
                for (int i = 0; i < attrVertices.Count; i++)
                {
                    projected[i] = Project(attrVertices[i].Pos, attrVertices[i].UV, projection, perspective, width, height);
                    attrColors[i] = attrVertices[i].Color;
                    attrNormals[i] = attrVertices[i].Normal;
                }

                byte[] color = lighting != null && vertexNormals != null
                    ? LightingService.PreviewFaceColor(model, face, vertexNormals, lighting)
                    : FaceColor(faceIndex, normals[faceIndex], facing[faceIndex], faceGroups);


                for (int i = 1; i + 1 < projected.Length; i++)
                    RasterTriangle(projected[0], projected[i], projected[i + 1],
                        attrColors[0], attrColors[i], attrColors[i + 1],
                        attrNormals[0], attrNormals[i], attrNormals[i + 1],
                        shadingMode, lightDirection, lighting?.ObjectColor,
                        color, perspective, width, height, depth, pixels, faceTexture);
                visibleOutlines?.Add(projected);
            }

            if (visibleOutlines != null)
                foreach (var outline in visibleOutlines)
                    for (int i = 0; i < outline.Length; i++)
                        DrawEdge(outline[i], outline[(i + 1) % outline.Length],
                            perspective, width, height, depth, pixels);

            var bmp = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
            bmp.WritePixels(new Int32Rect(0, 0, width, height), pixels, width * 4, 0);
            return bmp;
        }

        private static List<(Vertex3D Pos, Color? Color, Vertex3D? Normal, TextureCoordinate UV)> ClipNear(
            List<(Vertex3D Pos, Color? Color, Vertex3D? Normal, TextureCoordinate UV)> source, double near)
        {
            var result = new List<(Vertex3D Pos, Color? Color, Vertex3D? Normal, TextureCoordinate UV)>(source.Count + 2);
            var previous = source[source.Count - 1];
            bool prevInside = previous.Pos.Z >= near;
            foreach (var current in source)
            {
                bool inside = current.Pos.Z >= near;
                if (inside != prevInside)
                {
                    double t = (near - previous.Pos.Z) / (current.Pos.Z - previous.Pos.Z);
                    Vertex3D pos = new Vertex3D(
                        previous.Pos.X + t * (current.Pos.X - previous.Pos.X),
                        previous.Pos.Y + t * (current.Pos.Y - previous.Pos.Y), near);
                    // Линейная интерполяция UV при отсечении: UV = UV₀ + t · (UV₁ - UV₀).
                    var uv = new TextureCoordinate(
                        previous.UV.U + t * (current.UV.U - previous.UV.U),
                        previous.UV.V + t * (current.UV.V - previous.UV.V));

                    Color? c = null;
                    if (previous.Color.HasValue && current.Color.HasValue)
                    {
                        var pc = previous.Color.Value;
                        var cc = current.Color.Value;
                        c = Color.FromRgb(
                            (byte)(pc.R + t * (cc.R - pc.R)),
                            (byte)(pc.G + t * (cc.G - pc.G)),
                            (byte)(pc.B + t * (cc.B - pc.B)));
                    }

                    Vertex3D? n = null;
                    if (previous.Normal != null && current.Normal != null)
                    {
                        var pn = previous.Normal;
                        var cn = current.Normal;
                        n = new Vertex3D(
                            pn.X + t * (cn.X - pn.X),
                            pn.Y + t * (cn.Y - pn.Y),
                            pn.Z + t * (cn.Z - pn.Z));
                    }

                    result.Add((pos, c, n, uv));
                }
                if (inside) result.Add(current);
                previous = current;
                prevInside = inside;
            }
            return result;
        }

        private static ScreenPoint Project(Vertex3D cam, TextureCoordinate uv, Matrix4x4 projection,
            bool perspective, int width, int height)
        {
            if (perspective)
            {
                Vertex3D p = projection.Transform(cam);
                return new ScreenPoint((p.X + 1) * width / 2.0,
                    (1 - p.Y) * height / 2.0, cam.Z, uv.U, uv.V);
            }
            Vertex3D ortho = projection.Transform(cam);
            return new ScreenPoint(ortho.X + width / 2.0, height / 2.0 - ortho.Y, cam.Z, uv.U, uv.V);
        }

        private static byte[] FaceColor(int index, Vertex3D normal, bool facing,
            IReadOnlyList<int>? groups)
        {
            int group = groups != null && index < groups.Count ? groups[index] : 0;
            (byte r, byte g, byte b) baseColor = group switch
            {
                1 => (231, 153, 78),
                2 => (159, 118, 226),
                3 => (112, 194, 146),
                _ => (101, 166, 230)
            };
            var light = new Vertex3D(0.27, 0.72, 0.63).Normalized();
            double factor = (facing ? 0.47 : 0.28) +
                0.50 * Math.Max(0, Vertex3D.Dot(normal, light));
            factor = Math.Min(1, factor);
            return new[] { (byte)(baseColor.b * factor), (byte)(baseColor.g * factor),
                (byte)(baseColor.r * factor) }; // BGRA pixel order
        }

        private static double Edge(ScreenPoint a, ScreenPoint b, double x, double y) =>
            (x - a.X) * (b.Y - a.Y) - (y - a.Y) * (b.X - a.X);

        private static void RasterTriangle(ScreenPoint a, ScreenPoint b, ScreenPoint c,
            Color? colorA, Color? colorB, Color? colorC,
            Vertex3D? normalA, Vertex3D? normalB, Vertex3D? normalC,
            ShadingMode shadingMode,
            Vertex3D? lightDirection,
            Color? objectColor,
            byte[] flatColor,
            bool perspective, int width, int height, double[] depth, byte[] pixels, Texture? texture)
        {
            double area = Edge(a, b, c.X, c.Y);
            if (!double.IsFinite(area) || Math.Abs(area) < 1e-10) return;
            double minx = Math.Min(a.X, Math.Min(b.X, c.X));
            double maxx = Math.Max(a.X, Math.Max(b.X, c.X));
            double miny = Math.Min(a.Y, Math.Min(b.Y, c.Y));
            double maxy = Math.Max(a.Y, Math.Max(b.Y, c.Y));
            if (maxx < 0 || maxy < 0 || minx >= width || miny >= height) return;
            int left = (int)Math.Max(0, Math.Ceiling(minx - 0.5));
            int right = (int)Math.Min(width - 1, Math.Floor(maxx - 0.5));
            int top = (int)Math.Max(0, Math.Ceiling(miny - 0.5));
            int bottom = (int)Math.Min(height - 1, Math.Floor(maxy - 0.5));
            if (right < left || bottom < top) return;
            double invArea = 1.0 / area;
            double invZa = 1 / a.Z, invZb = 1 / b.Z, invZc = 1 / c.Z;

            for (int y = top; y <= bottom; y++)
                for (int x = left; x <= right; x++)
                {
                    double px = x + 0.5, py = y + 0.5;
                    double wa = Edge(b, c, px, py) * invArea;
                    double wb = Edge(c, a, px, py) * invArea;
                    double wc = 1.0 - wa - wb;
                    if (wa < -1e-9 || wb < -1e-9 || wc < -1e-9) continue;
                    double z = perspective
                        ? 1.0 / (wa * invZa + wb * invZb + wc * invZc)
                        : wa * a.Z + wb * b.Z + wc * c.Z;
                    if (!double.IsFinite(z)) continue;
                    int offset = y * width + x;
                    if (z >= depth[offset]) continue;
                    depth[offset] = z;

                    int pixel = offset * 4;
                    if (texture != null)
                    {
                        // Перспективная интерполяция UV: q = (Σ λᵢqᵢ / zᵢ) / (Σ λᵢ / zᵢ). Для ортографии q = Σ λᵢqᵢ.
                        double u = perspective
                            ? (wa * a.U * invZa + wb * b.U * invZb + wc * c.U * invZc) * z
                            : wa * a.U + wb * b.U + wc * c.U;
                        double v = perspective
                            ? (wa * a.V * invZa + wb * b.V * invZb + wc * c.V * invZc) * z
                            : wa * a.V + wb * b.V + wc * c.V;
                        Color sample = texture.Sample(u, v);
                        pixels[pixel] = sample.B;
                        pixels[pixel + 1] = sample.G;
                        pixels[pixel + 2] = sample.R;
                        continue;
                    }

                    byte[] pixelColor;
                    if (shadingMode == ShadingMode.Gouraud &&
                        colorA.HasValue && colorB.HasValue && colorC.HasValue)
                    {
                        //Гуро:
                        byte r = (byte)Math.Clamp(
                            wa * colorA.Value.R + wb * colorB.Value.R + wc * colorC.Value.R, 0, 255);
                        byte g = (byte)Math.Clamp(
                            wa * colorA.Value.G + wb * colorB.Value.G + wc * colorC.Value.G, 0, 255);
                        byte blue = (byte)Math.Clamp(
                            wa * colorA.Value.B + wb * colorB.Value.B + wc * colorC.Value.B, 0, 255);
                        pixelColor = new[] { blue, g, r };
                    }
                    else if (shadingMode == ShadingMode.PhongToon &&
                             normalA != null && normalB != null && normalC != null &&
                             lightDirection != null && objectColor.HasValue)
                    {
                        // Фонг
                        var interpN = normalA.Multiply(wa)
                            .Add(normalB.Multiply(wb))
                            .Add(normalC.Multiply(wc)).Normalized();
                        var tc = LightingService.CalculateToonColor(interpN, lightDirection, objectColor.Value);
                        pixelColor = new[] { tc.B, tc.G, tc.R };
                    }
                    else
                    {
                        pixelColor = flatColor;
                    }

                    pixels[pixel] = pixelColor[0];
                    pixels[pixel + 1] = pixelColor[1];
                    pixels[pixel + 2] = pixelColor[2];
                }
        }

        private static void DrawEdge(ScreenPoint a, ScreenPoint b, bool perspective,
            int width, int height, double[] depth, byte[] pixels)
        {
            if (!double.IsFinite(a.X) || !double.IsFinite(a.Y) ||
                !double.IsFinite(b.X) || !double.IsFinite(b.Y)) return;
            double dx = b.X - a.X, dy = b.Y - a.Y;
            int steps = (int)Math.Ceiling(Math.Max(Math.Abs(dx), Math.Abs(dy)));
            if (steps < 1) return;
            // Avoid excessive work for lines far outside the viewport.
            if (steps > 4 * Math.Max(width, height)) return;
            double invA = 1 / a.Z, invB = 1 / b.Z;
            for (int i = 0; i <= steps; i++)
            {
                double t = (double)i / steps;
                int x = (int)Math.Round(a.X + t * dx);
                int y = (int)Math.Round(a.Y + t * dy);
                if (x < 0 || x >= width || y < 0 || y >= height) continue;
                double z = perspective ? 1 / ((1 - t) * invA + t * invB)
                    : (1 - t) * a.Z + t * b.Z;
                int offset = y * width + x;
                double tolerance = Math.Max(0.9, depth[offset] * 0.005);
                if (z > depth[offset] + tolerance) continue;
                int k = offset * 4;
                pixels[k] = 26; pixels[k + 1] = 31; pixels[k + 2] = 39;
            }
        }
    }
}
