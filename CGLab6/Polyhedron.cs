using System;
using System.Collections.Generic;

namespace CGLab6
{
    public class Polyhedron
    {
        public List<Vertex3D> Vertices { get; set; } = new List<Vertex3D>();
        public List<Polygon> Faces { get; set; } = new List<Polygon>();

        public Vertex3D GetCenter()
        {
            if (Vertices.Count == 0) return new Vertex3D(0, 0, 0);

            double sumX = 0, sumY = 0, sumZ = 0;
            foreach (var v in Vertices)
            {
                sumX += v.X;
                sumY += v.Y;
                sumZ += v.Z;
            }

            int count = Vertices.Count;
            return new Vertex3D(sumX / count, sumY / count, sumZ / count);
        }

        public static Polyhedron CreateTetrahedron(double size = 1.0)
        {
            var p = new Polyhedron();
            double s = size;

            p.Vertices.Add(new Vertex3D(s, s, s));
            p.Vertices.Add(new Vertex3D(s, -s, -s)); 
            p.Vertices.Add(new Vertex3D(-s, s, -s)); 
            p.Vertices.Add(new Vertex3D(-s, -s, s)); 

            p.Faces.Add(new Polygon(0, 2, 1));
            p.Faces.Add(new Polygon(0, 1, 3));
            p.Faces.Add(new Polygon(0, 3, 2));
            p.Faces.Add(new Polygon(1, 2, 3));

            return p;
        }

        public static Polyhedron CreateHexahedron(double size = 1.0) 
        {
            var p = new Polyhedron();
            double s = size;
            p.Vertices.Add(new Vertex3D(-s, -s, s)); // 0: Front-Bottom-Left
            p.Vertices.Add(new Vertex3D(s, -s, s)); // 1: Front-Bottom-Right
            p.Vertices.Add(new Vertex3D(s, s, s)); // 2: Front-Top-Right
            p.Vertices.Add(new Vertex3D(-s, s, s)); // 3: Front-Top-Left
            p.Vertices.Add(new Vertex3D(-s, -s, -s)); // 4: Back-Bottom-Left
            p.Vertices.Add(new Vertex3D(s, -s, -s)); // 5: Back-Bottom-Right
            p.Vertices.Add(new Vertex3D(s, s, -s)); // 6: Back-Top-Right
            p.Vertices.Add(new Vertex3D(-s, s, -s)); // 7: Back-Top-Left

            p.Faces.Add(new Polygon(0, 1, 2, 3)); // Front
            p.Faces.Add(new Polygon(5, 4, 7, 6)); // Back
            p.Faces.Add(new Polygon(3, 2, 6, 7)); // Top
            p.Faces.Add(new Polygon(4, 5, 1, 0)); // Bottom
            p.Faces.Add(new Polygon(1, 5, 6, 2)); // Right
            p.Faces.Add(new Polygon(4, 0, 3, 7)); // Left

            return p;
        }

        public static Polyhedron CreateOctahedron(double size = 1.0)
        {
            var p = new Polyhedron();
            double s = size;

            p.Vertices.Add(new Vertex3D(0, s, 0)); // 0: Top
            p.Vertices.Add(new Vertex3D(0, -s, 0)); // 1: Bottom
            p.Vertices.Add(new Vertex3D(s, 0, 0)); // 2: Right
            p.Vertices.Add(new Vertex3D(-s, 0, 0)); // 3: Left
            p.Vertices.Add(new Vertex3D(0, 0, s)); // 4: Front
            p.Vertices.Add(new Vertex3D(0, 0, -s)); // 5: Back

            p.Faces.Add(new Polygon(0, 4, 2)); // Top-Front-Right
            p.Faces.Add(new Polygon(0, 2, 5)); // Top-Right-Back
            p.Faces.Add(new Polygon(0, 5, 3)); // Top-Back-Left
            p.Faces.Add(new Polygon(0, 3, 4)); // Top-Left-Front
            p.Faces.Add(new Polygon(1, 2, 4)); // Bottom-Right-Front
            p.Faces.Add(new Polygon(1, 5, 2)); // Bottom-Back-Right
            p.Faces.Add(new Polygon(1, 3, 5)); // Bottom-Left-Back
            p.Faces.Add(new Polygon(1, 4, 3)); // Bottom-Front-Left

            return p;
        }

        public static Polyhedron CreateIcosahedron(double size = 1.0)
        {
            var p = new Polyhedron();
            double t = (1.0 + Math.Sqrt(5.0)) / 2.0 * size;

            p.Vertices.Add(new Vertex3D(0, size, t));
            p.Vertices.Add(new Vertex3D(0, size, -t));
            p.Vertices.Add(new Vertex3D(0, -size, t));
            p.Vertices.Add(new Vertex3D(0, -size, -t));
            p.Vertices.Add(new Vertex3D(size, t, 0));
            p.Vertices.Add(new Vertex3D(size, -t, 0));
            p.Vertices.Add(new Vertex3D(-size, t, 0));
            p.Vertices.Add(new Vertex3D(-size, -t, 0));
            p.Vertices.Add(new Vertex3D(t, 0, size));
            p.Vertices.Add(new Vertex3D(-t, 0, size));
            p.Vertices.Add(new Vertex3D(t, 0, -size));
            p.Vertices.Add(new Vertex3D(-t, 0, -size));

            int[,] facesData = {
                {0, 8, 4}, {0, 4, 6}, {0, 6, 9}, {0, 9, 2}, {0, 2, 8},
                {1, 10, 5}, {1, 5, 7}, {1, 7, 11}, {1, 11, 6}, {1, 6, 4},
                {2, 9, 7}, {2, 7, 5}, {2, 5, 8}, {3, 11, 7}, {3, 7, 9},
                {3, 9, 10}, {3, 10, 11}, {4, 10, 8}, {5, 10, 4}, {6, 11, 9}
            };

            for (int i = 0; i < 20; i++)
            {
                p.Faces.Add(new Polygon(facesData[i, 0], facesData[i, 1], facesData[i, 2]));
            }

            return p;
        }
    }
}