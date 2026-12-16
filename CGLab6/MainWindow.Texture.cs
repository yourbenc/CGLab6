using System;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace CGLab6
{
    public partial class MainWindow
    {
        private Texture _texture = Texture.Checkerboard();

        private void LoadTexture_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите текстуру",
                Filter = "Изображения (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp"
            };
            if (dialog.ShowDialog(this) != true) return;
            try
            {
                _texture = Texture.Load(dialog.FileName);
                TextureEnabledCheckBox.IsChecked = true;
                Redraw();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException
                or NotSupportedException or ArgumentException or OverflowException or System.Runtime.InteropServices.COMException)
            {
                MessageBox.Show(this, $"Не удалось загрузить текстуру. {ex.Message}", "Текстура",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void TextureEnabledChanged(object sender, RoutedEventArgs e)
        {
            bool enabled = TextureEnabledCheckBox?.IsChecked == true;
            if (enabled && RenderModeComboBox != null)
                RenderModeComboBox.SelectedIndex = 0;
            Redraw();
        }
    }
}
