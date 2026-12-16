using System;
using System.Windows;
using System.Windows.Media;

namespace CGLab6
{
    public partial class MainWindow
    {
        private LightingSettings? _lightingSettings;

        private void ApplyLighting_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var p = new Vertex3D(ParseNumber(LightXTextBox.Text, "X света"),
                    ParseNumber(LightYTextBox.Text, "Y света"),
                    ParseNumber(LightZTextBox.Text, "Z света"));
                if (!double.IsFinite(p.X) || !double.IsFinite(p.Y) || !double.IsFinite(p.Z))
                    throw new ArgumentException("Координаты света должны быть конечными.");
                string hex = LightColorTextBox.Text.Trim();
                if (hex.Length != 7 || hex[0] != '#' ||
                    !uint.TryParse(hex.Substring(1), System.Globalization.NumberStyles.HexNumber,
                        System.Globalization.CultureInfo.InvariantCulture, out uint rgb))
                    throw new ArgumentException("Введите цвет в формате #RRGGBB, например #E6A050.");
                var color = Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);

                var mode = ShadingModeComboBox?.SelectedIndex switch
                {
                    1 => ShadingMode.Gouraud,
                    2 => ShadingMode.PhongToon,
                    _ => ShadingMode.Flat
                };
                _lightingSettings = new LightingSettings(p, color, mode);
                CullBackFacesCheckBox.IsChecked = true;
                RenderModeComboBox.SelectedIndex = 0;
                Redraw();
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Освещение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void DisableLighting_Click(object sender, RoutedEventArgs e)
        {
            _lightingSettings = null;
            Redraw();
        }
    }
}
