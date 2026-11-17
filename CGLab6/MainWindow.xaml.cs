using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace CGLab6
{
    public partial class MainWindow : Window
    {
        private Polyhedron _currentPolyhedron;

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

        private void UpdateShape()
        {
            if (ShapeComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                string shapeName = selectedItem.Content.ToString();

                switch (shapeName)
                {
                    case "Тетраэдр":
                        _currentPolyhedron = Polyhedron.CreateTetrahedron(80);
                        break;
                    case "Гексаэдр":
                        _currentPolyhedron = Polyhedron.CreateHexahedron(80);
                        break;
                    case "Октаэдр":
                        _currentPolyhedron = Polyhedron.CreateOctahedron(100);
                        break;
                    case "Икосаэдр":
                        _currentPolyhedron = Polyhedron.CreateIcosahedron(60);
                        break;
                    case "Додекаэдр": 
                        _currentPolyhedron = Polyhedron.CreateDodecahedron(50);
                        break;
                    default:
                        _currentPolyhedron = Polyhedron.CreateTetrahedron(80);
                        break;
                }

                var center = _currentPolyhedron.GetCenter();
                InfoText.Text = $"Фигура: {shapeName}\n" +
                                $"Вершин: {_currentPolyhedron.Vertices.Count}\n" +
                                $"Граней: {_currentPolyhedron.Faces.Count}\n" +
                                $"Центр масс: {center}";

                DrawWireframe(_currentPolyhedron, RenderCanvas);
            }
        }

        private void DrawWireframe(Polyhedron poly, Canvas canvas)
        {
            canvas.Children.Clear();

            double w = canvas.ActualWidth > 0 ? canvas.ActualWidth : 400;
            double h = canvas.ActualHeight > 0 ? canvas.ActualHeight : 400;
            double offsetX = w / 2;
            double offsetY = h / 2;

            foreach (var face in poly.Faces)
            {
                for (int i = 0; i < face.VertexIndices.Count; i++)
                {
                    int idx1 = face.VertexIndices[i];
                    int idx2 = face.VertexIndices[(i + 1) % face.VertexIndices.Count];

                    Vertex3D v1 = poly.Vertices[idx1];
                    Vertex3D v2 = poly.Vertices[idx2];


                    Point p1 = new Point(v1.X + offsetX, -v1.Y + offsetY);
                    Point p2 = new Point(v2.X + offsetX, -v2.Y + offsetY);

                    Line line = new Line
                    {
                        X1 = p1.X,
                        Y1 = p1.Y,
                        X2 = p2.X,
                        Y2 = p2.Y,
                        Stroke = Brushes.Lime,
                        StrokeThickness = 2
                    };

                    canvas.Children.Add(line);
                }
            }
        }
    }
}