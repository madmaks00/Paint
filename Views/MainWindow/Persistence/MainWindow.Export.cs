using Microsoft.Win32;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WpfApp4
{
    public partial class MainWindow
    {
        private async void ExportCurrentFieldButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "PNG Image (*.png)|*.png|JPEG Image (*.jpeg)|*.jpeg",
                Title = "Сохранить рисунок как...", FileName = "MyDrawing"
            };
            if (dialog.ShowDialog(this) != true) return;
            string path = dialog.FileName;
            await RunDocumentOperationAsync(async () =>
            {
                var bitmap = CaptureCanvasExport();
                if (bitmap == null) return;
                await WriteCanvasExportAsync(path, bitmap);
                MessageBox.Show(this, "Изображение успешно сохранено!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            });
        }

        private BitmapSource CaptureCanvasExport()
        {
            int width = (int)inkCanvas.ActualWidth;
            int height = (int)inkCanvas.ActualHeight;
            if (width <= 0 || height <= 0) return null;
            // Export keeps the complete original canvas dimensions and the existing 96 DPI.
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Default);
            bitmap.Render(inkCanvas);
            bitmap.Freeze();
            return bitmap;
        }

        private static Task WriteCanvasExportAsync(string path, BitmapSource bitmap) => Task.Run(() =>
            WriteAtomically(path, stream =>
            {
                BitmapEncoder encoder = System.IO.Path.GetExtension(path).Equals(".png", StringComparison.OrdinalIgnoreCase)
                    ? new PngBitmapEncoder() : new JpegBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                encoder.Save(stream);
            }));

        private async void SaveCurrentField_Click(object sender, RoutedEventArgs e)
        {
            await RunDocumentOperationAsync(() => SaveActiveProjectAsync(true, true));
        }
    }
}
