using System.IO;
using System.Windows.Media.Imaging;

namespace WpfApp4
{
    public partial class MainWindow
    {
        private static BitmapSource LoadProjectThumbnail(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete);
                var frame = BitmapFrame.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                int width = frame.PixelWidth;
                int height = frame.PixelHeight;
                stream.Position = 0;
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = stream;
                if (width >= height) bitmap.DecodePixelWidth = Math.Min(640, width);
                else bitmap.DecodePixelHeight = Math.Min(640, height);
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Не удалось загрузить превью: {ex.Message}");
                return null;
            }
        }
    }
}
