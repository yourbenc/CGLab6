using System.Collections.Generic;

namespace CGLab6
{
    public class Polygon
    {
        public List<int> VertexIndices { get; set; } = new List<int>();

        public Polygon() { }

        public Polygon(params int[] indices)
        {
            VertexIndices = new List<int>(indices);
        }
    }
}