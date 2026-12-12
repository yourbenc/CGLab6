using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace CGLab6
{
    public partial class MainWindow : Window
    {
        private const string LoadedModelTitle = "Загруженная модель (.obj)";

        private Polyhedron? _currentPolyhedron;
        private string _shapeName = "";

        private enum RenderMode { SolidCull, Wireframe }

        private RenderMode _renderMode = RenderMode.SolidCull;
        private bool _autoRotate;
        private Vertex3D _viewDir = new Vertex3D(1, 1, 1);
        private int _lastVisibleFaceCount;

        private Polyhedron? _loadedModel;

        private string? _loadedModelPath;

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
            CompositionTarget.Rendering += CompositionTarget_Rendering;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            ShapeComboBox.SelectedIndex = 0;
        }

        private void ShapeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (InfoText == null || RenderCanvas == null) return;
            UpdateShape();
        }

        private void UpdateShape()
        {
            if (ShapeComboBox.SelectedItem is not ComboBoxItem selectedItem) return;
            _shapeName = selectedItem.Content?.ToString() ?? "Тетраэдр";

            if (_shapeName == LoadedModelTitle)
            {
                if (_loadedModel == null)
                {
                    var dialog = new OpenFileDialog
                    {
                        Title = "Выберите файл модели",
                        Filter = "Модели Wavefront OBJ (*.obj)|*.obj|Все файлы (*.*)|*.*"
                    };
                    if (dialog.ShowDialog() != true)
                    {
                        InfoText.Text = "Модель не выбрана.\nУкажите .obj файл и нажмите \"Загрузить\".";
                        RenderCanvas.Children.Clear();
                        return;
                    }
                    ModelPathTextBox.Text = dialog.FileName;
                    LoadModelFromFile(dialog.FileName);
                    if (_loadedModel == null)
                    {
                        InfoText.Text = "Модель не выбрана.\nУкажите .obj файл и нажмите \"Загрузить\".";
                        RenderCanvas.Children.Clear();
                        return;
                    }
                }
                _currentPolyhedron = _loadedModel;
                _shapeName = _loadedModel.ModelName
                    ?? (_loadedModelPath != null ? System.IO.Path.GetFileNameWithoutExtension(_loadedModelPath) : _shapeName);
                RefreshView();
                return;
            }

            _currentPolyhedron = _shapeName switch
            {
                "Тетраэдр" => Polyhedron.CreateTetrahedron(80),
                "Гексаэдр" => Polyhedron.CreateHexahedron(80),
                "Октаэдр" => Polyhedron.CreateOctahedron(100),
                "Икосаэдр" => Polyhedron.CreateIcosahedron(60),
                "Додекаэдр" => Polyhedron.CreateDodecahedron(50),
                _ => Polyhedron.CreateTetrahedron(80)
            };
            RefreshView();
        }

        private void Load_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите файл модели",
                Filter = "Модели Wavefront OBJ (*.obj)|*.obj|Все файлы (*.*)|*.*"
            };
            if (dialog.ShowDialog() != true) return;
            ModelPathTextBox.Text = dialog.FileName;
            LoadModelFromFile(dialog.FileName);
        }

        private void LoadModelFromFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            try
            {
                Polyhedron model = ObjIO.Load(path);
                model.CaptureOriginalState();
                _loadedModel = model;
                _currentPolyhedron = model;
                _loadedModelPath = path;
                _shapeName = string.IsNullOrWhiteSpace(model.ModelName)
                    ? System.IO.Path.GetFileNameWithoutExtension(path)
                    : model.ModelName!;

                SelectLoadedModelItemSilently();
                RefreshView();
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка загрузки модели", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось прочитать файл: " + ex.Message,
                    "Ошибка загрузки модели", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPolyhedron == null)
            {
                MessageBox.Show("Нет модели для сохранения.", "Сохранение",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Title = "Сохранить модель",
                Filter = "Модели Wavefront OBJ (*.obj)|*.obj|Все файлы (*.*)|*.*",
                FileName = SuggestFileName(),
                DefaultExt = ".obj"
            };
            if (dialog.ShowDialog() != true) return;

            try
            {
                ObjIO.Save(dialog.FileName, _currentPolyhedron);
                if (_currentPolyhedron == _loadedModel)
                    _loadedModelPath = dialog.FileName;
                InfoText.Text += $"\nСохранено: {dialog.FileName}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось записать файл: " + ex.Message,
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string SuggestFileName()
        {
            if (_currentPolyhedron == _loadedModel && !string.IsNullOrEmpty(_loadedModelPath))
                return System.IO.Path.GetFileName(_loadedModelPath);
            string baseName = _shapeName.Length > 0 ? _shapeName : "Model";
            foreach (char c in System.IO.Path.GetInvalidFileNameChars())
                baseName = baseName.Replace(c, '_');
            return baseName + ".obj";
        }

        private void SelectLoadedModelItemSilently()
        {
            int index = -1;
            for (int i = 0; i < ShapeComboBox.Items.Count; i++)
            {
                if ((ShapeComboBox.Items[i] as ComboBoxItem)?.Content?.ToString() == LoadedModelTitle)
                {
                    index = i;
                    break;
                }
            }
            if (index < 0 || ShapeComboBox.SelectedIndex == index) return;

            ShapeComboBox.SelectionChanged -= ShapeComboBox_SelectionChanged;
            ShapeComboBox.SelectedIndex = index;
            ShapeComboBox.SelectionChanged += ShapeComboBox_SelectionChanged;
        }

        private void RefreshView()
        {
            if (_currentPolyhedron == null) return;
            var center = _currentPolyhedron.GetCenter();
            bool isLoaded = _currentPolyhedron == _loadedModel && _loadedModelPath != null;
            string source = isLoaded ? "файл: " + System.IO.Path.GetFileName(_loadedModelPath) : "встроенная модель";
            InfoText.Text = $"Фигура: {_shapeName}\n" +
                            $"Источник: {source}\n" +
                            $"Вершин: {_currentPolyhedron.Vertices.Count}\n" +
                            $"Граней: {_currentPolyhedron.Faces.Count}\n" +
                            $"Центр: {center}";
            DrawModel(_currentPolyhedron, RenderCanvas);
            if (_renderMode == RenderMode.SolidCull)
                InfoText.Text += $"\nВидимых граней: {_lastVisibleFaceCount} / {_currentPolyhedron.Faces.Count}";
        }

        private static double ParseNumber(string text, string name)
        {
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out double n) ||
                double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out n))
            {
                if (!double.IsNaN(n) && !double.IsInfinity(n)) return n;
            }
            throw new ArgumentException($"Укажите корректное число для {name}.");
        }

        private (double x, double y, double z) ReadXYZ() =>
            (ParseNumber(XTextBox.Text, "X смещения"), ParseNumber(YTextBox.Text, "Y смещения"), ParseNumber(ZTextBox.Text, "Z смещения"));

        // Отдельные значения для масштаба: поля смещения больше не влияют на масштабирование.
        private (double sx, double sy, double sz) ReadScaleXYZ() =>
            (ParseNumber(ScaleXTextBox.Text, "X масштаба"),
             ParseNumber(ScaleYTextBox.Text, "Y масштаба"),
             ParseNumber(ScaleZTextBox.Text, "Z масштаба"));

        private (char axis, double angle) ReadRotation()
        {
            char axis = (AxisComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString()?[0] ?? 'Z';
            double angle = ParseNumber(AngleTextBox.Text, "угла");
            return (axis, angle);
        }

        private void ApplyTransform(Func<Polyhedron, Matrix4x4> createMatrix)
        {
            if (_currentPolyhedron == null) return;
            try
            {
                Matrix4x4 matrix = createMatrix(_currentPolyhedron);
                Transformations.Apply(_currentPolyhedron, matrix);
                RefreshView();
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка параметров", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Translate_Click(object sender, RoutedEventArgs e) =>
            ApplyTransform(_ => { var (x, y, z) = ReadXYZ(); return Transformations.Translation(x, y, z); });

        private void Scale_Click(object sender, RoutedEventArgs e) =>
            ApplyTransform(_ => { var (sx, sy, sz) = ReadScaleXYZ(); return Transformations.Scaling(sx, sy, sz); });

        private void ScaleCenter_Click(object sender, RoutedEventArgs e) =>
            ApplyTransform(p => { var (sx, sy, sz) = ReadScaleXYZ(); return Transformations.ScalingAroundCenter(sx, sy, sz, p.GetCenter()); });

        private void Rotate_Click(object sender, RoutedEventArgs e) =>
            ApplyTransform(_ => { var (axis, angle) = ReadRotation(); return Transformations.RotationAroundAxis(axis, angle); });

        private void RotateCenter_Click(object sender, RoutedEventArgs e) =>
            ApplyTransform(p => { var (axis, angle) = ReadRotation(); return Transformations.RotationAroundCenter(axis, angle, p.GetCenter()); });

        private void Reflect_Click(object sender, RoutedEventArgs e) =>
            ApplyTransform(_ => ((PlaneComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString()) switch
            {
                "XY" => Transformations.ReflectionXY(),
                "XZ" => Transformations.ReflectionXZ(),
                "YZ" => Transformations.ReflectionYZ(),
                _ => Transformations.ReflectionXY()
            });

        // Переключение проекции: геометрия многогранника не меняется,
        // пересчитываются только экранные координаты его вершин.
        private void ProjectionComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Событие может сработать во время InitializeComponent(),
            // когда остальные элементы интерфейса ещё не созданы.
            if (RenderCanvas == null || _currentPolyhedron == null) return;
            DrawModel(_currentPolyhedron, RenderCanvas);
        }

        // Вращение вокруг произвольной прямой, заданной точками A и B.
        private void RotateLine_Click(object sender, RoutedEventArgs e) =>
            ApplyTransform(_ =>
            {
                double ax = ParseNumber(LineAXTextBox.Text, "X точки A");
                double ay = ParseNumber(LineAYTextBox.Text, "Y точки A");
                double az = ParseNumber(LineAZTextBox.Text, "Z точки A");
                double bx = ParseNumber(LineBXTextBox.Text, "X точки B");
                double by = ParseNumber(LineBYTextBox.Text, "Y точки B");
                double bz = ParseNumber(LineBZTextBox.Text, "Z точки B");
                double angle = ParseNumber(AngleTextBox.Text, "угла");

                return RotationAroundLine(ax, ay, az, bx, by, bz, angle);
            });

        // Матрица Родрига: T(A) * R(u, угол) * T(-A),
        // где u — единичный направляющий вектор (B-A)/|B-A|.
        private static Matrix4x4 RotationAroundLine(
            double ax, double ay, double az,
            double bx, double by, double bz,
            double degrees)
        {
            double ux = bx - ax;
            double uy = by - ay;
            double uz = bz - az;
            double length = Math.Sqrt(ux * ux + uy * uy + uz * uz);

            if (length < 1e-10)
                throw new ArgumentException("Точки A и B должны быть разными.");

            ux /= length;
            uy /= length;
            uz /= length;

            double angle = degrees * Math.PI / 180.0;
            double c = Math.Cos(angle);
            double s = Math.Sin(angle);
            double t = 1.0 - c;

            var rotation = Matrix4x4.Identity();
            rotation[0, 0] = c + ux * ux * t;
            rotation[0, 1] = ux * uy * t - uz * s;
            rotation[0, 2] = ux * uz * t + uy * s;

            rotation[1, 0] = uy * ux * t + uz * s;
            rotation[1, 1] = c + uy * uy * t;
            rotation[1, 2] = uy * uz * t - ux * s;

            rotation[2, 0] = uz * ux * t - uy * s;
            rotation[2, 1] = uz * uy * t + ux * s;
            rotation[2, 2] = c + uz * uz * t;

            return Transformations.Translation(ax, ay, az)
                   * rotation
                   * Transformations.Translation(-ax, -ay, -az);
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            bool isLoaded = _currentPolyhedron == _loadedModel && _loadedModelPath != null;

            if (isLoaded)
            {
                if (_currentPolyhedron != null && _currentPolyhedron.ResetToOriginal())
                    RefreshView();
                else
                    MessageBox.Show("Для этой модели нет сохранённого исходного состояния.",
                        "Сброс фигуры", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                UpdateShape();
            }
        }

        private void RenderCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_currentPolyhedron != null) DrawModel(_currentPolyhedron, RenderCanvas);
        }

        // Аксонометрия: изометрическая ортографическая проекция.
        // Перспектива: тот же вид, но дополнительно делим на W = 1 - Zвид / distance.
        // Оба варианта вычисляются матрицами без изменения координат модели.
        private void DrawWireframe(IObjModel poly, Canvas canvas)
        {
            canvas.Children.Clear();
            if (poly.Vertices.Count == 0) return;

            double width = canvas.ActualWidth > 0 ? canvas.ActualWidth : 400;
            double height = canvas.ActualHeight > 0 ? canvas.ActualHeight : 400;
            double offsetX = width / 2.0;
            double offsetY = height / 2.0;

            // Ортонормированный базис: видим три координатные оси.
            double sqrt2 = Math.Sqrt(2.0);
            double sqrt3 = Math.Sqrt(3.0);
            double sqrt6 = Math.Sqrt(6.0);
            var view = Matrix4x4.Identity();
            view[0, 0] = 1.0 / sqrt2;
            view[0, 1] = 0;
            view[0, 2] = -1.0 / sqrt2;
            view[1, 0] = -1.0 / sqrt6;
            view[1, 1] = 2.0 / sqrt6;
            view[1, 2] = -1.0 / sqrt6;
            view[2, 0] = 1.0 / sqrt3;
            view[2, 1] = 1.0 / sqrt3;
            view[2, 2] = 1.0 / sqrt3;

            Matrix4x4 projection = view;
            if (ProjectionComboBox?.SelectedIndex == 1)
            {
                // Камера находится на положительной оси Z вида.
                // Выбираем расстояние так, чтобы все вершины были перед камерой.
                double maxDepth = 0;
                foreach (Vertex3D vertex in poly.Vertices)
                {
                    double depth = (vertex.X + vertex.Y + vertex.Z) / sqrt3;
                    maxDepth = Math.Max(maxDepth, depth);
                }

                double distance = Math.Max(600.0, maxDepth + 300.0);
                var perspective = Matrix4x4.Identity();
                perspective[3, 2] = -1.0 / distance;
                projection = perspective * view;
            }

            // Проецируем каждую вершину только один раз.
            var screenPoints = new Point[poly.Vertices.Count];
            for (int i = 0; i < poly.Vertices.Count; i++)
            {
                Vertex3D point = projection.Transform(poly.Vertices[i]);
                screenPoints[i] = new Point(point.X + offsetX, -point.Y + offsetY);
            }

            foreach (var face in poly.Faces)
            {
                for (int i = 0; i < face.VertexIndices.Count; i++)
                {
                    int index1 = face.VertexIndices[i];
                    int index2 = face.VertexIndices[(i + 1) % face.VertexIndices.Count];
                    if (index1 < 0 || index1 >= screenPoints.Length ||
                        index2 < 0 || index2 >= screenPoints.Length)
                        continue;

                    Point p1 = screenPoints[index1];
                    Point p2 = screenPoints[index2];
                    canvas.Children.Add(new Line
                    {
                        X1 = p1.X,
                        Y1 = p1.Y,
                        X2 = p2.X,
                        Y2 = p2.Y,
                        Stroke = Brushes.Lime,
                        StrokeThickness = 2
                    });
                }
            }
        }
        private void DrawModel(IObjModel poly, Canvas canvas)
        {
            canvas.Children.Clear();
            if (poly == null || poly.Vertices.Count == 0) return;

            switch (_renderMode)
            {
                case RenderMode.Wireframe:
                    DrawWireframe(poly, canvas);
                    break;
                default:
                    DrawSolid(poly, canvas, cullingEnabled: true);
                    break;
            }
        }

        private void DrawSolid(IObjModel poly, Canvas canvas, bool cullingEnabled)
        {
            double width = canvas.ActualWidth > 0 ? canvas.ActualWidth : 400;
            double height = canvas.ActualHeight > 0 ? canvas.ActualHeight : 400;
            double offsetX = width / 2.0;
            double offsetY = height / 2.0;

            bool perspective = ProjectionComboBox?.SelectedIndex == 1;
            var view = BuildViewMatrix(_viewDir, out var forward);

            double distance = 0;
            if (perspective)
            {
                double maxDepth = 0;
                foreach (Vertex3D vertex in poly.Vertices)
                {
                    double depth = Vertex3D.Dot(vertex, forward);
                    maxDepth = Math.Max(maxDepth, depth);
                }
                distance = Math.Max(600.0, maxDepth + 300.0);
            }

            Matrix4x4 projection = view;
            if (perspective)
            {
                var persp = Matrix4x4.Identity();
                persp[3, 2] = -1.0 / distance;
                projection = persp * view;
            }

            var screenPoints = new Point[poly.Vertices.Count];
            for (int i = 0; i < poly.Vertices.Count; i++)
            {
                Vertex3D point = projection.Transform(poly.Vertices[i]);
                screenPoints[i] = new Point(point.X + offsetX, -point.Y + offsetY);
            }
            var center = poly.GetCenter();
            var faceVisible = new bool[poly.Faces.Count];
            var faceScreenCenter = new Point[poly.Faces.Count];
            var faceWorldCentroid = new Vertex3D[poly.Faces.Count];

            for (int fi = 0; fi < poly.Faces.Count; fi++)
            {
                var face = poly.Faces[fi];
                var normal = ComputeFaceNormal(poly, face);

                double cx = 0, cy = 0, cz = 0;
                foreach (int idx in face.VertexIndices)
                {
                    cx += poly.Vertices[idx].X;
                    cy += poly.Vertices[idx].Y;
                    cz += poly.Vertices[idx].Z;
                }
                int nv = face.VertexIndices.Count;
                cx /= nv;
                cy /= nv;
                cz /= nv;
                var centroid = new Vertex3D(cx, cy, cz);
                faceWorldCentroid[fi] = centroid;

                // Ориентируем нормаль вовне: от центра объекта к центру грани.
                var toCentroid = centroid.Subtract(center);
                if (Vertex3D.Dot(normal, toCentroid) < 0)
                    normal = new Vertex3D(-normal.X, -normal.Y, -normal.Z);
                normal = normal.Normalized();

                bool visible;
                if (perspective)
                {
                    var cameraPosition = forward.Multiply(distance);
                    visible = Vertex3D.Dot(normal, cameraPosition.Subtract(centroid)) > 0;
                }
                else
                {
                    visible = Vertex3D.Dot(normal, forward) > 0;
                }
                faceVisible[fi] = visible;

                double sx = 0, sy = 0;
                foreach (int idx in face.VertexIndices)
                {
                    sx += screenPoints[idx].X;
                    sy += screenPoints[idx].Y;
                }
                faceScreenCenter[fi] = new Point(sx / nv, sy / nv);
            }

            _lastVisibleFaceCount = 0;
            foreach (bool v in faceVisible)
                if (v) _lastVisibleFaceCount++;

            // Заполненные грани.
            for (int fi = 0; fi < poly.Faces.Count; fi++)
            {
                if (cullingEnabled && !faceVisible[fi]) continue;

                var face = poly.Faces[fi];
                var polygon = new System.Windows.Shapes.Polygon
                {
                    Fill = faceVisible[fi] ? Brushes.CornflowerBlue : Brushes.LightGray,
                    Opacity = faceVisible[fi] ? 0.9 : 0.45,
                    Stroke = Brushes.Navy,
                    StrokeThickness = 1
                };
                var points = new PointCollection();
                foreach (int idx in face.VertexIndices)
                    points.Add(screenPoints[idx]);
                polygon.Points = points;
                canvas.Children.Add(polygon);
            }

            // Рёбра видимых граней (контур).
            for (int fi = 0; fi < poly.Faces.Count; fi++)
            {
                if (cullingEnabled && !faceVisible[fi]) continue;
                var face = poly.Faces[fi];
                for (int i = 0; i < face.VertexIndices.Count; i++)
                {
                    int i1 = face.VertexIndices[i];
                    int i2 = face.VertexIndices[(i + 1) % face.VertexIndices.Count];
                    if (i1 < 0 || i1 >= screenPoints.Length || i2 < 0 || i2 >= screenPoints.Length)
                        continue;
                    canvas.Children.Add(new Line
                    {
                        X1 = screenPoints[i1].X,
                        Y1 = screenPoints[i1].Y,
                        X2 = screenPoints[i2].X,
                        Y2 = screenPoints[i2].Y,
                        Stroke = Brushes.RoyalBlue,
                        StrokeThickness = 0.8
                    });
                }
            }

        }
        private static Vertex3D ComputeFaceNormal(IObjModel poly, Polygon face)
        {
            // Метод Ньюэлла: корректен для плоской грани с любым числом вершин.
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

        private Matrix4x4 BuildViewMatrix(Vertex3D viewDir, out Vertex3D forward)
        {
            forward = viewDir.Normalized();
            var worldUp = new Vertex3D(0, 1, 0);
            if (Math.Abs(Math.Abs(Vertex3D.Dot(worldUp, forward)) - 1.0) < 1e-6)
                worldUp = new Vertex3D(0, 0, 1);

            // Право-вверх-вперёд базис камеры.
            // Камера находится в конце вектора forward и смотрит в центр объекта.
            var right = Vertex3D.Cross(worldUp, forward).Normalized();
            var up = Vertex3D.Cross(forward, right).Normalized();

            var view = Matrix4x4.Identity();
            view[0, 0] = right.X; view[0, 1] = right.Y; view[0, 2] = right.Z;
            view[1, 0] = up.X;    view[1, 1] = up.Y;    view[1, 2] = up.Z;
            view[2, 0] = forward.X; view[2, 1] = forward.Y; view[2, 2] = forward.Z;
            return view;
        }

        private void Redraw()
        {
            if (RenderCanvas == null || _currentPolyhedron == null) return;
            DrawModel(_currentPolyhedron, RenderCanvas);
        }

        private void RenderModeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (RenderModeComboBox == null) return;
            _renderMode = RenderModeComboBox.SelectedIndex == 1
                ? RenderMode.Wireframe
                : RenderMode.SolidCull;
            Redraw();
        }

        private void AutoRotateChanged(object sender, RoutedEventArgs e)
        {
            _autoRotate = AutoRotateCheckBox.IsChecked == true;
        }

        private void ApplyViewVector_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _viewDir = new Vertex3D(
                    ParseNumber(ViewXTextBox.Text, "Vx"),
                    ParseNumber(ViewYTextBox.Text, "Vy"),
                    ParseNumber(ViewZTextBox.Text, "Vz"));
                Redraw();
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка параметров", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void DefaultViewVector_Click(object sender, RoutedEventArgs e)
        {
            ViewXTextBox.Text = "1";
            ViewYTextBox.Text = "1";
            ViewZTextBox.Text = "1";
            _viewDir = new Vertex3D(1, 1, 1);
            Redraw();
        }

        private void CompositionTarget_Rendering(object sender, EventArgs e)
        {
            if (!_autoRotate || _currentPolyhedron == null) return;
            try
            {
                double speed = ParseNumber(RotateSpeedTextBox.Text, "скорости вращения");
                char axis = (RotateAxisComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString()?[0] ?? 'Y';
                var center = _currentPolyhedron.GetCenter();
                var matrix = Transformations.AroundCenter(
                    Transformations.RotationAroundAxis(axis, speed), center);
                Transformations.Apply(_currentPolyhedron, matrix);
                DrawModel(_currentPolyhedron, RenderCanvas);
            }
            catch
            {
                // Некорректные параметры — вращение останавливаем.
                _autoRotate = false;
                AutoRotateCheckBox.IsChecked = false;
            }
        }
    }
}
