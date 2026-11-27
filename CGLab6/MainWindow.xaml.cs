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
        private Polyhedron? _currentPolyhedron;
        private string _shapeName = "";

        // Путь к файлу, из которого была загружена текущая модель (null - встроенный многогранник).
        private string? _loadedModelPath;

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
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

        private void ProjectionComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_currentPolyhedron != null) RefreshView();
        }

        private void UpdateShape()
        {
            if (ShapeComboBox.SelectedItem is not ComboBoxItem selectedItem) return;
            _shapeName = selectedItem.Content?.ToString() ?? "Тетраэдр";

            // Для пункта "Загруженная модель" не пересоздаем фигуру, а оставляем
            // последнюю загруженную из файла (если ее нет - просим загрузить).
            if (_shapeName == "Загруженная модель (.obj)")
            {
                if (_currentPolyhedron == null)
                {
                    LoadModelFromFile(GetModelPathOrShowDialog());
                    if (_currentPolyhedron == null)
                    {
                        InfoText.Text = "Модель не выбрана.\nУкажите .obj файл и нажмите \"Загрузить\".";
                        RenderCanvas.Children.Clear();
                        return;
                    }
                }
                RefreshView();
                return;
            }

            _loadedModelPath = null;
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

        // ---------- ЗАГРУЗКА / СОХРАНЕНИЕ МОДЕЛИ (Wavefront OBJ) ----------

        private string GetModelPathOrShowDialog()
        {
            string path = ModelPathTextBox.Text.Trim();
            if (path.Length > 0) return path;

            var dialog = new OpenFileDialog
            {
                Title = "Выберите файл модели",
                Filter = "Модели Wavefront OBJ (*.obj)|*.obj|Все файлы (*.*)|*.*"
            };
            if (dialog.ShowDialog() == true)
            {
                ModelPathTextBox.Text = dialog.FileName;
                return dialog.FileName;
            }
            return "";
        }

        private void Browse_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите файл модели",
                Filter = "Модели Wavefront OBJ (*.obj)|*.obj|Все файлы (*.*)|*.*"
            };
            if (dialog.ShowDialog() == true)
                ModelPathTextBox.Text = dialog.FileName;
        }

        private void Load_Click(object sender, RoutedEventArgs e)
        {
            string path = GetModelPathOrShowDialog();
            if (path.Length == 0) return;
            LoadModelFromFile(path);
        }

        private void LoadModelFromFile(string path)
        {
            try
            {
                Polyhedron model = ObjIO.Load(path);
                _currentPolyhedron = model;
                _loadedModelPath = path;
                _shapeName = string.IsNullOrWhiteSpace(model.ModelName)
                    ? Path.GetFileNameWithoutExtension(path)
                    : model.ModelName!;

                // Переключаемся на пункт "Загруженная модель", не вызывая пересоздания фигуры.
                SelectLoadedModelItemSilently();
                RefreshView();
            }
            catch (ArgumentException ex) // в т.ч. ModelFileFormatException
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
                // saveOriginalState: true - в служебных комментариях сохраняется копия
                // вершин, чтобы при повторной загрузке можно было вернуть исходный вид.
                ObjIO.Save(dialog.FileName, _currentPolyhedron, saveOriginalState: true);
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
            if (!string.IsNullOrEmpty(_loadedModelPath))
                return Path.GetFileName(_loadedModelPath);
            string baseName = _shapeName.Length > 0 ? _shapeName : "Model";
            foreach (char c in Path.GetInvalidFileNameChars())
                baseName = baseName.Replace(c, '_');
            return baseName + ".obj";
        }

        private void SelectLoadedModelItemSilently()
        {
            const string loadedTitle = "Загруженная модель (.obj)";
            int index = -1;
            for (int i = 0; i < ShapeComboBox.Items.Count; i++)
            {
                if ((ShapeComboBox.Items[i] as ComboBoxItem)?.Content?.ToString() == loadedTitle)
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
            string source = _loadedModelPath != null ? "файл: " + Path.GetFileName(_loadedModelPath) : "встроенная модель";
            InfoText.Text = $"Фигура: {_shapeName}\n" +
                            $"Источник: {source}\n" +
                            $"Вершин: {_currentPolyhedron.Vertices.Count}\n" +
                            $"Граней: {_currentPolyhedron.Faces.Count}\n" +
                            $"Центр: {center}";
            DrawWireframe(_currentPolyhedron, RenderCanvas);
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
            (ParseNumber(XTextBox.Text, "X"), ParseNumber(YTextBox.Text, "Y"), ParseNumber(ZTextBox.Text, "Z"));

        private (char axis, double angle) ReadRotation()
        {
            char axis = (AxisComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString()?[0] ?? 'Z';
            double angle = ParseNumber(AngleTextBox.Text, "угла");
            return (axis, angle);
        }

        private static Vertex3D ReadPoint(TextBox xTextBox, TextBox yTextBox, TextBox zTextBox, string pointName) =>
            new Vertex3D(
                ParseNumber(xTextBox.Text, $"X точки {pointName}"),
                ParseNumber(yTextBox.Text, $"Y точки {pointName}"),
                ParseNumber(zTextBox.Text, $"Z точки {pointName}"));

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
            ApplyTransform(_ => { var (x, y, z) = ReadXYZ(); return Transformations.Scaling(x, y, z); });

        private void ScaleCenter_Click(object sender, RoutedEventArgs e) =>
            ApplyTransform(p => { var (x, y, z) = ReadXYZ(); return Transformations.ScalingAroundCenter(x, y, z, p.GetCenter()); });

        private void Rotate_Click(object sender, RoutedEventArgs e) =>
            ApplyTransform(_ => { var (axis, angle) = ReadRotation(); return Transformations.RotationAroundAxis(axis, angle); });

        private void RotateCenter_Click(object sender, RoutedEventArgs e) =>
            ApplyTransform(p => { var (axis, angle) = ReadRotation(); return Transformations.RotationAroundCenter(axis, angle, p.GetCenter()); });

        private void RotateLine_Click(object sender, RoutedEventArgs e) =>
            ApplyTransform(_ =>
            {
                Vertex3D pointA = ReadPoint(LineAXTextBox, LineAYTextBox, LineAZTextBox, "A");
                Vertex3D pointB = ReadPoint(LineBXTextBox, LineBYTextBox, LineBZTextBox, "B");
                double angle = ParseNumber(AngleTextBox.Text, "угла");
                return Transformations.RotationAroundLine(pointA, pointB, angle);
            });

        private void Reflect_Click(object sender, RoutedEventArgs e) =>
            ApplyTransform(_ => ((PlaneComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString()) switch
            {
                "XY" => Transformations.ReflectionXY(),
                "XZ" => Transformations.ReflectionXZ(),
                "YZ" => Transformations.ReflectionYZ(),
                _ => Transformations.ReflectionXY()
            });

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            // Для встроенных многогранников пересоздаем фигуру, для загруженной
            // из файла - возвращаем вершины к исходному состоянию.
            if (_currentPolyhedron != null && _currentPolyhedron.ResetToOriginal())
                RefreshView();
            else
                UpdateShape();
        }

        private void RenderCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_currentPolyhedron != null) DrawWireframe(_currentPolyhedron, RenderCanvas);
        }

        private void DrawWireframe(IObjModel poly, Canvas canvas)
        {
            canvas.Children.Clear();
            double w = canvas.ActualWidth > 0 ? canvas.ActualWidth : 400;
            double h = canvas.ActualHeight > 0 ? canvas.ActualHeight : 400;
            double offsetX = w / 2;
            double offsetY = h / 2;

            Matrix4x4 projection = ProjectionComboBox.SelectedIndex == 1
                ? ProjectionMatrices.Perspective(ProjectionMatrices.CameraDistanceFor(poly))
                : ProjectionMatrices.Axonometric();
            var projectedVertices = new Vertex3D[poly.Vertices.Count];
            for (int i = 0; i < poly.Vertices.Count; i++)
                projectedVertices[i] = projection.Transform(poly.Vertices[i]);

            foreach (var face in poly.Faces)
            {
                for (int i = 0; i < face.VertexIndices.Count; i++)
                {
                    int idx1 = face.VertexIndices[i];
                    int idx2 = face.VertexIndices[(i + 1) % face.VertexIndices.Count];
                    Vertex3D v1 = projectedVertices[idx1];
                    Vertex3D v2 = projectedVertices[idx2];
                    Point p1 = new Point(v1.X + offsetX, -v1.Y + offsetY);
                    Point p2 = new Point(v2.X + offsetX, -v2.Y + offsetY);
                    canvas.Children.Add(new Line
                    {
                        X1 = p1.X, Y1 = p1.Y,
                        X2 = p2.X, Y2 = p2.Y,
                        Stroke = Brushes.Lime, StrokeThickness = 2
                    });
                }
            }
        }
    }
}
