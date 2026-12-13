using System;
using System.Windows;

namespace CGLab6
{
    // Дополнительная часть MainWindow: не изменяет существующий MainWindow.xaml.cs.
    public partial class MainWindow
    {
        private Polyhedron? _surfacePolyhedron;

        private void BuildSurface_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int functionIndex = SurfaceFunctionComboBox.SelectedIndex;
                double x0 = ParseNumber(SurfaceX0TextBox.Text, "x0");
                double x1 = ParseNumber(SurfaceX1TextBox.Text, "x1");
                double y0 = ParseNumber(SurfaceY0TextBox.Text, "y0");
                double y1 = ParseNumber(SurfaceY1TextBox.Text, "y1");

                if (!int.TryParse(SurfaceNxTextBox.Text, out int nx) ||
                    !int.TryParse(SurfaceNyTextBox.Text, out int ny))
                    throw new ArgumentException("Количество разбиений Nx и Ny должно быть целым числом.");

                Polyhedron model = SurfaceBuilder.Build(functionIndex, x0, x1, y0, y1, nx, ny);
                model.CaptureOriginalState();

                // Отключаем выбор стандартного многогранника и показываем поверхность.
                ShapeComboBox.SelectedIndex = -1;
                _surfacePolyhedron = model;
                _currentPolyhedron = model;
                FitCameraToModel();
                _shapeName = $"Поверхность: {SurfaceBuilder.FunctionName(functionIndex)}";
                RefreshView();
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Неверные параметры поверхности",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Единый сброс для готовых многогранников, OBJ, фигур вращения
        // и новых поверхностей. Не зависит от имён других partial-обработчиков.
        private void ResetWithGenerated_Click(object sender, RoutedEventArgs e)
        {
            if (ShapeComboBox.SelectedIndex == -1 && _currentPolyhedron != null)
            {
                if (_currentPolyhedron.ResetToOriginal())
                    RefreshView();
                else
                    MessageBox.Show("У построенной модели нет исходного состояния.",
                        "Сброс фигуры", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            Reset_Click(sender, e);
        }
    }
}
