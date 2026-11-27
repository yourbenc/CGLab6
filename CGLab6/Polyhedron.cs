using System;
using System.Collections.Generic;
using System.Linq;

namespace CGLab6
{
    // Модель "в памяти": набор вершин и граней. Именно этот контракт нужен,
    // чтобы объект можно было сохранить в OBJ / загрузить из OBJ (см. ObjIO).
    // В следующих лабораторных фигуры вращения и поверхности z = f(x, y)
    // достаточно заполнить Vertices и Faces - и они сохраняются без доработки IO.
    public class Polyhedron : IObjModel
    {
        public List<Vertex3D> Vertices { get; set; } = new List<Vertex3D>();
        public List<Polygon> Faces { get; set; } = new List<Polygon>();

        // Имя модели: для встроенных многогранников задается фабричными методами,
        // для загруженных из файла берется из записи "o"/"g". Пишется в OBJ как "o <имя>".
        public string? ModelName { get; set; }

        // Исходное состояние модели (сразу после создания/загрузки), нужно для кнопки
        // "Сбросить фигуру" после применения аффинных преобразований к загруженной модели.
        private List<Vertex3D>? _originalVertices;

        public void SetVertices(List<Vertex3D> vertices)
        {
            Vertices = vertices;
        }

        // Запоминает текущие вершины как исходные (вызывается фабричными методами и UI).
        public void CaptureOriginalState()
        {
            _originalVertices = Vertices.Select(v => v.Clone()).ToList();
        }

        public bool HasOriginalState => _originalVertices != null;

        // Возвращает модель в исходное состояние; false - если состояние не сохранено.
        public bool ResetToOriginal()
        {
            if (_originalVertices == null) return false;
            Vertices = _originalVertices.Select(v => v.Clone()).ToList();
            return true;
        }

        public Vertex3D GetCenter()
        {
            if (Vertices.Count == 0) return new Vertex3D(0, 0, 0);

            double sumX = 0, sumY = 0, sumZ = 0;
            foreach (var v in Vertices)
            {
                sumX += v.X;
                sumY += v.Y;
                sumZ += v.Z;
            }

            int count = Vertices.Count;
            return new Vertex3D(sumX / count, sumY / count, sumZ / count);
        }

        public static Polyhedron CreateTetrahedron(double size = 1.0)
        {
            var p = new Polyhedron();
            double s = size;

            p.Vertices.Add(new Vertex3D(s, s, s));
            p.Vertices.Add(new Vertex3D(s, -s, -s)); 
            p.Vertices.Add(new Vertex3D(-s, s, -s)); 
            p.Vertices.Add(new Vertex3D(-s, -s, s)); 

            p.Faces.Add(new Polygon(0, 2, 1));
            p.Faces.Add(new Polygon(0, 1, 3));
            p.Faces.Add(new Polygon(0, 3, 2));
            p.Faces.Add(new Polygon(1, 2, 3));

            p.ModelName = "Тетраэдр";
            p.CaptureOriginalState();

            return p;
        }

        public static Polyhedron CreateHexahedron(double size = 1.0) 
        {
            var p = new Polyhedron();
            double s = size;
            p.Vertices.Add(new Vertex3D(-s, -s, s)); 
            p.Vertices.Add(new Vertex3D(s, -s, s)); 
            p.Vertices.Add(new Vertex3D(s, s, s)); 
            p.Vertices.Add(new Vertex3D(-s, s, s)); 
            p.Vertices.Add(new Vertex3D(-s, -s, -s));
            p.Vertices.Add(new Vertex3D(s, -s, -s)); 
            p.Vertices.Add(new Vertex3D(s, s, -s)); 
            p.Vertices.Add(new Vertex3D(-s, s, -s)); 

            p.Faces.Add(new Polygon(0, 1, 2, 3));
            p.Faces.Add(new Polygon(5, 4, 7, 6));
            p.Faces.Add(new Polygon(3, 2, 6, 7));
            p.Faces.Add(new Polygon(4, 5, 1, 0));
            p.Faces.Add(new Polygon(1, 5, 6, 2));
            p.Faces.Add(new Polygon(4, 0, 3, 7));

            p.ModelName = "Гексаэдр";
            p.CaptureOriginalState();

            return p;
        }

        public static Polyhedron CreateOctahedron(double size = 1.0)
        {
            var p = new Polyhedron();
            double s = size;

            p.Vertices.Add(new Vertex3D(0, s, 0)); 
            p.Vertices.Add(new Vertex3D(0, -s, 0));
            p.Vertices.Add(new Vertex3D(s, 0, 0)); 
            p.Vertices.Add(new Vertex3D(-s, 0, 0));
            p.Vertices.Add(new Vertex3D(0, 0, s)); 
            p.Vertices.Add(new Vertex3D(0, 0, -s));

            p.Faces.Add(new Polygon(0, 4, 2));
            p.Faces.Add(new Polygon(0, 2, 5));
            p.Faces.Add(new Polygon(0, 5, 3));
            p.Faces.Add(new Polygon(0, 3, 4));
            p.Faces.Add(new Polygon(1, 2, 4));
            p.Faces.Add(new Polygon(1, 5, 2));
            p.Faces.Add(new Polygon(1, 3, 5));
            p.Faces.Add(new Polygon(1, 4, 3));

            p.ModelName = "Октаэдр";
            p.CaptureOriginalState();

            return p;
        }

