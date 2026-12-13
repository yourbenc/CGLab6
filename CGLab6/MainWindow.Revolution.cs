using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace CGLab6
{
    // Отдельная часть MainWindow: не затрагивает существующие методы
    // масштабирования, проекций и чтения/записи OBJ.
    public partial class MainWindow
    {
        private Polyhedron? _revolutionPolyhedron;

        private void BuildRevolution_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                List<(double Radius, double AxisPosition)> profile =
                    ReadRevolutionProfile(RevolutionProfileTextBox.Text);

                if (!int.TryParse(RevolutionDivisionsTextBox.Text, out int divisions))
                    throw new ArgumentException("Количество разбиений должно быть целым числом.");

                char axis = (RevolutionAxisComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString()?[0] ?? 'Z';

                Polyhedron model = RevolutionBuilder.Build(profile, axis, divisions);

                // В текущей версии Polyhedron уже есть CaptureOriginalState и
                // ResetToOriginal (их использует загрузчик OBJ).
                model.CaptureOriginalState();

                // Снимаем выбор готового многогранника, чтобы пользователь
                // видел, что отображается именно построенная поверхность.
                ShapeComboBox.SelectedIndex = -1;
                _revolutionPolyhedron = model;
                _currentPolyhedron = model;
                FitCameraToModel();
                _shapeName = $"Фигура вращения ({axis}, {divisions} разбиений)";
                RefreshView();
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Неверные параметры фигуры вращения",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Обработчик вместо исходного Reset_Click в XAML:
        // сбрасывает построенную фигуру к её начальной форме, а все остальные
        // виды моделей передаёт уже существующему Reset_Click.
        private void ResetWithRevolution_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPolyhedron != null &&
                ReferenceEquals(_currentPolyhedron, _revolutionPolyhedron))
            {
                if (_currentPolyhedron.ResetToOriginal())
                    RefreshView();
                else
                    MessageBox.Show("Нет исходного состояния модели.", "Сброс фигуры",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            Reset_Click(sender, e);
        }

        private static List<(double Radius, double AxisPosition)> ReadRevolutionProfile(
            string text)
        {
            var result = new List<(double Radius, double AxisPosition)>();
            string[] lines = text.Replace("\r", "").Split('\n');

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#"))
                    continue;

                // Разделители — пробел, табуляция или точка с запятой.
                // Так можно вводить десятичные значения через запятую:
                // 25,5; -40,5
                string[] parts = line.Split(
                    new[] { ' ', '\t', ';' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2)
                    throw new ArgumentException(
                        $"Строка {i + 1}: введите два числа «радиус; координата вдоль оси». ");

                double radius = ParseNumber(parts[0], $"радиуса (строка {i + 1})");
                double axisPosition = ParseNumber(parts[1],
                    $"координаты вдоль оси (строка {i + 1})");

                if (radius < 0)
                    throw new ArgumentException(
                        $"Строка {i + 1}: радиус не может быть отрицательным.");

                result.Add((radius, axisPosition));
            }

            if (result.Count < 2)
                throw new ArgumentException("Нужно ввести минимум две точки образующей.");

            return result;
        }
    }
}
