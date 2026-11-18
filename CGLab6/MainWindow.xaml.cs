using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace CGLab6
{
    public partial class MainWindow : Window
    {
        private Polyhedron? _currentPolyhedron;
        private string _shapeName = "";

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

        private void RefreshView()
        {
            if (_currentPolyhedron == null) return;
            var center = _currentPolyhedron.GetCenter();
            InfoText.Text = $"Фигура: {_shapeName}\n" +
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

        private void Reset_Click(object sender, RoutedEventArgs e) => UpdateShape();

        private void RenderCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_currentPolyhedron != null) DrawWireframe(_currentPolyhedron, RenderCanvas);
        }

        private void DrawWireframe(Polyhedron poly, Canvas canvas)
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
