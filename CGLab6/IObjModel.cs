using System.Collections.Generic;

namespace CGLab6
{
    public interface IObjModel
    {
        List<Vertex3D> Vertices { get; }
        List<Polygon> Faces { get; }

        Vertex3D GetCenter();
    }
}