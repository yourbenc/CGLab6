using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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

        private enum RenderMode { ZBuffer, SolidCull, Wireframe }

        private RenderMode _renderMode = RenderMode.ZBuffer;
        private DateTime _lastOrbitFrame = DateTime.MinValue;
        private bool _autoRotate;
        private bool _isDraggingCamera;
        private Point _lastMousePosition;
        private Camera3D _camera = new Camera3D(new Vertex3D(600, 600, 600), new Vertex3D(-1, -1, -1));
        private Vertex3D _cameraTarget = new Vertex3D(0, 0, 0);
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
                FitCameraToModel();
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
            FitCameraToModel();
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
                FitCameraToModel();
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
            UpdateFaceInfo();
            UpdateCameraUi();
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
            Redraw();
        }

        private void RenderCanvas_MouseLeftButtonDown(object? sender, MouseButtonEventArgs e)
        {
            if (_currentPolyhedron == null) return;
            _lastMousePosition = e.GetPosition(RenderCanvas);
            _isDraggingCamera = RenderCanvas.CaptureMouse();
            e.Handled = true;
        }

        private void RenderCanvas_MouseMove(object? sender, MouseEventArgs e)
        {
            if (!_isDraggingCamera || e.LeftButton != MouseButtonState.Pressed) return;

            Point position = e.GetPosition(RenderCanvas);
            // Смещение указателя: Δx = x - x₀, Δy = y - y₀.
            double deltaX = position.X - _lastMousePosition.X;
            double deltaY = position.Y - _lastMousePosition.Y;
            _lastMousePosition = position;

            // Углы поворота камеры: φY = 0.5 · Δx, φR = -0.5 · Δy.
            _camera.OrbitAround(_cameraTarget, 'Y', deltaX * 0.5);
            _camera.OrbitAround(_cameraTarget, _camera.GetRightDirection(), -deltaY * 0.5);
            Redraw();
            e.Handled = true;
        }

        private void RenderCanvas_MouseLeftButtonUp(object? sender, MouseButtonEventArgs e)
        {
            if (RenderCanvas.IsMouseCaptured)
                RenderCanvas.ReleaseMouseCapture();
            _isDraggingCamera = false;
            e.Handled = true;
        }

        private void RenderCanvas_LostMouseCapture(object? sender, MouseEventArgs e)
        {
            _isDraggingCamera = false;
        }

        private void DrawWireframe(IObjModel poly, Canvas canvas)
        {
            canvas.Children.Clear();
            if (poly.Vertices.Count == 0) return;

            double width = canvas.ActualWidth > 0 ? canvas.ActualWidth : 400;
            double height = canvas.ActualHeight > 0 ? canvas.ActualHeight : 400;
            bool perspective = ProjectionComboBox?.SelectedIndex == 1;
            Matrix4x4 view = _camera.CreateViewMatrix();
            Matrix4x4 projection = GetProjectionMatrix(width, height, view, perspective);

            // Проецируем каждую вершину только один раз.
            var screenPoints = new Point[poly.Vertices.Count];
            for (int i = 0; i < poly.Vertices.Count; i++)
            {
                Vertex3D point = projection.Transform(poly.Vertices[i]);
                screenPoints[i] = ToScreenPoint(point, width, height, perspective);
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
            if (poly == null || poly.Vertices.Count == 0)
            {
                canvas.Children.Clear();
                return;
            }

            switch (_renderMode)
            {
                case RenderMode.Wireframe:
                    DrawWireframe(poly, canvas);
                    break;
                case RenderMode.SolidCull:
                    canvas.Children.Clear();
                    DrawSolid(poly, canvas, cullingEnabled: CullBackFacesCheckBox?.IsChecked != false);
                    break;
                default:
                    DrawZBuffer(poly, canvas);
                    break;
            }
            if (ShowNormalsCheckBox?.IsChecked == true)
                DrawNormalVectors(poly, canvas);
        }

        private void DrawSolid(IObjModel poly, Canvas canvas, bool cullingEnabled)
        {
            double width = canvas.ActualWidth > 0 ? canvas.ActualWidth : 400;
            double height = canvas.ActualHeight > 0 ? canvas.ActualHeight : 400;
            bool perspective = ProjectionComboBox?.SelectedIndex == 1;
            Matrix4x4 view = _camera.CreateViewMatrix();
            Matrix4x4 projection = GetProjectionMatrix(width, height, view, perspective);

            var screenPoints = new Point[poly.Vertices.Count];
            for (int i = 0; i < poly.Vertices.Count; i++)
            {
                Vertex3D point = projection.Transform(poly.Vertices[i]);
                screenPoints[i] = ToScreenPoint(point, width, height, perspective);
            }
            var outwardNormals = FaceNormalCalculator.CalculateOutwardNormals(poly);
            var cullingService = new FaceCullingService();
            // Направление к камере: V = normalize(C - T).
            var outwardView = _camera.Position.Subtract(_cameraTarget).Normalized();
            var faceVisible = cullingService.DetermineVisibility(
                poly, outwardNormals, _camera.Position, outwardView, perspective);

            _lastVisibleFaceCount = 0;
            foreach (bool v in faceVisible)
                if (v) _lastVisibleFaceCount++;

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

        private Matrix4x4 GetProjectionMatrix(double width, double height, Matrix4x4 view, bool perspective)
        {
            if (!perspective)
            {
                double orthoRadius = _currentPolyhedron == null ? 100 : GetModelRadius(_currentPolyhedron, _cameraTarget);
                double pixelsPerUnit = 0.39 * Math.Min(width, height) / orthoRadius;
                _camera.SetOrthographic(pixelsPerUnit);
                // Композиция проекции и вида: M = P · V.
                return _camera.ProjectionMatrix * view;
            }

            double radius = _currentPolyhedron == null ? 100 : GetModelRadius(_currentPolyhedron, _cameraTarget);
            // Плоскости отсечения: N = max(0.01, R / 1000), F = max(N + 1, 20R).
            double nearPlane = Math.Max(0.01, radius / 1000.0);
            double farPlane = Math.Max(nearPlane + 1, radius * 20);
            // Соотношение сторон: a = W / max(H, 1).
            _camera.SetPerspective(45, width / Math.Max(height, 1), nearPlane, farPlane);
            return _camera.ProjectionMatrix * view;
        }

        private static Point ToScreenPoint(Vertex3D point, double width, double height, bool perspective)
        {
            // Экранные координаты: x = (xₙ + 1)W / 2, y = (1 - yₙ)H / 2. Для ортографии x = xₒ + W / 2, y = H / 2 - yₒ.
            return perspective
                ? new Point((point.X + 1) * width / 2, (1 - point.Y) * height / 2)
                : new Point(point.X + width / 2, -point.Y + height / 2);
        }

        private static double GetModelRadius(IObjModel model, Vertex3D center)
        {
            double radius = 0;
            foreach (Vertex3D vertex in model.Vertices)
                // Радиус модели: R = max(1, maxᵢ |Pᵢ - C|).
                radius = Math.Max(radius, vertex.Subtract(center).Length());
            return Math.Max(radius, 1);
        }

        private void FitCameraToModel()
        {
            if (_currentPolyhedron == null) return;
            _cameraTarget = _currentPolyhedron.GetCenter();
            double radius = GetModelRadius(_currentPolyhedron, _cameraTarget);
            var outward = new Vertex3D(1, 1, 1).Normalized();
            // Начальное положение камеры: C = T + 3R · normalize(1, 1, 1).
            _camera.SetPosition(_cameraTarget.Add(outward.Multiply(radius * 3)));
            _camera.LookAt(_cameraTarget);
            UpdateCameraUi();
        }

        private void Redraw()
        {
            if (RenderCanvas == null || _currentPolyhedron == null) return;
            DrawModel(_currentPolyhedron, RenderCanvas);
            UpdateFaceInfo();
            UpdateCameraUi();
        }

        private void RenderModeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (RenderModeComboBox == null) return;
            if (RenderModeComboBox.SelectedIndex > 0 && TextureEnabledCheckBox?.IsChecked == true)
                TextureEnabledCheckBox.IsChecked = false;
            _renderMode = RenderModeComboBox.SelectedIndex switch
            {
                1 => RenderMode.SolidCull,
                2 => RenderMode.Wireframe,
                _ => RenderMode.ZBuffer
            };
            Redraw();
        }

        private void AutoRotateChanged(object sender, RoutedEventArgs e)
        {
            _autoRotate = AutoRotateCheckBox.IsChecked == true;
            if (_autoRotate && AutoRotateTargetComboBox?.SelectedIndex == 1 &&
                ProjectionComboBox?.SelectedIndex != 1)
                ProjectionComboBox.SelectedIndex = 1;
        }

        private void ApplyViewVector_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var outward = new Vertex3D(
                    ParseNumber(ViewXTextBox.Text, "Vx"),
                    ParseNumber(ViewYTextBox.Text, "Vy"),
                    ParseNumber(ViewZTextBox.Text, "Vz"));
                if (outward.Length() < 1e-12)
                    throw new ArgumentException("Направление камеры не может быть нулевым.");
                double modelRadius = _currentPolyhedron == null ? 1 : GetModelRadius(_currentPolyhedron, _cameraTarget);
                // Расстояние камеры: d = max(3R, |C - T|).
                double distance = Math.Max(modelRadius * 3,
                    _camera.Position.Subtract(_cameraTarget).Length());
                // Положение камеры по вектору обзора: C′ = T + d · normalize(V).
                _camera.SetPosition(_cameraTarget.Add(outward.Normalized().Multiply(distance)));
                _camera.LookAt(_cameraTarget);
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
            double radius = _currentPolyhedron == null ? 1 : GetModelRadius(_currentPolyhedron, _cameraTarget);
            // Положение камеры по умолчанию: C = T + max(3R, 1) · normalize(1, 1, 1).
            _camera.SetPosition(_cameraTarget.Add(new Vertex3D(1, 1, 1).Normalized()
                .Multiply(Math.Max(radius * 3, 1))));
            _camera.LookAt(_cameraTarget);
            Redraw();
        }

        private void CompositionTarget_Rendering(object? sender, EventArgs e)
        {
            if (!_autoRotate || _currentPolyhedron == null) return;
            DateTime now = DateTime.UtcNow;
            if ((now - _lastOrbitFrame).TotalMilliseconds < 55) return;
            _lastOrbitFrame = now;
            try
            {
                double speed = ParseNumber(RotateSpeedTextBox.Text, "скорости вращения");
                char axis = (RotateAxisComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString()?[0] ?? 'Y';
                if (AutoRotateTargetComboBox?.SelectedIndex == 1)
                {
                    // Камера перемещается, координаты объекта не изменяются.
                    if (ProjectionComboBox.SelectedIndex != 1)
                        ProjectionComboBox.SelectedIndex = 1;
                    _camera.OrbitAround(_cameraTarget, axis, speed);
                }
                else
                {
                    // Сам объект вращается вокруг своего центра (матрица 4x4).
                    Matrix4x4 matrix = Transformations.RotationAroundCenter(
                        axis, speed, _currentPolyhedron.GetCenter());
                    Transformations.Apply(_currentPolyhedron, matrix);
                }
                Redraw();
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
