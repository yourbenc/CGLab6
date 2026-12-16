using System.Collections.Generic;

namespace CGLab6
{
    public readonly record struct TextureCoordinate(double U, double V);

    public static class TextureMapping
    {
        // Координаты относятся к углам грани: на швах общая вершина может иметь разные UV.
        public static void AssignFaceCoordinates(IObjModel model)
        {
            foreach (Polygon face in model.Faces)
                face.TextureCoordinates = DefaultCoordinates(face.VertexIndices.Count);
        }

        public static List<TextureCoordinate> DefaultCoordinates(int count)
        {
            if (count == 3)
                return new() { new(0.5, 0), new(0, 1), new(1, 1) };
            if (count == 4)
                return new() { new(0, 0), new(1, 0), new(1, 1), new(0, 1) };
            return new();
        }
    }
}
