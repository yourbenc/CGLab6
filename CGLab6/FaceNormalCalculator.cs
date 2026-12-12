using System.Collections.Generic;

namespace CGLab6
{

    public static class FaceNormalCalculator
    {
        public static List<Vertex3D> CalculateOutwardNormals(IObjModel model)
        {
            var normals = new List<Vertex3D>(model.Faces.Count);
            var center = model.GetCenter();

            for (int fi = 0; fi < model.Faces.Count; fi++)
            {
                var face = model.Faces[fi];
                var normal = ComputeFaceNormal(model, face);

                // Центроид грани.
                double cx = 0, cy = 0, cz = 0;
                foreach (int idx in face.VertexIndices)
                {
                    cx += model.Vertices[idx].X;
                    cy += model.Vertices[idx].Y;
                    cz += model.Vertices[idx].Z;
                }
                int nv = face.VertexIndices.Count;
                cx /= nv;
                cy /= nv;
                cz /= nv;
                var centroid = new Vertex3D(cx, cy, cz);

                var toCentroid = centroid.Subtract(center);
                if (Vertex3D.Dot(normal, toCentroid) < 0)
                    normal = new Vertex3D(-normal.X, -normal.Y, -normal.Z);

                normals.Add(normal.Normalized());
            }

            return normals;
        }

        private static Vertex3D ComputeFaceNormal(IObjModel poly, Polygon face)
        {
            double nx = 0, ny = 0, nz = 0;
            int n = face.VertexIndices.Count;
            for (int i = 0; i < n; i++)
            {
                Vertex3D a = poly.Vertices[face.VertexIndices[i]];
                Vertex3D b = poly.Vertices[face.VertexIndices[(i + 1) % n]];
                nx += (a.Y - b.Y) * (a.Z + b.Z);
                ny += (a.Z - b.Z) * (a.X + b.X);
                nz += (a.X - b.X) * (a.Y + b.Y);
            }
            return new Vertex3D(nx, ny, nz);
        }
    }
}