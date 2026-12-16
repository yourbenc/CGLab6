using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CGLab6
{
    public sealed class Texture
    {
        private readonly byte[] _pixels;
        public int Width { get; }
        public int Height { get; }

        private Texture(int width, int height, byte[] pixels)
        {
            Width = width;
            Height = height;
            _pixels = pixels;
        }

        public static Texture Load(string path)
        {
            using var stream = File.OpenRead(path);
            var frame = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            var image = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
            int width = image.PixelWidth, height = image.PixelHeight;
            int stride = checked(width * 4);
            var pixels = new byte[checked(stride * height)];
            image.CopyPixels(pixels, stride, 0);
            return new Texture(width, height, pixels);
        }

        public static Texture Checkerboard()
        {
            const int size = 256;
            var pixels = new byte[size * size * 4];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Чередование клеток: light = ((⌊x / 32⌋ + ⌊y / 32⌋) mod 2 = 0).
                    bool light = ((x / 32 + y / 32) & 1) == 0;
                    int i = (y * size + x) * 4;
                    pixels[i] = light ? (byte)220 : (byte)75;
                    pixels[i + 1] = light ? (byte)226 : (byte)52;
                    pixels[i + 2] = light ? (byte)245 : (byte)32;
                    pixels[i + 3] = 255;
                }
            return new Texture(size, size, pixels);
        }

        // Ближайший тексель, V направлена сверху вниз.
        public Color Sample(double u, double v)
        {
            // Выбор ближайшего текселя: x = round(clamp(u, 0, 1) · (W - 1)), y = round(clamp(v, 0, 1) · (H - 1)).
            int x = (int)Math.Round(Math.Clamp(u, 0, 1) * (Width - 1));
            int y = (int)Math.Round(Math.Clamp(v, 0, 1) * (Height - 1));
            int offset = (y * Width + x) * 4;
            return Color.FromRgb(_pixels[offset + 2], _pixels[offset + 1], _pixels[offset]);
        }
    }
}
