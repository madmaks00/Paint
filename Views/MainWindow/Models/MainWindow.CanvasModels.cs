using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace WpfApp4
{
    public partial class MainWindow
    {
        public class CanvasObjectData
        {
            // Frozen snapshot for background storage; internal properties are not serialized.
            internal System.Windows.Media.Imaging.BitmapSource Bitmap { get; set; }

            public string Type { get; set; }

            public double Left { get; set; }
            public double Top { get; set; }

            public double Width { get; set; }
            public double Height { get; set; }

            public double Rotation { get; set; }

            // Image
            public string ImageBase64 { get; set; }

            // Shapes
            public string FillColor { get; set; }
            public string StrokeColor { get; set; }
            public double StrokeThickness { get; set; }

            public int ZIndex { get; set; }

            // Line
            public double X1 { get; set; }
            public double Y1 { get; set; }
            public double X2 { get; set; }
            public double Y2 { get; set; }

            // ===== TEXTBOX =====
            public string Text { get; set; }
            public string FontFamily { get; set; }
            public double FontSize { get; set; }
            public string FontWeight { get; set; }
            public string FontStyle { get; set; }
            public string FontStretch { get; set; }
            public string ForegroundColor { get; set; }
            public string BackgroundColor { get; set; }

            public TextAlignment TextAlignment { get; set; }
            public HorizontalAlignment HorizontalContentAlignment { get; set; }
            public VerticalAlignment VerticalContentAlignment { get; set; }

            public bool TextWrapping { get; set; }
            public bool AcceptsReturn { get; set; }
            public double CornerRadius { get; set; }
            public string Points { get; set; }

            public class CanvasBackgroundData
            {
                public string Type { get; set; } = "CanvasBackground"; // чтобы отличить от обычных объектов
                public string BrushType { get; set; } // "SolidColor" или "Image"
                public string Color { get; set; }      // для SolidColorBrush
                public string ImageBase64 { get; set; } // для ImageBrush
            }

        }
        public class CanvasItem
        {
            [System.Text.Json.Serialization.JsonIgnore]
            public System.Windows.Media.Imaging.BitmapSource PreviewImage => LoadProjectThumbnail(ImagePath);

            public string Name { get; set; }        // Название
            public string Dimensions { get; set; }  // Например "1920 x 1080"
            public string ImagePath { get; set; }   // Путь к картинке
            public string Description { get; set; } // Описание

            // Свойство для проверки, есть ли картинка (чтобы скрывать пустые)
            public System.Windows.Visibility ImageVisibility =>
                string.IsNullOrEmpty(ImagePath) ? System.Windows.Visibility.Collapsed : System.Windows.Visibility.Visible;

            // Свойство для показа заглушки, если картинки нет
            public System.Windows.Visibility PlaceholderVisibility =>
                string.IsNullOrEmpty(ImagePath) ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
            public string StrokesFileName { get; set; } // Например: "guid_strokes.bin"
            public string ObjectsFileName { get; set; } // Например: "guid_objects.json"
            public bool IsSaved { get; set; } = true;
        }
    }
}
