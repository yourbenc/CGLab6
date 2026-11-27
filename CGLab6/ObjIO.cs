using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace CGLab6
{

    public static class ObjIO
    {
        private const string NameKey = "# model_name=";
        private const string OriginalVerticesKey = "# original_vertices=";
        private const string OriginalFacesKey = "# original_faces=";

        public static Polyhedron Load(string path)
        {
            return LoadAll(path).First();
        }

        public static List<Polyhedron> LoadAll(string path)
        {
            if (!File.Exists(path))
                throw new ModelFileFormatException($"Файл модели не найден: {path}");

            var models = new List<Polyhedron>();
            Polyhedron? current = null;
            int lineNo = 0;

            foreach (string rawLine in File.ReadLines(path))
            {
                lineNo++;
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;

                string[] tokens = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                switch (tokens[0].ToLowerInvariant())
                {
                    case "v":
                        current ??= NewModel(null);
                        current.Vertices.Add(ParseVertex(tokens, lineNo));
                        break;

                    case "f":
                        current ??= NewModel(null);
                        current.Faces.Add(ParseFace(tokens, current.Vertices.Count, lineNo));
                        break;

                    case "o":
                    case "g":
                        current = NewModel(tokens.Length > 1 ? string.Join(" ", tokens.Skip(1)) : null);
                        break;

                    default:
                        // Прочие записи (vn, vt, l, s, mtllib, usemtl ...) пропускаем:
                        // они не влияют на геометрию каркасной модели.
                        break;
                }
            }

            if (current != null) models.Add(current);
            if (models.Count == 0)
                throw new ModelFileFormatException("В файле нет ни одной вершины (запись \"v\").");

            foreach (var model in models)
            {
                if (model.Faces.Any(f => f.VertexIndices.Any(i => i < 0 || i >= model.Vertices.Count)))
                    throw new ModelFileFormatException("В файле есть грань со ссылкой на несуществующую вершину.");
            }

            RestoreOriginalState(models, path);
            return models;
        }


        public static bool HasOriginalState(Polyhedron model) => _lastLoadedOriginals.ContainsKey(model);

        public static void ResetToOriginal(Polyhedron model)
        {
            if (_lastLoadedOriginals.TryGetValue(model, out var vertices))
                model.SetVertices(vertices.Select(v => v.Clone()).ToList());
            else
                throw new ModelFileFormatException("В загруженной модели нет сохраненного исходного состояния.");
        }

        public static void Save(string path, IObjModel model, bool saveOriginalState = false)
        {
            var models = new[] { model };
            var originals = saveOriginalState
                ? new List<List<Vertex3D>> { OriginalOf(model) }
                : null;
            SaveCore(path, models, originals);
        }

        public static void SaveAll(string path, IEnumerable<IObjModel> models, bool saveOriginalState = false)
        {
            var list = models.ToList();
            var originals = saveOriginalState
                ? list.Select(OriginalOf).ToList()
                : null;
            SaveCore(path, list, originals);
        }

        public static void SaveOriginalState(string path, IObjModel model)
        {
            Save(path, model, saveOriginalState: true);
        }

        private static void SaveCore(string path, IList<IObjModel> models, List<List<Vertex3D>>? originals)
        {
            var culture = CultureInfo.InvariantCulture;
            using var writer = new StreamWriter(path, false);

            writer.WriteLine("# Wavefront OBJ - exported by CGLab6");
            for (int mi = 0; mi < models.Count; mi++)
            {
                IObjModel model = models[mi];
                string name = NameOf(model);
                writer.WriteLine("o " + name);

                foreach (Vertex3D v in model.Vertices)
                    writer.WriteLine(string.Format(culture, "v {0} {1} {2}", v.X, v.Y, v.Z));

                foreach (Polygon face in model.Faces)
                {
                    string indices = string.Join(" ", face.VertexIndices.Select(i => (i + 1).ToString(culture)));
                    writer.WriteLine("f " + indices);
                }

                if (originals != null && originals[mi].Count > 0)
                {
                    writer.WriteLine(NameKey + name);
                    writer.WriteLine(OriginalVerticesKey + string.Join(";",
                        originals[mi].Select(v => string.Format(culture, "{0},{1},{2}", v.X, v.Y, v.Z))));
                    writer.WriteLine(OriginalFacesKey + string.Join(";",
                        model.Faces.Select(f => string.Join(",", f.VertexIndices))));
                }
            }
        }

        private static Vertex3D ParseVertex(string[] tokens, int lineNo)
        {
            if (tokens.Length < 4)
                throw new ModelFileFormatException($"Строка {lineNo}: запись \"v\" должна содержать X, Y и Z.");

            return new Vertex3D(
                ParseDouble(tokens[1], lineNo, "X"),
                ParseDouble(tokens[2], lineNo, "Y"),
                ParseDouble(tokens[3], lineNo, "Z"));
        }

        private static Polygon ParseFace(string[] tokens, int vertexCount, int lineNo)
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

                if (index < 0) index += vertexCount; 
                if (index == 0 || index > vertexCount)
                    throw new ModelFileFormatException($"Строка {lineNo}: индекс вершины {index} вне диапазона.");

                polygon.VertexIndices.Add(index - 1);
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

        private static List<Vertex3D> OriginalOf(IObjModel model) =>
            model.Vertices.Select(v => v.Clone()).ToList();

        private static readonly Dictionary<Polyhedron, List<Vertex3D>> _lastLoadedOriginals = new();

        private static void RestoreOriginalState(List<Polyhedron> models, string path)
        {
            _lastLoadedOriginals.Clear();

            foreach (string rawLine in File.ReadLines(path))
            {
                string line = rawLine.Trim();
                if (!line.StartsWith(OriginalVerticesKey)) continue;

                string payload = line.Substring(OriginalVerticesKey.Length);
                var vertices = new List<Vertex3D>();
                foreach (string triple in payload.Split(';', StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] parts = triple.Split(',');
                    if (parts.Length < 3) continue;
                    vertices.Add(new Vertex3D(
                        double.Parse(parts[0], CultureInfo.InvariantCulture),
                        double.Parse(parts[1], CultureInfo.InvariantCulture),
                        double.Parse(parts[2], CultureInfo.InvariantCulture)));
                }

                if (vertices.Count == 0) continue;

                Polyhedron last = models[models.Count - 1];
                _lastLoadedOriginals[last] = vertices;


                var loaded = last.Vertices.Select(v => v.Clone()).ToList();
                last.SetVertices(vertices);
                last.CaptureOriginalState();
                last.SetVertices(loaded);
            }
        }
    }
}