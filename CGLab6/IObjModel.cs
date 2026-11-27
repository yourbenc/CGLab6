using System.Collections.Generic;

namespace CGLab6
{
    // Контракт модели, которую можно сохранить в / загрузить из Wavefront OBJ.
    // Реализуют: Polyhedron (многогранник), а также будущие генераторы
    // (фигура вращения, поверхность z = f(x, y)), если они будут хранить
    // вершины и грани в виде списков, а не через класс Polyhedron.
    public interface IObjModel
    {
        List<Vertex3D> Vertices { get; }
        List<Polygon> Faces { get; }
    }
}
