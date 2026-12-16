using System.Collections.Generic;

namespace CGLab6
{
    public class Polygon
    {
        public List<int> VertexIndices { get; set; } = new List<int>();

        // Наружная единичная нормаль грани, пересчитывается перед отрисовкой.
        public Vertex3D Normal { get; set; } = new Vertex3D(0, 0, 0);

        public Polygon() { }

        public Polygon(params int[] indices)
        {
            VertexIndices = new List<int>(indices);
        }
    }
}