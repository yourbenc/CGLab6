using System;
using System.Collections.Generic;

namespace CGLab6
{
    /// <summary>
    /// Нормаль грани: сумма векторных произведений ребер треугольников.
    /// Для замкнутых компонентов модели ориентируем её наружу.
    /// Для открытых поверхностей сохраняем порядок вершин (winding).
    /// </summary>
    public static class FaceNormalCalculator
    {
        public static List<Vertex3D> CalculateOutwardNormals(IObjModel model)
        {
            int vertexCount = model.Vertices.Count;
            var parent = new int[vertexCount];
            for (int i = 0; i < vertexCount; i++) parent[i] = i;

            int Find(int x)
            {
                while (parent[x] != x)
                {
                    parent[x] = parent[parent[x]];
                    x = parent[x];
                }
                return x;
            }
            void Union(int a, int b)
            {
                a = Find(a); b = Find(b);
                if (a != b) parent[b] = a;
            }

            var edgeCounts = new Dictionary<(int, int), int>();
            foreach (Polygon face in model.Faces)
            {
                int n = face.VertexIndices.Count;
                if (n < 3) continue;
                int first = face.VertexIndices[0];
                for (int j = 1; j < n; j++) Union(first, face.VertexIndices[j]);
                for (int j = 0; j < n; j++)
                {
                    int a = face.VertexIndices[j];
                    int b = face.VertexIndices[(j + 1) % n];
                    var key = (Math.Min(a, b), Math.Max(a, b));
                    edgeCounts.TryGetValue(key, out int count);
                    edgeCounts[key] = count + 1;
                }
            }

            // Центр каждой связной части, чтобы несколько независимых кубов
            // ориентировались относительно СВОИХ центров, а не центра всей сцены.
            var centers = new Dictionary<int, (Vertex3D sum, int count)>();
            for (int i = 0; i < vertexCount; i++)
            {
                int root = Find(i);
                centers.TryGetValue(root, out var item);
                Vertex3D v = model.Vertices[i];
                centers[root] = (item.sum == null ? v.Clone() : item.sum.Add(v), item.count + 1);
            }
            var closed = new Dictionary<int, bool>();
            foreach (var face in model.Faces)
                if (face.VertexIndices.Count > 0) closed[Find(face.VertexIndices[0])] = true;
            foreach (var entry in edgeCounts)
            {
                int root = Find(entry.Key.Item1);
                if (entry.Value != 2) closed[root] = false;
            }

            var normals = new List<Vertex3D>(model.Faces.Count);
            foreach (Polygon face in model.Faces)
            {
                Vertex3D normal = ComputeFaceNormal(model, face);
                if (normal.Length() <= 1e-12)
                {
                    face.Normal = new Vertex3D(0, 0, 0);
                    normals.Add(face.Normal);
                    continue;
                }

                int root = Find(face.VertexIndices[0]);
                if (closed.TryGetValue(root, out bool isClosed) && isClosed)
                {
                    var sum = centers[root];
                    Vertex3D center = sum.sum.Multiply(1.0 / sum.count);
                    Vertex3D centroid = new Vertex3D(0, 0, 0);
                    foreach (int index in face.VertexIndices)
                        centroid = centroid.Add(model.Vertices[index]);
                    centroid = centroid.Multiply(1.0 / face.VertexIndices.Count);
                    if (Vertex3D.Dot(normal, centroid.Subtract(center)) < 0)
                        normal = normal.Multiply(-1);
                }
                face.Normal = normal.Normalized();
                normals.Add(face.Normal);
            }
            return normals;
        }

        public static Vertex3D ComputeFaceNormal(IObjModel model, Polygon face)
        {
            if (face.VertexIndices.Count < 3) return new Vertex3D(0, 0, 0);
            Vertex3D a = model.Vertices[face.VertexIndices[0]];
            Vertex3D result = new Vertex3D(0, 0, 0);
            // Triangulation fan area normal via cross product of two in-plane vectors.
            for (int i = 1; i + 1 < face.VertexIndices.Count; i++)
            {
                Vertex3D b = model.Vertices[face.VertexIndices[i]];
                Vertex3D c = model.Vertices[face.VertexIndices[i + 1]];
                result = result.Add(Vertex3D.Cross(b.Subtract(a), c.Subtract(a)));
            }
            return result;
        }
    }
}