        public static Polyhedron CreateIcosahedron(double size = 1.0)
        {
            var p = new Polyhedron();
            double t = (1.0 + Math.Sqrt(5.0)) / 2.0 * size;

            p.Vertices.Add(new Vertex3D(0, size, t));
            p.Vertices.Add(new Vertex3D(0, size, -t));
            p.Vertices.Add(new Vertex3D(0, -size, t));
            p.Vertices.Add(new Vertex3D(0, -size, -t));
            p.Vertices.Add(new Vertex3D(size, t, 0));
            p.Vertices.Add(new Vertex3D(size, -t, 0));
            p.Vertices.Add(new Vertex3D(-size, t, 0));
            p.Vertices.Add(new Vertex3D(-size, -t, 0));
            p.Vertices.Add(new Vertex3D(t, 0, size));
            p.Vertices.Add(new Vertex3D(-t, 0, size));
            p.Vertices.Add(new Vertex3D(t, 0, -size));
            p.Vertices.Add(new Vertex3D(-t, 0, -size));

            int[,] facesData = {
                {0, 8, 4}, {0, 4, 6}, {0, 6, 9}, {0, 9, 2}, {0, 2, 8},
                {1, 10, 5}, {1, 5, 7}, {1, 7, 11}, {1, 11, 6}, {1, 6, 4},
                {2, 9, 7}, {2, 7, 5}, {2, 5, 8}, {3, 11, 7}, {3, 7, 9},
                {3, 9, 10}, {3, 10, 11}, {4, 10, 8}, {5, 10, 4}, {6, 11, 9}
            };

            for (int i = 0; i < 20; i++)
            {
                p.Faces.Add(new Polygon(facesData[i, 0], facesData[i, 1], facesData[i, 2]));
            }

            p.ModelName = "Икосаэдр";
            p.CaptureOriginalState();

            return p;
        }

        public static Polyhedron CreateDodecahedron(double size = 1.0)
        {
            var p = new Polyhedron();
            double phi = (1.0 + Math.Sqrt(5.0)) / 2.0; 
            double inv_phi = 1.0 / phi;                  
            double s = size;


            p.Vertices.Add(new Vertex3D(s, s, s));                 
            p.Vertices.Add(new Vertex3D(s, s, -s));               
            p.Vertices.Add(new Vertex3D(s, -s, s));                
            p.Vertices.Add(new Vertex3D(s, -s, -s));                
            p.Vertices.Add(new Vertex3D(-s, s, s));                 
            p.Vertices.Add(new Vertex3D(-s, s, -s));                
            p.Vertices.Add(new Vertex3D(-s, -s, s));                
            p.Vertices.Add(new Vertex3D(-s, -s, -s));               
            p.Vertices.Add(new Vertex3D(0, inv_phi * s, phi * s)); 
            p.Vertices.Add(new Vertex3D(0, inv_phi * s, -phi * s)); 
            p.Vertices.Add(new Vertex3D(0, -inv_phi * s, phi * s)); 
            p.Vertices.Add(new Vertex3D(0, -inv_phi * s, -phi * s));
            p.Vertices.Add(new Vertex3D(inv_phi * s, phi * s, 0)); 
            p.Vertices.Add(new Vertex3D(inv_phi * s, -phi * s, 0)); 
            p.Vertices.Add(new Vertex3D(-inv_phi * s, phi * s, 0)); 
            p.Vertices.Add(new Vertex3D(-inv_phi * s, -phi * s, 0));
            p.Vertices.Add(new Vertex3D(phi * s, 0, inv_phi * s)); 
            p.Vertices.Add(new Vertex3D(phi * s, 0, -inv_phi * s)); 
            p.Vertices.Add(new Vertex3D(-phi * s, 0, inv_phi * s)); 
            p.Vertices.Add(new Vertex3D(-phi * s, 0, -inv_phi * s));

            p.Faces.Add(new Polygon(0, 8, 4, 14, 12));
            p.Faces.Add(new Polygon(0, 8, 10, 2, 16));
            p.Faces.Add(new Polygon(0, 12, 1, 17, 16));
            p.Faces.Add(new Polygon(1, 9, 5, 14, 12));
            p.Faces.Add(new Polygon(1, 9, 11, 3, 17));
            p.Faces.Add(new Polygon(2, 10, 6, 15, 13));
            p.Faces.Add(new Polygon(2, 13, 3, 17, 16));
            p.Faces.Add(new Polygon(3, 11, 7, 15, 13));
            p.Faces.Add(new Polygon(4, 8, 10, 6, 18));
            p.Faces.Add(new Polygon(4, 14, 5, 19, 18));
            p.Faces.Add(new Polygon(5, 9, 11, 7, 19));
            p.Faces.Add(new Polygon(6, 15, 7, 19, 18));

            p.ModelName = "Додекаэдр";
            p.CaptureOriginalState();

            return p;
        }
    }
}