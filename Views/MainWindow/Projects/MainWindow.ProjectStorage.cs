using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace WpfApp4
{
    public partial class MainWindow
    {
        private void CreateEmptyProject(double width, double height)
        {
            string id = Guid.NewGuid().ToString();
            var item = new CanvasItem
            {
                Name = "Новый проект", Dimensions = $"{width} x {height}",
                Description = "Пустой холст (Автозапуск)",
                StrokesFileName = $"strokes_{id}.bin", ObjectsFileName = $"objects_{id}.json", IsSaved = false
            };
            currentField = System.IO.Path.Combine(AppContext.BaseDirectory, item.StrokesFileName);
            currentObjectsFile = System.IO.Path.Combine(AppContext.BaseDirectory, item.ObjectsFileName);
            inkCanvas.Width = width;
            inkCanvas.Height = height;
            inkCanvas.Background = Brushes.White;
            Projects.Insert(0, item);
            CanvasListBox.SelectedItem = item;
            // A new empty draft has nothing to read or write during startup.
        }

        private async Task LoadProjectsMetadataAsync()
        {
            await Dispatcher.Yield(DispatcherPriority.Background);
            var projects = await Task.Run(() =>
            {
                try
                {
                    if (!File.Exists(_projectMetadataPath)) return new List<CanvasItem>();
                    using var stream = File.OpenRead(_projectMetadataPath);
                    return JsonSerializer.Deserialize<List<CanvasItem>>(stream, StorageJsonOptions) ?? new();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка загрузки списка проектов: {ex.Message}");
                    return new List<CanvasItem>();
                }
            });
            // Layout and the first frame take priority over project cards.
            await Dispatcher.InvokeAsync(() =>
            {
                foreach (var item in projects) Projects.Add(item);
            }, DispatcherPriority.Background);
        }

        private BitmapSource CaptureCanvasPreview()
        {
            const int longestEdge = 640;
            double width = inkCanvas.Width;
            double height = inkCanvas.Height;
            if (!double.IsFinite(width) || !double.IsFinite(height) || width <= 0 || height <= 0) return null;
            double scale = Math.Min(1, longestEdge / Math.Max(width, height));
            int pixelWidth = Math.Max(1, (int)Math.Ceiling(width * scale));
            int pixelHeight = Math.Max(1, (int)Math.Ceiling(height * scale));
            var visual = new DrawingVisual();
            using (var drawing = visual.RenderOpen())
                drawing.DrawRectangle(new VisualBrush(inkCanvas)
                {
                    ViewboxUnits = BrushMappingMode.Absolute,
                    Viewbox = new Rect(0, 0, width, height), Stretch = Stretch.Fill
                }, null, new Rect(0, 0, pixelWidth, pixelHeight));
            var bitmap = new RenderTargetBitmap(pixelWidth, pixelHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            bitmap.Freeze();
            return bitmap;
        }

        private static string NewPreviewPath() => System.IO.Path.Combine(AppContext.BaseDirectory,
            "Previews", $"preview_{Guid.NewGuid():N}.png");

        private static void WritePreview(string path, BitmapSource bitmap) => WriteAtomically(path, stream =>
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            encoder.Save(stream);
        });

        private string SaveCanvasPreview()
        {
            var bitmap = CaptureCanvasPreview();
            if (bitmap == null) return "";
            string path = NewPreviewPath();
            WritePreview(path, bitmap);
            return path;
        }

        private async Task<bool> OpenProjectAsync(CanvasItem item)
        {
            if (item == null) return false;
            return await RunDocumentOperationAsync(async () =>
            {
                if (item == GetActiveProject()) return;
                await SaveActiveProjectAsync(false, false);
                string strokesName = string.IsNullOrEmpty(item.StrokesFileName) ? $"strokes_{Guid.NewGuid()}.bin" : item.StrokesFileName;
                string objectsName = string.IsNullOrEmpty(item.ObjectsFileName) ? $"objects_{Guid.NewGuid()}.json" : item.ObjectsFileName;
                string strokesPath = System.IO.Path.Combine(AppContext.BaseDirectory, strokesName);
                string objectsPath = System.IO.Path.Combine(AppContext.BaseDirectory, objectsName);
                var document = await Task.Run(() =>
                {
                    var strokes = new StrokeCollection();
                    if (File.Exists(strokesPath))
                    {
                        using var stream = File.OpenRead(strokesPath);
                        strokes = new StrokeCollection(stream);
                    }
                    return (Strokes: strokes, Objects: ReadCanvasObjects(objectsPath));
                });
                SelectElement(null);
                SelectElements(null);
                _history.Reset();
                _isAddingUI = _isPolyLineMode = false;
                _currentPolyLine = null;
                _currentDrawingLine = null;
                maxZIndex = minZIndex = 10;
                inkCanvas.Strokes = document.Strokes;
                inkCanvas.Background = Brushes.White;
                ApplyCanvasObjects(document.Objects);
                var dimensions = item.Dimensions?.Split(" x ", StringSplitOptions.RemoveEmptyEntries);
                if (dimensions?.Length == 2 && double.TryParse(dimensions[0], out double width) &&
                    double.TryParse(dimensions[1], out double height) && width > 0 && height > 0)
                {
                    inkCanvas.Width = width;
                    inkCanvas.Height = height;
                }
                item.StrokesFileName = strokesName;
                item.ObjectsFileName = objectsName;
                currentField = strokesPath;
                currentObjectsFile = objectsPath;
                CanvasListBox.SelectedItem = item;
                sv.Tag = item.IsSaved ? "Saved" : "";
            });
        }
    }
}
