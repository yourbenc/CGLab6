using System;

namespace CGLab6
{
    // Ошибка формата файла модели (например, Wavefront OBJ).
    // Наследуется от ArgumentException, поэтому существующий в MainWindow
    // обработчик ошибок параметров перехватывает её без изменений.
    public class ModelFileFormatException : ArgumentException
    {
        public ModelFileFormatException(string message) : base(message) { }
    }
}
