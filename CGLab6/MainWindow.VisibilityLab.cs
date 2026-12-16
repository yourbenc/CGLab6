using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace CGLab6
{
    /// <summary>Управление Z-буфером, тестовой сценой и камерой (лабораторная №8).</summary>
    public partial class MainWindow
    {
        private Polyhedron? _overlapDemoModel;
        private int[]? _overlapFaceGroups;

        private void DemoOverlap_Click(object sender, RoutedEventArgs e)
        {
            var demo = SceneFactory.CreateOverlapDemo();
            _overlapDemoModel = demo.Model;
            _overlapFaceGroups = demo.FaceGroups;
            ShapeComboBox.SelectedIndex = -1;
            _currentPolyhedron = demo.Model;
            _shapeName = "Демо перекрытия: 2 куба + сфера";
            _renderMode = RenderMode.ZBuffer;
            RenderModeComboBox.SelectedIndex = 0;
            if (ProjectionComboBox.SelectedIndex != 1)
                ProjectionComboBox.SelectedIndex = 1;
            FitCameraToModel();
            RefreshView();
        }

        private void VisibilityOptionChanged(object sender, RoutedEventArgs e) => Redraw();

        private void OrbitCamera_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPolyhedron == null) return;
            double angle = ((sender as Button)?.Tag?.ToString()) == "-" ? -15 : 15;
            if (ProjectionComboBox.SelectedIndex != 1)
                ProjectionComboBox.SelectedIndex = 1;
            _camera.OrbitAround(_cameraTarget, 'Y', angle);
            Redraw();
        }

        private void SetCameraPosition_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPolyhedron == null) return;
            try
            {
                var position = new Vertex3D(
                    ParseNumber(CameraXTextBox.Text, "X камеры"),
                    ParseNumber(CameraYTextBox.Text, "Y камеры"),
                    ParseNumber(CameraZTextBox.Text, "Z камеры"));
                if (position.Subtract(_cameraTarget).Length() < 1e-8)
                    throw new ArgumentException("Камера не должна находиться в центре объекта.");
                _camera.SetPosition(position);
                _camera.LookAt(_cameraTarget);
                Redraw();
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Параметры камеры",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Enter в полях координат камеры применяет введённые значения
        // (по умолчанию WPF не вызывает клик кнопки по Enter в TextBox).
        private void CameraTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            SetCameraPosition_Click(sender, new RoutedEventArgs());
        }

        private void UpdateFaceInfo()
        {
            if (InfoText == null || _currentPolyhedron == null) return;
            string summary = InfoText.Text;
            const string label = "\nЛицевых граней:";
            int start = summary.IndexOf(label, StringComparison.Ordinal);
            if (start >= 0)
            {
                int next = summary.IndexOf('\n', start + 1);
                summary = next >= 0 ? summary.Remove(start, next - start)
                    : summary.Substring(0, start);
            }
            if (_renderMode != RenderMode.Wireframe)
                summary += $"{label} {_lastVisibleFaceCount} / {_currentPolyhedron.Faces.Count}";
            InfoText.Text = summary;
        }

        private void UpdateCameraUi()
        {
            if (CameraInfoText == null) return;
            Vertex3D position = _camera.Position;
            CameraInfoText.Text =
                $"Камера: ({position.X:F1}; {position.Y:F1}; {position.Z:F1})\n" +
                $"Направление: {_camera.Direction}";
            // Не подменяем данные прямо во время редактирования.
            if (CameraXTextBox != null && !CameraXTextBox.IsKeyboardFocusWithin)
                CameraXTextBox.Text = position.X.ToString("F2", CultureInfo.CurrentCulture);
            if (CameraYTextBox != null && !CameraYTextBox.IsKeyboardFocusWithin)
                CameraYTextBox.Text = position.Y.ToString("F2", CultureInfo.CurrentCulture);
            if (CameraZTextBox != null && !CameraZTextBox.IsKeyboardFocusWithin)
                CameraZTextBox.Text = position.Z.ToString("F2", CultureInfo.CurrentCulture);
        }

        private void DrawZBuffer(IObjModel model, Canvas canvas)
        {
            double displayedWidth = canvas.ActualWidth > 0 ? canvas.ActualWidth : 640;
            double displayedHeight = canvas.ActualHeight > 0 ? canvas.ActualHeight : 480;
            // Ограничиваем CPU-рендер (нужен для плавного вращения камеры).
            double scale = Math.Min(1, Math.Min(1000.0 / displayedWidth, 800.0 / displayedHeight));
            int width = Math.Max(1, (int)Math.Round(displayedWidth * scale));
            int height = Math.Max(1, (int)Math.Round(displayedHeight * scale));
            bool perspective = ProjectionComboBox?.SelectedIndex == 1;
            Matrix4x4 view = _camera.CreateViewMatrix();
            _ = GetProjectionMatrix(width, height, view, perspective);

            var normals = FaceNormalCalculator.CalculateOutwardNormals(model);
            var outward = _camera.Position.Subtract(_cameraTarget).Normalized();
            var facing = new FaceCullingService().DetermineVisibility(
                model, normals, _camera.Position, outward, perspective);
            _lastVisibleFaceCount = 0;
            foreach (bool visible in facing) if (visible) _lastVisibleFaceCount++;

            double radius = GetModelRadius(model, _cameraTarget);
            double near = perspective ? Math.Max(0.01, radius / 1000.0) : 0.01;
            var colors = ReferenceEquals(model, _overlapDemoModel) ? _overlapFaceGroups : null;

            ShadingMode shadingMode = _lightingSettings?.Mode ?? ShadingMode.Flat;
            Vertex3D? lightDirection = null;
            if (shadingMode == ShadingMode.PhongToon && _lightingSettings != null)
            {
                var center = model.GetCenter();
                lightDirection = _lightingSettings.Position.Subtract(center).Normalized();
            }

            var image = canvas.Children.Count > 0 ? canvas.Children[0] as Image : null;
            var bitmap = ZBufferRenderer.Render(model, view, _camera.ProjectionMatrix,
                perspective, width, height, near, normals, facing,
                TextureEnabledCheckBox?.IsChecked == true || CullBackFacesCheckBox?.IsChecked != false,
                ShowEdgesCheckBox?.IsChecked == true, colors, _lightingSettings,
                shadingMode, null, lightDirection, TextureEnabledCheckBox?.IsChecked == true ? _texture : null,
                image?.Source as System.Windows.Media.Imaging.WriteableBitmap);
            if (image == null)
            {
                canvas.Children.Clear();
                image = new Image { Stretch = Stretch.Fill, SnapsToDevicePixels = true };
                canvas.Children.Add(image);
            }
            else
            {
                // Убираем старые наложения нормалей после готовности кадра.
                while (canvas.Children.Count > 1) canvas.Children.RemoveAt(canvas.Children.Count - 1);
            }
            if (!ReferenceEquals(image.Source, bitmap)) image.Source = bitmap;
            image.Width = displayedWidth;
            image.Height = displayedHeight;
        }

        private void DrawNormalVectors(IObjModel model, Canvas canvas)
        {
            if (model.Faces.Count == 0) return;
            double width = canvas.ActualWidth > 0 ? canvas.ActualWidth : 640;
            double height = canvas.ActualHeight > 0 ? canvas.ActualHeight : 480;
            bool perspective = ProjectionComboBox?.SelectedIndex == 1;
            Matrix4x4 view = _camera.CreateViewMatrix();
            Matrix4x4 projection = GetProjectionMatrix(width, height, view, perspective);
            var normals = FaceNormalCalculator.CalculateOutwardNormals(model);
            var facing = new FaceCullingService().DetermineVisibility(model, normals,
                _camera.Position, _camera.Position.Subtract(_cameraTarget).Normalized(), perspective);
            double length = Math.Max(2, GetModelRadius(model, _cameraTarget) * 0.16);
            int step = Math.Max(1, model.Faces.Count / 90); // до ~90 стрелок
            for (int i = 0; i < model.Faces.Count; i += step)
            {
                if (!facing[i] || normals[i].Length() < 1e-9) continue;
                Polygon face = model.Faces[i];
                if (face.VertexIndices.Count < 3) continue;
                var center = new Vertex3D(0, 0, 0);
                foreach (int idx in face.VertexIndices)
                    center = center.Add(model.Vertices[idx]);
                center = center.Multiply(1.0 / face.VertexIndices.Count);
                Vertex3D tip = center.Add(normals[i].Multiply(length));
                if (view.Transform(center).Z < 0.01 || view.Transform(tip).Z < 0.01) continue;
                Vertex3D p = projection.Transform(center);
                Vertex3D q = projection.Transform(tip);
                Point s = ToScreenPoint(p, width, height, perspective);
                Point t = ToScreenPoint(q, width, height, perspective);
                canvas.Children.Add(new Line
                {
                    X1 = s.X, Y1 = s.Y, X2 = t.X, Y2 = t.Y,
                    Stroke = Brushes.Yellow, StrokeThickness = 1.5,
                    IsHitTestVisible = false
                });
            }
        }
    }
}
