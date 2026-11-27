using System;

namespace CGLab6
{
    public class ModelFileFormatException : ArgumentException
    {
        public ModelFileFormatException(string message) : base(message) { }
    }
}
