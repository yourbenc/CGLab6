using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace CGLab6
{
    public static class ObjIO
    {
        private const string OriginalVerticesKey = "# original_vertices=";

        public static Polyhedron Load(string path) => LoadAll(path).First();

        public static List<Polyhedron> LoadAll(string path)
        {
            if (!File.Exists(path))
                throw new ModelFileFormatException($"Файл модели не найден: {path}");

            var models = new List<Polyhedron>();
            Polyhedron? current = null;
            int vertexOffset = 0;
            int lineNo = 0;

            foreach (string rawLine in File.ReadLines(path))
            {
                lineNo++;
                string line = rawLine.Trim();
                if (line.Length == 0) continue;

                if (line[0] == '#')
                {
                    if (line.StartsWith(OriginalVerticesKey, StringComparison.Ordinal))
                    {
                        List<Vertex3D> originals = ParseOriginalVertices(line, lineNo);
                        if (originals.Count > 0)
                        {
                            current ??= NewModel(null);
                            current.SetOriginalState(originals);
                        }
                    }
                    continue;
                }

                line = StripInlineComment(line);
                if (line.Length == 0) continue;

                string[] tokens = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                switch (tokens[0].ToLowerInvariant())
                {
                    case "v":
                        current ??= NewModel(null);
                        current.Vertices.Add(ParseVertex(tokens, lineNo));
                        break;

                    case "f":
                        current ??= NewModel(null);
                        current.Faces.Add(ParseFace(tokens, vertexOffset, vertexOffset + current.Vertices.Count, lineNo));
                        break;

                    case "o":
                        if (current == null)
                        {
                            current = NewModel(NameFrom(tokens));
                        }
                        else if (current.Faces.Count > 0)
                        {
                            FinishCurrentModel(models, ref current, ref vertexOffset);
                            current = NewModel(NameFrom(tokens));
                        }
                        else
                        {
                            string? objectName = NameFrom(tokens);
                            if (!string.IsNullOrWhiteSpace(objectName)) current.ModelName = objectName;
                        }
                        break;

                    case "g":
                        if (current == null) current = NewModel(NameFrom(tokens));
                        break;

                    default:
                        break;
                }
            }

            FinishCurrentModel(models, ref current, ref vertexOffset);

            if (models.Count == 0)
                throw new ModelFileFormatException("В файле нет ни одной вершины (запись \"v\").");
            if (models.All(m => m.Faces.Count == 0))
                throw new ModelFileFormatException("В файле нет ни одной грани (запись \"f\").");

            foreach (Polyhedron model in models)
            {
                List<Vertex3D>? originals = model.GetOriginalVertices();
                if (originals == null || originals.Count != model.Vertices.Count)
                    model.CaptureOriginalState();
            }

            return models;
        }

        public static void Save(string path, IObjModel model)
        {
            var culture = CultureInfo.InvariantCulture;
            using var writer = new StreamWriter(path, false);

            writer.WriteLine("# Wavefront OBJ - exported by CGLab6");
            writer.WriteLine("o " + NameOf(model));

            foreach (Vertex3D v in model.Vertices)
                writer.WriteLine(string.Format(culture, "v {0} {1} {2}", v.X, v.Y, v.Z));

            foreach (Polygon face in model.Faces)
            {
                string indices = string.Join(" ", face.VertexIndices.Select(i => (i + 1).ToString(culture)));
                writer.WriteLine("f " + indices);
            }

            List<Vertex3D> originals = OriginalOf(model);
            if (originals.Count > 0)
                writer.WriteLine(OriginalVerticesKey + string.Join(";",
                    originals.Select(v => string.Format(culture, "{0},{1},{2}", v.X, v.Y, v.Z))));
        }

        private static void FinishCurrentModel(List<Polyhedron> models, ref Polyhedron? current, ref int vertexOffset)
        {
            if (current == null) return;
            if (current.Vertices.Count == 0 && current.Faces.Count == 0)
            {
                current = null;
                return;
            }

            foreach (Polygon face in current.Faces)
                foreach (int index in face.VertexIndices)
                    if (index < 0 || index >= current.Vertices.Count)
                        throw new ModelFileFormatException(
                            $"Объект \"{current.ModelName ?? "Model"}\": грань ссылается на несуществующую вершину (индекс {index + 1}).");

            vertexOffset += current.Vertices.Count;
            models.Add(current);
            current = null;
        }

        private static string StripInlineComment(string line)
        {
            int hash = line.IndexOf('#');
            if (hash > 0 && char.IsWhiteSpace(line[hash - 1]))
                return line.Substring(0, hash).TrimEnd();
            return line;
        }

        private static string? NameFrom(string[] tokens) =>
            tokens.Length > 1 ? string.Join(" ", tokens.Skip(1)) : null;

        private static Vertex3D ParseVertex(string[] tokens, int lineNo)
        {
            if (tokens.Length < 4)
                throw new ModelFileFormatException($"Строка {lineNo}: запись \"v\" должна содержать X, Y и Z.");

            return new Vertex3D(
                ParseDouble(tokens[1], lineNo, "X"),
                ParseDouble(tokens[2], lineNo, "Y"),
                ParseDouble(tokens[3], lineNo, "Z"));
        }

        private static Polygon ParseFace(string[] tokens, int vertexOffset, int vertexCountSoFar, int lineNo)
        {
            if (tokens.Length < 4)
                throw new ModelFileFormatException($"Строка {lineNo}: грань должна иметь минимум 3 вершины.");

            var polygon = new Polygon();
            foreach (string token in tokens.Skip(1))
            {
                int slash = token.IndexOf('/');
                string indexText = slash >= 0 ? token.Substring(0, slash) : token;
                if (!int.TryParse(indexText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int index))
                    throw new ModelFileFormatException($"Строка {lineNo}: некорректный индекс вершины \"{token}\" в грани.");

                if (index < 0)
                {
                    index = vertexCountSoFar + index + 1;
                    if (index < 1)
                        throw new ModelFileFormatException($"Строка {lineNo}: индекс вершины вне диапазона.");
                }
                if (index == 0)
                    throw new ModelFileFormatException($"Строка {lineNo}: индекс вершины не может быть 0.");

                int local = index - vertexOffset;
                if (local < 1)
                    throw new ModelFileFormatException($"Строка {lineNo}: индекс вершины {index} ссылается на другой объект.");

                polygon.VertexIndices.Add(local - 1);
            }
            return polygon;
        }

        private static double ParseDouble(string text, int lineNo, string name)
        {
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ||
                double.IsNaN(value) || double.IsInfinity(value))
                throw new ModelFileFormatException($"Строка {lineNo}: некорректное значение {name} = \"{text}\".");
            return value;
        }

        private static List<Vertex3D> ParseOriginalVertices(string line, int lineNo)
        {
            var result = new List<Vertex3D>();
            string payload = line.Substring(OriginalVerticesKey.Length);
            foreach (string triple in payload.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = triple.Split(',');
                if (parts.Length < 3)
                    throw new ModelFileFormatException($"Строка {lineNo}: некорректная запись исходной вершины \"{triple}\".");
                result.Add(new Vertex3D(
                    ParseDouble(parts[0], lineNo, "X"),
                    ParseDouble(parts[1], lineNo, "Y"),
                    ParseDouble(parts[2], lineNo, "Z")));
            }
            return result;
        }

        private static Polyhedron NewModel(string? name)
        {
            var model = new Polyhedron();
            if (!string.IsNullOrWhiteSpace(name)) model.ModelName = name;
            return model;
        }

        private static string NameOf(IObjModel model)
        {
            if (model is Polyhedron p && !string.IsNullOrWhiteSpace(p.ModelName)) return p.ModelName!;
            return "Model";
        }

        private static List<Vertex3D> OriginalOf(IObjModel model)
        {
            if (model is Polyhedron p && p.HasOriginalState)
                return p.GetOriginalVertices() ?? new List<Vertex3D>();
            return model.Vertices.Select(v => v.Clone()).ToList();
        }
    }
}
