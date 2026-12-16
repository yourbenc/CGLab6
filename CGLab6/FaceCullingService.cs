using System.Collections.Generic;

namespace CGLab6
{

    public class FaceCullingService
    {
        public bool[] DetermineVisibility(
            IObjModel model,
            IReadOnlyList<Vertex3D> outwardNormals,
            Vertex3D cameraPosition,
            Vertex3D viewDirection,
            bool perspective)
        {
            var visible = new bool[model.Faces.Count];
            // Нормализация направления обзора: V = v / |v|.
            var outwardView = viewDirection.Normalized();

            for (int fi = 0; fi < model.Faces.Count; fi++)
            {
                var face = model.Faces[fi];
                var normal = outwardNormals[fi];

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

                bool vis;
                if (perspective)
                {
                    vis = Vertex3D.Dot(normal, cameraPosition.Subtract(centroid)) > 0;
                }
                else
                {
                    // Видимость в ортографической проекции: visible = (N · V > 0).
                    vis = Vertex3D.Dot(normal, outwardView) > 0;
                }
                visible[fi] = vis;
            }

            return visible;
        }
    }
}
