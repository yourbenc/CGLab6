using System;
using System.Collections.Generic;

namespace CGLab6
{
    /// <summary>Тестовая сцена с несколькими объектами для демонстрации Z-буфера.</summary>
    public static class SceneFactory
    {
        public static (Polyhedron Model, int[] FaceGroups) CreateOverlapDemo()
        {
            var combined = new Polyhedron { ModelName = "Демо перекрытия (2 куба + сфера)" };
            var groups = new List<int>();

            Polyhedron distantCube = Polyhedron.CreateHexahedron(74);
            Transformations.Apply(distantCube, Transformations.Translation(-95, -50, 0));
            Append(combined, groups, distantCube, 0);

            Polyhedron nearCube = Polyhedron.CreateHexahedron(65);
            Transformations.Apply(nearCube, Transformations.Translation(50, 37, 46));
            Append(combined, groups, nearCube, 1);

            Polyhedron sphere = CreateSphere(65, 16, 24);
            Transformations.Apply(sphere, Transformations.Translation(-70, 65, 26));
            Append(combined, groups, sphere, 2);

            combined.CaptureOriginalState();
            return (combined, groups.ToArray());
        }

        private static void Append(Polyhedron destination, List<int> groups, Polyhedron source, int colorGroup)
        {
            int offset = destination.Vertices.Count;
            foreach (Vertex3D v in source.Vertices)
                destination.Vertices.Add(v.Clone());
            foreach (Polygon face in source.Faces)
            {
                var indices = new int[face.VertexIndices.Count];
                for (int i = 0; i < indices.Length; i++)
                    indices[i] = offset + face.VertexIndices[i];
                destination.Faces.Add(new Polygon(indices));
                groups.Add(colorGroup);
            }
        }

        private static Polyhedron CreateSphere(double radius, int latitude, int longitude)
        {
            var model = new Polyhedron { ModelName = "Сфера" };
            model.Vertices.Add(new Vertex3D(0, radius, 0));
            for (int j = 1; j < latitude; j++)
            {
                double phi = Math.PI * j / latitude;
                for (int i = 0; i < longitude; i++)
                {
                    double theta = 2 * Math.PI * i / longitude;
                    model.Vertices.Add(new Vertex3D(radius * Math.Sin(phi) * Math.Cos(theta),
                        radius * Math.Cos(phi), radius * Math.Sin(phi) * Math.Sin(theta)));
                }
            }
            int south = model.Vertices.Count;
            model.Vertices.Add(new Vertex3D(0, -radius, 0));

            for (int i = 0; i < longitude; i++)
                model.Faces.Add(new Polygon(0, 1 + i, 1 + (i + 1) % longitude));
            for (int j = 0; j < latitude - 2; j++)
                for (int i = 0; i < longitude; i++)
                {
                    int current = 1 + j * longitude + i;
                    int next = 1 + j * longitude + (i + 1) % longitude;
                    int below = current + longitude;
                    int belowNext = next + longitude;
                    model.Faces.Add(new Polygon(current, below, belowNext, next));
                }
            int lastRow = 1 + (latitude - 2) * longitude;
            for (int i = 0; i < longitude; i++)
                model.Faces.Add(new Polygon(lastRow + i, south, lastRow + (i + 1) % longitude));
            return model;
        }
    }
}
